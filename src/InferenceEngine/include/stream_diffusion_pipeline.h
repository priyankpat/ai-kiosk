#pragma once

#include "frame_buffer.h"
#include "filter_configs.h"
#include <memory>
#include <string>
#include <vector>

// Forward declarations
namespace nvinfer1 {
  class IRuntime;
  class ICudaEngine;
  class IExecutionContext;
}

// Real-time streaming diffusion pipeline
// Wraps StreamDiffusion + TensorRT + ControlNet + CUDA
class StreamDiffusionPipeline {
public:
  StreamDiffusionPipeline() = default;
  ~StreamDiffusionPipeline();

  // Initialize pipeline with config and filter
  // Returns true on success
  bool Initialize(const std::string& config_path, const FilterConfig& filter);

  // Process one frame: raw input (640x480) -> diffused output (512x512)
  // Input: raw_frame (3 channels, RGB, 640x480)
  // Output: output_frame (3 channels, RGB, 512x512)
  void ProcessFrame(const uint8_t* raw_frame, uint8_t* output_frame);

  // Switch filter at runtime
  bool SetFilter(const FilterConfig& filter);

  // Capture and generate high-quality still (async or blocking)
  // Input: photo_path (path to raw captured image)
  // Output: output_path (where to save AI portrait)
  bool GeneratePortrait(const std::string& photo_path, const std::string& output_path);

  // Get FPS counter
  double GetFps() const { return fps_; }

  // Get last error
  const std::string& GetLastError() const { return last_error_; }

private:
  // CUDA/TensorRT engine lifecycle
  bool LoadTensorRTEngine(const std::string& engine_path);
  void UnloadEngine();

  // Frame preprocessing (resize, normalize, extract ControlNet inputs)
  void PreprocessFrame(const uint8_t* raw_input, float* preprocessed_input, uint8_t* canny_edges);

  // Run inference on TensorRT engine
  void RunInference(const float* input, float* output);

  // Frame postprocessing (denormalize, clip, convert back to uint8)
  void PostprocessFrame(const float* inference_output, uint8_t* output_frame);

  // ControlNet canny edge extraction
  void ExtractCannyEdges(const uint8_t* frame, uint8_t* canny_output);

  // FPS counter update
  void UpdateFpsCounter();

  // Member variables
  nvinfer1::IRuntime* trt_runtime_ = nullptr;
  nvinfer1::ICudaEngine* trt_engine_ = nullptr;
  nvinfer1::IExecutionContext* trt_context_ = nullptr;

  std::vector<void*> cuda_buffers_;  // Pinned GPU memory for bindings

  FilterConfig current_filter_;
  std::string last_error_;
  double fps_ = 0.0;
  int frame_count_ = 0;
  int last_fps_update_frame_ = 0;
  uint64_t last_fps_update_time_ms_ = 0;
};
