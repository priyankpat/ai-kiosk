cmake_minimum_required(VERSION 3.22)
project(InferenceEngine CXX CUDA)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)
set(CMAKE_CUDA_STANDARD 17)

# Windows-specific settings
if(WIN32)
  add_definitions(-D_WIN32_WINNT=0x0A00)  # Windows 10
  set(CMAKE_WINDOWS_EXPORT_ALL_SYMBOLS ON)
endif()

# Find required packages
find_package(CUDA REQUIRED)
find_package(TensorRT REQUIRED)
find_package(OpenCV REQUIRED COMPONENTS core imgproc)

# Optional: nlohmann_json for JSON parsing (filter configs)
find_package(nlohmann_json QUIET)
if(NOT nlohmann_json_FOUND)
  message(STATUS "nlohmann_json not found, using header-only mode")
endif()

# Source files
set(SOURCES
  src/inference_engine.cpp
  src/shared_memory.cpp
  src/stream_diffusion_pipeline.cpp
  src/controlnet_utils.cpp
  src/camera_capture.cpp
  src/filter_configs.cpp
)

set(HEADERS
  include/inference_engine.h
  include/shared_memory.h
  include/stream_diffusion_pipeline.h
  include/controlnet_utils.h
  include/camera_capture.h
  include/filter_configs.h
  include/frame_buffer.h
)

# Build as shared library (DLL on Windows)
add_library(InferenceEngine SHARED ${SOURCES} ${HEADERS})

target_include_directories(InferenceEngine
  PUBLIC
    ${CMAKE_CURRENT_SOURCE_DIR}/include
  PRIVATE
    ${CUDA_INCLUDE_DIRS}
    ${TensorRT_INCLUDE_DIRS}
    ${OpenCV_INCLUDE_DIRS}
)

target_link_libraries(InferenceEngine
  PUBLIC
    ${CUDA_LIBRARIES}
    ${TensorRT_LIBRARIES}
    ${OpenCV_LIBS}
    cuda
    nvinfer
    nvinfer_plugin
)

# Optional: link nlohmann_json if available
if(nlohmann_json_FOUND)
  target_link_libraries(InferenceEngine PRIVATE nlohmann_json::nlohmann_json)
endif()

# Set output directory
set_target_properties(InferenceEngine PROPERTIES
  LIBRARY_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/lib"
  RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/bin"
)

if(WIN32)
  set_target_properties(InferenceEngine PROPERTIES
    PREFIX ""
    SUFFIX ".dll"
  )
endif()

# Optional: build test console app
option(BUILD_TESTS "Build test harness" ON)
if(BUILD_TESTS)
  add_executable(InferenceTest src/test_harness.cpp)
  target_link_libraries(InferenceTest InferenceEngine)
  target_include_directories(InferenceTest PRIVATE ${CMAKE_CURRENT_SOURCE_DIR}/include)
  set_target_properties(InferenceTest PROPERTIES
    RUNTIME_OUTPUT_DIRECTORY "${CMAKE_BINARY_DIR}/bin"
  )
endif()

# Print configuration info
message(STATUS "InferenceEngine Configuration:")
message(STATUS "  CUDA Path: ${CUDA_TOOLKIT_ROOT_DIR}")
message(STATUS "  TensorRT Path: ${TensorRT_INCLUDE_DIR}")
message(STATUS "  OpenCV Libs: ${OpenCV_LIBS}")
