#include "stream_diffusion_pipeline.h"
#include "controlnet_utils.h"
#include <NvInfer.h>
#include <cuda_runtime.h>
#include <opencv2/opencv.hpp>
#include <chrono>
#include <cstring>
#include <fstream>
#include <memory>
#include <algorithm>

using namespace nvinfer1;

// Logger for TensorRT
class Logger : public ILogger {
public:
  void log(Severity severity, const char* msg) noexcept override {
    if (severity == Severity::kERROR) {
      fprintf(stderr, "[TensorRT ERROR] %s\n", msg);
    } else if (severity == Severity::kWARNING) {
      fprintf(stderr, "[TensorRT WARNING] %s\n", msg);
    }
  }
} logger;

StreamDiffusionPipeline::~StreamDiffusionPipeline() {
  UnloadEngine();
}

bool StreamDiffusionPipeline::Initialize(const std::string& config_path, const FilterConfig& filter) {
  try {
    current_filter_ = filter;

    // Load TensorRT engine for this filter
    if (!LoadTensorRTEngine(filter.tensorrt_engine)) {
      last_error_ = "Failed to load TensorRT engine from: " + filter.tensorrt_engine;
      return false;
    }

    return true;
  } catch (const std::exception& e) {
    last_error_ = std::string("Exception during init: ") + e.what();
    return false;
  }
}

bool StreamDiffusionPipeline::LoadTensorRTEngine(const std::string& engine_path) {
  try {
    // Read engine file from disk
    std::ifstream engine_file(engine_path, std::ios::binary);
    if (!engine_file.is_open()) {
      last_error_ = "Cannot open engine file: " + engine_path;
      return false;
    }

    engine_file.seekg(0, std::ios::end);
    size_t engine_size = engine_file.tellg();
    engine_file.seekg(0, std::ios::beg);

    std::unique_ptr<char[]> engine_data(new char[engine_size]);
    engine_file.read(engine_data.get(), engine_size);
    engine_file.close();

    if (!engine_data) {
      last_error_ = "Failed to read engine file";
      return false;
    }

    // Deserialize engine
    IRuntime* runtime = createInferRuntime(logger);
    if (!runtime) {
      last_error_ = "Failed to create TensorRT runtime";
      return false;
    }

    trt_runtime_ = runtime;
    trt_engine_ = runtime->deserializeCudaEngine(engine_data.get(), engine_size);
    if (!trt_engine_) {
      last_error_ = "Failed to deserialize CUDA engine";
      return false;
    }

    // Create execution context
    trt_context_ = trt_engine_->createExecutionContext();
    if (!trt_context_) {
      last_error_ = "Failed to create execution context";
      return false;
    }

    // Allocate GPU buffers for all bindings
    int num_bindings = trt_engine_->getNbBindings();
    cuda_buffers_.resize(num_bindings);

    for (int i = 0; i < num_bindings; ++i) {
      Dims dims = trt_engine_->getBindingDimensions(i);
      DataType data_type = trt_engine_->getBindingDataType(i);

      size_t volume = 1;
      for (int j = 0; j < dims.nbDims; ++j) {
        volume *= dims.d[j];
      }

      size_t data_size = volume * sizeof(float);
      void* device_mem = nullptr;
      cudaMalloc(&device_mem, data_size);
      if (!device_mem) {
        last_error_ = "Failed to allocate CUDA memory for binding " + std::to_string(i);
        return false;
      }
      cuda_buffers_[i] = device_mem;
    }

    return true;
  } catch (const std::exception& e) {
    last_error_ = std::string("Exception loading TensorRT engine: ") + e.what();
    return false;
  }
}

void StreamDiffusionPipeline::UnloadEngine() {
  // Free CUDA memory
  for (auto buffer : cuda_buffers_) {
    if (buffer) {
      cudaFree(buffer);
    }
  }
  cuda_buffers_.clear();

  // Destroy TensorRT objects
  if (trt_context_) {
    trt_context_->destroy();
    trt_context_ = nullptr;
  }
  if (trt_engine_) {
    trt_engine_->destroy();
    trt_engine_ = nullptr;
  }
  if (trt_runtime_) {
    trt_runtime_->destroy();
    trt_runtime_ = nullptr;
  }
}

void StreamDiffusionPipeline::ProcessFrame(const uint8_t* raw_frame, uint8_t* output_frame) {
  if (!trt_engine_ || !trt_context_ || raw_frame == nullptr || output_frame == nullptr) {
    last_error_ = "Pipeline not properly initialized";
    return;
  }

  try {
    // Allocate buffers for preprocessing
    const int INPUT_WIDTH = 512;
    const int INPUT_HEIGHT = 512;
    const int INPUT_CHANNELS = 3;
    const int INPUT_SIZE = INPUT_WIDTH * INPUT_HEIGHT * INPUT_CHANNELS;

    std::unique_ptr<float[]> preprocessed_input(new float[INPUT_SIZE]);
    std::unique_ptr<uint8_t[]> canny_edges(new uint8_t[INPUT_WIDTH * INPUT_HEIGHT]);

    // Step 1: Preprocess frame (resize 640x480 -> 512x512, normalize)
    PreprocessFrame(raw_frame, preprocessed_input.get(), canny_edges.get());

    // Step 2: Prepare inputs for TensorRT
    // Assuming first binding is input, rest are optional ControlNet inputs
    int num_bindings = trt_engine_->getNbBindings();

    // Copy preprocessed input to GPU
    cudaMemcpy(cuda_buffers_[0], preprocessed_input.get(), INPUT_SIZE * sizeof(float), cudaMemcpyHostToDevice);

    // If using ControlNet, copy canny edges to GPU (binding 1)
    if (num_bindings > 1 && current_filter_.use_controlnet_canny) {
      // Convert uint8 canny edges to normalized float
      std::unique_ptr<float[]> canny_normalized(new float[INPUT_WIDTH * INPUT_HEIGHT]);
      for (int i = 0; i < INPUT_WIDTH * INPUT_HEIGHT; ++i) {
        canny_normalized[i] = static_cast<float>(canny_edges[i]) / 255.0f;
      }
      cudaMemcpy(cuda_buffers_[1], canny_normalized.get(), INPUT_WIDTH * INPUT_HEIGHT * sizeof(float), cudaMemcpyHostToDevice);
    }

    // Step 3: Run inference
    RunInference(preprocessed_input.get(), nullptr);

    // Step 4: Copy output from GPU and postprocess
    std::unique_ptr<float[]> inference_output(new float[INPUT_SIZE]);
    int output_binding = num_bindings - 1;  // Assuming last binding is output
    cudaMemcpy(inference_output.get(), cuda_buffers_[output_binding], INPUT_SIZE * sizeof(float), cudaMemcpyDeviceToHost);

    // Step 5: Postprocess output
    PostprocessFrame(inference_output.get(), output_frame);

    // Update FPS counter
    UpdateFpsCounter();
  } catch (const std::exception& e) {
    last_error_ = std::string("Exception during frame processing: ") + e.what();
  }
}

void StreamDiffusionPipeline::PreprocessFrame(const uint8_t* raw_input, float* preprocessed_input, uint8_t* canny_edges) {
  // Convert raw 640x480 RGB to 512x512 float tensor normalized to [-1, 1]

  // Step 1: Convert to OpenCV Mat for resizing
  cv::Mat raw_mat(480, 640, CV_8UC3, const_cast<uint8_t*>(raw_input));

  // Step 2: Resize to 512x512 using bilinear interpolation
  cv::Mat resized;
  cv::resize(raw_mat, resized, cv::Size(512, 512), 0, 0, cv::INTER_LINEAR);

  // Step 3: Normalize and convert to float [-1, 1]
  const int NUM_PIXELS = 512 * 512 * 3;
  for (int i = 0; i < NUM_PIXELS; ++i) {
    float pixel = static_cast<float>(resized.data[i]);
    // Normalize: [0, 255] -> [0, 1] -> [-1, 1]
    preprocessed_input[i] = (pixel / 255.0f) * 2.0f - 1.0f;
  }

  // Step 4: Extract canny edges for ControlNet if needed
  if (canny_edges != nullptr) {
    ExtractCannyEdges(resized.data, 512, 512, canny_edges);
  }
}

void StreamDiffusionPipeline::RunInference(const float* input, float* output) {
  if (!trt_context_) {
    return;
  }

  // Enqueue inputs and run inference
  bool success = trt_context_->enqueueV3(nullptr);  // nullptr = default CUDA stream
  if (!success) {
    last_error_ = "TensorRT inference failed";
    return;
  }

  // Synchronize to ensure inference is complete
  cudaDeviceSynchronize();
}

void StreamDiffusionPipeline::PostprocessFrame(const float* inference_output, uint8_t* output_frame) {
  // Denormalize [-1, 1] -> [0, 255] and convert to uint8
  const int NUM_PIXELS = 512 * 512 * 3;

  for (int i = 0; i < NUM_PIXELS; ++i) {
    float value = inference_output[i];
    // Denormalize: [-1, 1] -> [0, 1] -> [0, 255]
    value = (value + 1.0f) / 2.0f * 255.0f;
    // Clip to [0, 255]
    value = std::max(0.0f, std::min(255.0f, value));
    output_frame[i] = static_cast<uint8_t>(value);
  }
}

void StreamDiffusionPipeline::ExtractCannyEdges(const uint8_t* frame, uint8_t* canny_output) {
  ControlNetUtils::ExtractCannyEdges(frame, 512, 512, canny_output);
}

bool StreamDiffusionPipeline::SetFilter(const FilterConfig& filter) {
  // Unload current engine
  UnloadEngine();

  // Load new engine for the filter
  if (!LoadTensorRTEngine(filter.tensorrt_engine)) {
    last_error_ = "Failed to load engine for filter: " + filter.name;
    return false;
  }

  current_filter_ = filter;
  return true;
}

bool StreamDiffusionPipeline::GeneratePortrait(const std::string& photo_path, const std::string& output_path) {
  // Phase 3: Load high-quality portrait pipeline
  // For now, stub
  return false;
}

void StreamDiffusionPipeline::UpdateFpsCounter() {
  frame_count_++;
  auto now_ms = std::chrono::duration_cast<std::chrono::milliseconds>(
    std::chrono::steady_clock::now().time_since_epoch()
  ).count();

  if (frame_count_ % 30 == 0) {
    if (last_fps_update_time_ms_ > 0) {
      uint64_t elapsed_ms = now_ms - last_fps_update_time_ms_;
      if (elapsed_ms > 0) {
        int frame_delta = frame_count_ - last_fps_update_frame_;
        fps_ = (frame_delta * 1000.0) / elapsed_ms;
      }
    }
    last_fps_update_time_ms_ = now_ms;
    last_fps_update_frame_ = frame_count_;
  }
}
