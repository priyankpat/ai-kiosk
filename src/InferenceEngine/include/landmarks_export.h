#pragma once

#include <cstdint>

// =============================================================================
// LANDMARK DETECTION EXPORT INTERFACE
// =============================================================================
// Real-time face and hand landmark detection for sticker rendering
// Exports MediaPipe Face Mesh (468 points) and Hands (21 points × 2) via P/Invoke
//
// All coordinates are normalized to image space (0.0-1.0)
// All functions are NOT thread-safe; call from single thread only
// =============================================================================

#ifdef _WIN32
  #define EXPORT_API __declspec(dllexport)
#else
  #define EXPORT_API
#endif

// =============================================================================
// ERROR CODES
// =============================================================================

enum class LandmarkDetectionError : int32_t {
  SUCCESS = 0,                    ///< Operation successful
  DISABLED = -1,                  ///< Detection disabled (call EnableLandmarkDetection)
  MODELS_NOT_LOADED = -2,         ///< Models not loaded (call LoadLandmarkModels)
  CUDA_ERROR = -3,                ///< GPU error during inference
  INVALID_BUFFER = -4,            ///< Null or invalid buffer pointer
  FRAME_SIZE_MISMATCH = -5,       ///< Frame not 640×480
  TIMEOUT = -6,                   ///< Detection timeout (GPU stalled)
  OUT_OF_MEMORY = -7              ///< Insufficient GPU/system memory
};

// =============================================================================
// DATA STRUCTURES
// =============================================================================

/// Face landmarks from MediaPipe Face Mesh (468 points)
/// Storage: 5 faces × 468 points × 3 floats = 7,020 floats
#pragma pack(push, 1)
struct FaceKeypoints {
  /// Monotonic frame counter (increments with each detection call)
  uint32_t frame_number;

  /// Number of detected faces (0-5)
  int32_t num_faces;

  /// Latency of detection in milliseconds
  uint32_t detection_ms;

  /// Per-face landmark array: face_id -> 468 landmarks × 3 coordinates
  /// Coordinates are normalized to image space:
  ///   x: 0.0 (left) to 1.0 (right)
  ///   y: 0.0 (top) to 1.0 (bottom)
  ///   z: 0.0 (far) to 1.0 (near, relative to face)
  ///
  /// MediaPipe Face Mesh landmark indices:
  ///   0-16:     Silhouette (jaw outline)
  ///   17-21:    Left eyebrow
  ///   22-26:    Right eyebrow
  ///   27-29:    Nose (tip, base)
  ///   30-35:    Eyes and eye outline
  ///   36-47:    Mouth
  ///   48-467:   Face topology and contours
  float landmarks[5][468 * 3];

  /// Per-face detection confidence (0.0-1.0)
  /// Values below threshold (default 0.5) indicate unreliable detection
  float confidence[5];

  /// Eye state bitmask per face
  /// Bits 0-1: left eye state (0=closed, 1=open, 2=occluded, 3=untracked)
  /// Bits 2-3: right eye state
  /// Bits 4-7: reserved
  uint8_t eye_state[5];
};
#pragma pack(pop)

/// Hand landmarks from MediaPipe Hands (21 points per hand)
/// Storage: 2 hands × 21 points × 3 floats = 126 floats
#pragma pack(push, 1)
struct HandKeypoints {
  /// Monotonic frame counter
  uint32_t frame_number;

  /// Number of detected hands (0, 1, or 2)
  int32_t num_hands;

  /// Latency of detection in milliseconds
  uint32_t detection_ms;

  /// Per-hand landmark array: hand_id -> 21 landmarks × 3 coordinates
  /// Normalized image space coordinates (x, y, z)
  ///
  /// Hand skeleton indices:
  ///   0:    Wrist (base of hand)
  ///   1-4:  Thumb (MCP, PIP, DIP, TIP joints)
  ///   5-8:  Index finger
  ///   9-12: Middle finger
  ///   13-16: Ring finger
  ///   17-20: Pinky finger
  float landmarks[2][21 * 3];

  /// Per-hand detection confidence (0.0-1.0)
  /// Includes tracking stability
  float confidence[2];

  /// Hand type (handedness) per hand
  /// 0 = right hand, 1 = left hand
  uint8_t hand_type[2];
};
#pragma pack(pop)

/// Combined detection result for GetFaceAndHands()
#pragma pack(push, 1)
struct LandmarkDetectionResult {
  /// Face detection data
  FaceKeypoints face_data;

  /// Hand detection data
  HandKeypoints hand_data;

  /// Frame counter (synchronized across face and hand)
  uint32_t frame_number;

  /// Is landmark detection currently enabled?
  uint8_t detection_enabled;

  /// Were any faces detected?
  uint8_t face_detected;

  /// Were any hands detected?
  uint8_t hands_detected;

  /// Reserved for alignment
  uint8_t reserved;

  /// Total detection time (face + hand inference)
  uint32_t total_detection_ms;

  /// Image preprocessing time
  uint32_t preprocessing_ms;
};
#pragma pack(pop)

// =============================================================================
// P/INVOKE INTERFACE
// =============================================================================

extern "C" {

// =========================================================================
// Control Functions
// =========================================================================

/// Enable or disable real-time landmark detection
///
/// When disabled, all Get*Keypoints functions return DISABLED error.
/// Reduces GPU load by ~200MB VRAM and ~20ms per frame.
///
/// \param enable Non-zero to enable, 0 to disable
/// \return SUCCESS (0) on success, or error code
///
/// \note Models must be loaded separately via LoadLandmarkModels()
/// \note Can be called multiple times without side effects
EXPORT_API int EnableLandmarkDetection(int enable);

/// Load landmark detection models from disk
///
/// Loads MediaPipe Face Mesh and Hands models to GPU memory.
/// Called automatically by EnableLandmarkDetection() but can be pre-loaded.
///
/// \param model_dir Path to directory containing:
///                  - face_landmark_model.tflite
///                  - hand_landmark_model.tflite
///                  - hand_detection_model.tflite (optional, for region of interest)
///
/// \return SUCCESS (0) on success
/// \return MODELS_NOT_LOADED (-2) if model files not found
/// \return CUDA_ERROR (-3) if GPU loading fails
/// \return OUT_OF_MEMORY (-7) if insufficient VRAM
///
/// \note NOT thread-safe; call during initialization only
/// \note Blocks for ~100-300ms during GPU copy
/// \note Consumes ~200MB VRAM
EXPORT_API int LoadLandmarkModels(const char* model_dir);

/// Unload and free landmark detection models
///
/// Releases all allocated VRAM for models.
/// Useful for freeing GPU memory during long inference-only periods.
///
/// \return SUCCESS (0) on success
///
/// \note Can call EnableLandmarkDetection(1) again to reload
EXPORT_API int UnloadLandmarkModels();

/// Set detection confidence thresholds
///
/// Detections below the specified threshold are discarded.
/// Higher threshold = more selective, fewer false positives
/// Lower threshold = higher recall, more false positives
///
/// \param face_threshold Face detection threshold (0.0-1.0), default 0.5
/// \param hand_threshold Hand detection threshold (0.0-1.0), default 0.5
///
/// \return SUCCESS (0) on success
/// \return INVALID_BUFFER (-4) if thresholds out of range
///
/// \note Recommended values: 0.3-0.4 (permissive), 0.5 (balanced), 0.7-0.8 (strict)
EXPORT_API int SetLandmarkDetectionThreshold(float face_threshold, float hand_threshold);

// =========================================================================
// Detection Functions
// =========================================================================

/// Extract face landmarks from input frame
///
/// Detects one or more faces and extracts 468 landmarks per face.
/// Runs MediaPipe Face Mesh model on frame.
///
/// \param raw_frame_buffer Pointer to frame data (640×480 RGB, uint8_t)
///                         Must be 640*480*3 = 921,600 bytes
///                         Layout: [R0 G0 B0 R1 G1 B1 ...] (row-major)
/// \param face_output Pointer to FaceKeypoints struct (caller-allocated)
///                    Must have space for 28,156 bytes
///
/// \return Number of faces detected (>= 0)
/// \return DISABLED (-1) if detection not enabled
/// \return MODELS_NOT_LOADED (-2) if models not loaded
/// \return CUDA_ERROR (-3) on GPU error
/// \return INVALID_BUFFER (-4) if buffer pointers are null
/// \return FRAME_SIZE_MISMATCH (-5) if frame not 640×480
/// \return TIMEOUT (-6) if GPU inference timeout
///
/// \note BLOCKING: ~15-20ms GPU time
/// \note NOT thread-safe; call from single thread only
/// \note Output valid only when return >= 0
/// \note up to 5 faces supported in single call
EXPORT_API int GetFaceKeypoints(
  const uint8_t* raw_frame_buffer,
  FaceKeypoints* face_output
);

/// Extract hand landmarks from input frame
///
/// Detects left and/or right hands and extracts 21 landmarks per hand.
/// Runs MediaPipe Hands model on frame.
/// Detects both hands simultaneously in single pass.
///
/// \param raw_frame_buffer Pointer to frame data (640×480 RGB)
///                         Must be 921,600 bytes, row-major RGB layout
/// \param hand_output Pointer to HandKeypoints struct (caller-allocated)
///                    Must have space for 536 bytes
/// \param hand_mask Optional pointer to hand segmentation mask output
///                  If provided, must be 640×480 bytes (uint8_t)
///                  Output: 0=no hand, 1-128=left hand, 129-255=right hand
///                  Can be nullptr to skip mask generation
///
/// \return Number of hands detected (0, 1, or 2)
/// \return DISABLED (-1) if detection not enabled
/// \return MODELS_NOT_LOADED (-2) if models not loaded
/// \return CUDA_ERROR (-3) on GPU error
/// \return INVALID_BUFFER (-4) if buffer pointers invalid
/// \return FRAME_SIZE_MISMATCH (-5) if frame not 640×480
/// \return TIMEOUT (-6) if inference timeout
///
/// \note BLOCKING: ~8-12ms GPU time (detection + landmark estimation)
/// \note NOT thread-safe
/// \note Hand detection is order-invariant; check hand_type[i] to identify left vs right
/// \note Requires hand_detection_model for multi-hand tracking (v1.1+)
EXPORT_API int GetHandKeypoints(
  const uint8_t* raw_frame_buffer,
  HandKeypoints* hand_output,
  uint8_t* hand_mask = nullptr
);

/// Combined face and hand detection in single pass
///
/// Fused inference for both face and hands.
/// More efficient than calling GetFaceKeypoints() and GetHandKeypoints() separately.
/// Shared preprocessing and GPU batching.
///
/// \param raw_frame_buffer Pointer to frame data (640×480 RGB)
///                         Must be 921,600 bytes
/// \param result Pointer to LandmarkDetectionResult struct (caller-allocated)
///              Must have space for ~28,700 bytes
///
/// \return SUCCESS (0) if detection completed (check face_detected/hands_detected flags)
/// \return DISABLED (-1) if detection not enabled
/// \return MODELS_NOT_LOADED (-2) if models not loaded
/// \return CUDA_ERROR (-3) on GPU error
/// \return INVALID_BUFFER (-4) if buffer pointers invalid
/// \return FRAME_SIZE_MISMATCH (-5) if frame not 640×480
/// \return TIMEOUT (-6) if inference timeout
///
/// \note BLOCKING: ~20-25ms GPU time (faster than separate calls)
/// \note RECOMMENDED: Use this function instead of separate face/hand calls
/// \note NOT thread-safe
/// \note Output valid only when return == 0
/// \note Check result.face_detected and result.hands_detected flags for presence
EXPORT_API int GetFaceAndHands(
  const uint8_t* raw_frame_buffer,
  LandmarkDetectionResult* result
);

// =========================================================================
// Diagnostics
// =========================================================================

/// Get landmark detection statistics as JSON
///
/// Retrieves performance metrics and detection statistics.
/// Output is JSON-formatted string.
///
/// \param stats_buffer Char buffer for output (caller-allocated)
/// \param buffer_size Size of stats_buffer in bytes
///                   Recommend >= 1024 bytes
///
/// \return SUCCESS (0) if stats written
/// \return INVALID_BUFFER (-4) if buffer_size < output size or buffer null
///
/// \note Output format (JSON):
///   {
///     "enabled": true,
///     "models_loaded": true,
///     "face_threshold": 0.5,
///     "hand_threshold": 0.5,
///     "last_frame_faces": 1,
///     "last_frame_hands": 2,
///     "avg_face_detect_ms": 18.5,
///     "avg_hand_detect_ms": 10.2,
///     "total_frames_processed": 1523,
///     "total_faces_detected": 1847,
///     "total_hands_detected": 3102,
///     "gpu_memory_mb": 215
///   }
///
/// \note Thread-safe for reading
EXPORT_API int GetLandmarkDetectionStats(
  char* stats_buffer,
  int buffer_size
);

/// Get last error message from landmark detection
///
/// \return Pointer to error message string (null-terminated)
///         Returns empty string "" if no error
///         Pointer is valid until next DLL call
///
/// \note Thread-safe for reading
EXPORT_API const char* GetLandmarkDetectionLastError();

} // extern "C"

// =============================================================================
// CONSTANTS
// =============================================================================

namespace LandmarkConstants {
  // Frame dimensions (fixed)
  constexpr int INPUT_WIDTH = 640;
  constexpr int INPUT_HEIGHT = 480;
  constexpr int INPUT_CHANNELS = 3;  // RGB
  constexpr size_t INPUT_BUFFER_SIZE = INPUT_WIDTH * INPUT_HEIGHT * INPUT_CHANNELS;

  // Face mesh
  constexpr int FACE_LANDMARKS_COUNT = 468;
  constexpr int MAX_FACES = 5;
  constexpr size_t FACE_KEYPOINTS_SIZE = sizeof(FaceKeypoints);

  // Hands
  constexpr int HAND_LANDMARKS_COUNT = 21;
  constexpr int MAX_HANDS = 2;
  constexpr size_t HAND_KEYPOINTS_SIZE = sizeof(HandKeypoints);

  // Combined result
  constexpr size_t DETECTION_RESULT_SIZE = sizeof(LandmarkDetectionResult);

  // Default thresholds
  constexpr float DEFAULT_FACE_THRESHOLD = 0.5f;
  constexpr float DEFAULT_HAND_THRESHOLD = 0.5f;

  // Performance targets
  constexpr int TARGET_FACE_DETECT_MS = 18;
  constexpr int TARGET_HAND_DETECT_MS = 10;
  constexpr int TARGET_COMBINED_DETECT_MS = 25;

  // GPU memory requirements
  constexpr int GPU_MEMORY_MB = 200;  // Approximate VRAM for loaded models
}

#endif // LANDMARKS_EXPORT_H
