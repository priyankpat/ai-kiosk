#pragma once

#include <cstdint>
#include <cstring>

// Shared memory frame buffer protocol
// Used for zero-copy communication between components

#pragma pack(push, 1)
struct FrameBufferHeader {
  uint32_t write_index;      // Monotonic counter, readers poll for change
  uint32_t width;            // Frame width in pixels
  uint32_t height;           // Frame height in pixels
  uint8_t channels;          // 3 = RGB, 4 = RGBA
  uint8_t status;            // 0=empty, 1=ready, 2=locked
  uint16_t reserved;         // Padding
};
#pragma pack(pop)

// Layout of shared memory segment:
// Bytes 0-15: FrameBufferHeader
// Bytes 16+:  Frame data (width * height * channels bytes, row-major RGB)

class FrameBuffer {
public:
  static constexpr size_t HEADER_SIZE = sizeof(FrameBufferHeader);

  // Create or open a named shared memory segment
  static FrameBuffer* Open(const char* name, size_t frame_size);

  // Get pointer to header
  FrameBufferHeader* Header() const {
    return reinterpret_cast<FrameBufferHeader*>(data_);
  }

  // Get pointer to frame data (after header)
  uint8_t* Data() const {
    return data_ + HEADER_SIZE;
  }

  // Total size of buffer (header + frame data)
  size_t TotalSize() const { return total_size_; }

  // Write frame data and increment write_index atomically
  void WriteFrame(const uint8_t* frame_data, uint32_t width, uint32_t height, uint8_t channels);

  // Poll for new frame (non-blocking)
  bool TryReadFrame(uint32_t& out_index);

  // Cleanup
  void Close();

  ~FrameBuffer();

private:
  FrameBuffer() = default;

  uint8_t* data_ = nullptr;
  size_t total_size_ = 0;
  void* handle_ = nullptr;  // Platform-specific handle (HANDLE on Windows)
};
