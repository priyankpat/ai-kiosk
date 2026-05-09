#pragma once

#include <cstdint>
#include <string>

// Windows named shared memory wrapper
// Provides simple create/open/close interface for named memory regions

class SharedMemory {
public:
  SharedMemory() = default;
  ~SharedMemory();

  // Create a new named shared memory region
  // If already exists, opens it instead
  // Returns true on success
  bool CreateOrOpen(const std::string& name, size_t size);

  // Get pointer to the memory
  void* GetPtr() const { return data_; }

  // Get size
  size_t GetSize() const { return size_; }

  // Close and unlink the memory region
  void Close();

  // Get last error
  const std::string& GetLastError() const { return last_error_; }

private:
  void* data_ = nullptr;
  size_t size_ = 0;
  void* handle_ = nullptr;  // HANDLE on Windows
  std::string name_;
  std::string last_error_;
};
