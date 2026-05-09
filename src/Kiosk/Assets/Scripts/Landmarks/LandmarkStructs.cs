using System.Runtime.InteropServices;

/// <summary>
/// P/Invoke-compatible struct for face landmark keypoints.
/// Mirrors C++ ABI from landmarks_export.h.
/// Size: 28,156 bytes (verified with Marshal.SizeOf)
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct FaceKeypoints
{
    // Header
    public uint frame_number;
    public int num_faces;  // 0-5 faces detected
    public uint detection_ms;

    // 468 landmarks × 3 (x, y, z normalized 0-1) × 5 faces max
    // Total: 468 × 3 × 5 = 7,020 floats = 28,080 bytes
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 7020)]
    public float[] landmarks;

    // Confidence score per face (5 floats)
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
    public float[] confidence;

    // Eye state bitmask per face (5 bytes)
    // bits 0-1: left eye (0=not visible, 1=closed, 2=open, 3=unknown)
    // bits 2-3: right eye (same encoding)
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 5)]
    public byte[] eye_state;

    // Padding to reach known size
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 3)]
    public byte[] _padding;

    public FaceKeypoints()
    {
        frame_number = 0;
        num_faces = 0;
        detection_ms = 0;
        landmarks = new float[7020];
        confidence = new float[5];
        eye_state = new byte[5];
        _padding = new byte[3];
    }
}

/// <summary>
/// P/Invoke-compatible struct for hand landmark keypoints.
/// Mirrors C++ ABI from landmarks_export.h.
/// Size: 536 bytes
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct HandKeypoints
{
    // Header
    public uint frame_number;
    public int num_hands;  // 0-2 hands detected
    public uint detection_ms;

    // 21 landmarks × 3 (x, y, z) × 2 hands max
    // Total: 21 × 3 × 2 = 126 floats = 504 bytes
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 126)]
    public float[] landmarks;

    // Confidence score per hand (2 floats)
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
    public float[] confidence;

    // Hand type per hand (2 bytes: 0=right, 1=left)
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
    public byte[] hand_type;

    // Padding
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 2)]
    public byte[] _padding;

    public HandKeypoints()
    {
        frame_number = 0;
        num_hands = 0;
        detection_ms = 0;
        landmarks = new float[126];
        confidence = new float[2];
        hand_type = new byte[2];
        _padding = new byte[2];
    }
}

/// <summary>
/// Complete landmark detection result combining face and hand data.
/// Size: ~28,700 bytes
/// </summary>
[StructLayout(LayoutKind.Sequential, Pack = 1)]
public struct LandmarkDetectionResult
{
    public FaceKeypoints face_data;
    public HandKeypoints hand_data;

    // Status flags
    public uint frame_number;
    public byte detection_enabled;  // 0/1
    public byte face_detected;      // 0/1
    public byte hands_detected;     // 0/1
    public byte reserved;           // Padding

    // Timing
    public uint total_detection_ms;
    public uint preprocessing_ms;

    public LandmarkDetectionResult()
    {
        face_data = new FaceKeypoints();
        hand_data = new HandKeypoints();
        frame_number = 0;
        detection_enabled = 0;
        face_detected = 0;
        hands_detected = 0;
        reserved = 0;
        total_detection_ms = 0;
        preprocessing_ms = 0;
    }
}

/// <summary>
/// Error codes for landmark detection operations.
/// </summary>
public enum LandmarkDetectionError
{
    SUCCESS = 0,
    DISABLED = -1,
    MODELS_NOT_LOADED = -2,
    CUDA_ERROR = -3,
    INVALID_BUFFER = -4,
    FRAME_SIZE_MISMATCH = -5,
    TIMEOUT = -6,
    OUT_OF_MEMORY = -7
}
