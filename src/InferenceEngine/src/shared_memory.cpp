#include "shared_memory.h"

#ifdef _WIN32
  #include <windows.h>
#else
  #include <fcntl.h>
  #include <sys/mman.h>
  #include <unistd.h>
#endif

SharedMemory::~SharedMemory() {
  Close();
}

bool SharedMemory::CreateOrOpen(const std::string& name, size_t size) {
  if (data_) {
    last_error_ = "Already open";
    return false;
  }

#ifdef _WIN32
  // Windows implementation using CreateFileMapping
  HANDLE mapping = CreateFileMappingA(
    INVALID_HANDLE_VALUE,
    nullptr,
    PAGE_READWRITE,
    0,  // dwMaximumSizeHigh
    static_cast<DWORD>(size),
    name.c_str()
  );

  if (!mapping) {
    last_error_ = "CreateFileMapping failed with error: " + std::to_string(GetLastError());
    return false;
  }

  // Try to open existing or create new
  void* ptr = MapViewOfFile(mapping, FILE_MAP_ALL_ACCESS, 0, 0, size);
  if (!ptr) {
    CloseHandle(mapping);
    last_error_ = "MapViewOfFile failed with error: " + std::to_string(GetLastError());
    return false;
  }

  data_ = ptr;
  size_ = size;
  handle_ = mapping;
  name_ = name;
  return true;

#else
  // POSIX implementation (for cross-platform support, if needed)
  last_error_ = "SharedMemory not implemented on this platform";
  return false;
#endif
}

void SharedMemory::Close() {
  if (!data_) return;

#ifdef _WIN32
  UnmapViewOfFile(data_);
  if (handle_) {
    CloseHandle(static_cast<HANDLE>(handle_));
  }
#endif

  data_ = nullptr;
  handle_ = nullptr;
  size_ = 0;
}
