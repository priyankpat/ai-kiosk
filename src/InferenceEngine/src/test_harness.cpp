#include "inference_engine.h"
#include <iostream>
#include <cstring>

int main(int argc, char* argv[]) {
  std::cout << "InferenceEngine Test Harness" << std::endl;

  // Initialize pipeline with first filter (dreamy)
  std::cout << "Initializing pipeline..." << std::endl;
  int result = InitPipeline("config/filters.json", 0);
  if (result != 0) {
    std::cerr << "Init failed: " << GetLastError() << std::endl;
    return 1;
  }

  std::cout << "Pipeline initialized successfully" << std::endl;

  // Get status
  char status_buffer[256];
  GetStatus(status_buffer, sizeof(status_buffer));
  std::cout << "Status: " << status_buffer << std::endl;

  // Simulate frame processing (Phase 1 stub)
  std::cout << "Processing frames..." << std::endl;
  uint8_t raw_frame[640 * 480 * 3];
  uint8_t output_frame[512 * 512 * 3];
  std::memset(raw_frame, 128, sizeof(raw_frame));

  for (int i = 0; i < 5; ++i) {
    ProcessFrame(raw_frame, output_frame);
    GetStatus(status_buffer, sizeof(status_buffer));
    std::cout << "Frame " << i << " - Status: " << status_buffer << std::endl;
  }

  // Cleanup
  std::cout << "Shutting down..." << std::endl;
  ShutdownPipeline();

  std::cout << "Test completed successfully" << std::endl;
  return 0;
}
