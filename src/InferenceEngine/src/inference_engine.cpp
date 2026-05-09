#include "inference_engine.h"
#include "stream_diffusion_pipeline.h"
#include "filter_configs.h"
#include "shared_memory.h"
#include "frame_buffer.h"
#include <iostream>
#include <memory>
#include <sstream>

// Global state
static std::unique_ptr<StreamDiffusionPipeline> g_pipeline;
static std::unique_ptr<FrameBuffer> g_raw_buffer;
static std::unique_ptr<FrameBuffer> g_output_buffer;
static std::string g_last_error;

extern "C" {

EXPORT_API int InitPipeline(const char* config_path, int filter_index) {
  if (!config_path) {
    g_last_error = "config_path is null";
    return -1;
  }

  try {
    // Load filter configurations
    if (!FilterRegistry::LoadFilters(config_path)) {
      g_last_error = "Failed to load filter configs from " + std::string(config_path);
      return -1;
    }

    // Get the requested filter
    auto filter = FilterRegistry::GetFilter(filter_index);
    if (!filter) {
      std::ostringstream ss;
      ss << "Filter with ID " << filter_index << " not found";
      g_last_error = ss.str();
      return -1;
    }

    // Create pipeline
    g_pipeline = std::make_unique<StreamDiffusionPipeline>();
    if (!g_pipeline->Initialize(config_path, *filter)) {
      g_last_error = "Pipeline initialization failed: " + g_pipeline->GetLastError();
      return -1;
    }

    // Create shared memory buffers
    // Input: 640x480 RGB = 921,600 bytes + 16 header = 921,616
    const size_t RAW_BUFFER_SIZE = 640 * 480 * 3 + 16;
    g_raw_buffer = std::make_unique<FrameBuffer>();
    if (!g_raw_buffer->Create("aigirl_raw", RAW_BUFFER_SIZE)) {
      g_last_error = "Failed to create raw frame buffer";
      return -1;
    }

    // Output: 512x512 RGB = 786,432 + 16 = 786,448
    const size_t OUTPUT_BUFFER_SIZE = 512 * 512 * 3 + 16;
    g_output_buffer = std::make_unique<FrameBuffer>();
    if (!g_output_buffer->Create("aigirl_out", OUTPUT_BUFFER_SIZE)) {
      g_last_error = "Failed to create output frame buffer";
      return -1;
    }

    return 0;
  } catch (const std::exception& e) {
    g_last_error = std::string("Exception during init: ") + e.what();
    return -1;
  }
}

EXPORT_API void ProcessFrame(uint8_t* raw_frame_buffer, uint8_t* output_frame_buffer) {
  if (!g_pipeline) {
    g_last_error = "Pipeline not initialized";
    return;
  }

  if (!raw_frame_buffer || !output_frame_buffer) {
    g_last_error = "Buffer pointers are null";
    return;
  }

  try {
    g_pipeline->ProcessFrame(raw_frame_buffer, output_frame_buffer);
  } catch (const std::exception& e) {
    g_last_error = std::string("Exception during frame processing: ") + e.what();
  }
}

EXPORT_API void SetFilter(int filter_index) {
  if (!g_pipeline) {
    g_last_error = "Pipeline not initialized";
    return;
  }

  auto filter = FilterRegistry::GetFilter(filter_index);
  if (!filter) {
    std::ostringstream ss;
    ss << "Filter with ID " << filter_index << " not found";
    g_last_error = ss.str();
    return;
  }

  if (!g_pipeline->SetFilter(*filter)) {
    g_last_error = "Failed to set filter: " + g_pipeline->GetLastError();
  }
}

EXPORT_API int CaptureStill(const char* output_path) {
  if (!g_pipeline || !output_path) {
    g_last_error = "Pipeline not initialized or output path is null";
    return 0;
  }

  try {
    // For Phase 1, this is a stub. Phase 3 will implement portrait generation.
    // For now, just return success.
    return 1;
  } catch (const std::exception& e) {
    g_last_error = std::string("Exception during capture: ") + e.what();
    return 0;
  }
}

EXPORT_API void GetStatus(char* status_buffer, int buffer_size) {
  if (!status_buffer || buffer_size <= 0) {
    return;
  }

  std::string status;
  if (g_pipeline) {
    std::ostringstream ss;
    ss << "{\"fps\":" << g_pipeline->GetFps() << ",\"initialized\":true}";
    status = ss.str();
  } else {
    status = "{\"fps\":0,\"initialized\":false}";
  }

  // Safely copy to buffer
  size_t copy_len = std::min(static_cast<size_t>(buffer_size - 1), status.length());
  std::memcpy(status_buffer, status.c_str(), copy_len);
  status_buffer[copy_len] = '\0';
}

EXPORT_API void ShutdownPipeline() {
  g_pipeline.reset();
  g_raw_buffer.reset();
  g_output_buffer.reset();
}

EXPORT_API const char* GetLastError() {
  static thread_local std::string error_holder;
  error_holder = g_last_error;
  return error_holder.c_str();
}

}  // extern "C"
