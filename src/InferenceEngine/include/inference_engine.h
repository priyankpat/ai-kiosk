#pragma once

#ifdef _WIN32
  #define EXPORT_API __declspec(dllexport)
#else
  #define EXPORT_API
#endif

enum class FilterType {
  DREAMY = 0,
  CINEMATIC = 1,
  ANIME = 2,
  BACKGROUND_REPLACE = 3
};

// P/Invoke interface — these are the functions C# calls via DllImport
extern "C" {
  // Initialize the pipeline with config path and filter index
  // Returns: 0 on success, -1 on error
  EXPORT_API int InitPipeline(const char* config_path, int filter_index);

  // Process a single frame from input buffer to output buffer
  // Both buffers must be pre-allocated shared memory
  EXPORT_API void ProcessFrame(uint8_t* raw_frame_buffer, uint8_t* output_frame_buffer);

  // Switch active filter at runtime
  EXPORT_API void SetFilter(int filter_index);

  // Capture and process a high-quality still image
  // Output is written to output_path as PNG
  // Returns: 1 on success, 0 on error
  EXPORT_API int CaptureStill(const char* output_path);

  // Get current pipeline status (FPS, memory usage, etc.)
  // Output written to buffer (JSON string)
  EXPORT_API void GetStatus(char* status_buffer, int buffer_size);

  // Cleanup and shutdown pipeline
  EXPORT_API void ShutdownPipeline();

  // Get last error message
  EXPORT_API const char* GetLastError();
}
