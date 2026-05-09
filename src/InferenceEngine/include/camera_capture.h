#pragma once

#include <cstdint>
#include <string>

// Camera capture abstraction
// Uses DirectShow or Windows.Media.Capture on Windows

class CameraCapture {
public:
  CameraCapture() = default;
  ~CameraCapture();

  // Initialize camera with specified resolution and FPS
  // Returns true on success
  bool Initialize(int width, int height, int fps);

  // Capture next frame from camera
  // Frame is returned as RGB bytes
  // Returns true if frame captured, false on error
  bool CaptureFrame(uint8_t* output_buffer, size_t buffer_size);

  // List available camera devices
  static std::vector<std::string> ListDevices();

  // Get current resolution
  int GetWidth() const { return width_; }
  int GetHeight() const { return height_; }
  int GetFps() const { return fps_; }

  // Get last error
  const std::string& GetLastError() const { return last_error_; }

private:
  void* capture_handle_ = nullptr;  // Platform-specific handle
  int width_ = 0;
  int height_ = 0;
  int fps_ = 0;
  std::string last_error_;
};
