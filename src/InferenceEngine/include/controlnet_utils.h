#pragma once

#include <cstdint>
#include <string>

// ControlNet preprocessing utilities
// Extract edges, pose, depth for conditioning the diffusion pipeline

class ControlNetUtils {
public:
  // Extract Canny edges for ControlNet canny conditioning
  // Input: BGR frame (640x480 or 512x512)
  // Output: Single-channel edge map
  static void ExtractCannyEdges(
    const uint8_t* frame,
    int width, int height,
    uint8_t* edges_output,
    int threshold1 = 100,
    int threshold2 = 200
  );

  // Extract depth map for depth conditioning
  // Uses MiDaS or similar depth estimator
  // Input: RGB frame
  // Output: Normalized depth map (0-1)
  static void ExtractDepthMap(
    const uint8_t* frame,
    int width, int height,
    float* depth_output
  );

  // Extract face landmarks using MediaPipe
  // Output: 468 3D landmarks (x, y, z per point)
  // Returns: number of faces detected
  static int ExtractFaceLandmarks(
    const uint8_t* frame,
    int width, int height,
    float* landmarks_output,  // 468 * 3 floats
    int max_faces = 1
  );

  // Extract pose keypoints using OpenPose or DWPose
  // Output: 17 2D keypoints (x, y per point) for COCO format
  // Returns: 1 if detected, 0 otherwise
  static int ExtractPoseKeypoints(
    const uint8_t* frame,
    int width, int height,
    float* keypoints_output  // 17 * 2 floats
  );

private:
  // Singleton MediaPipe Face Mesh detector (lazy initialized)
  static class MediaPipeDetector* face_detector_;

  // Singleton OpenPose pose detector
  static class OpenPoseDetector* pose_detector_;
};
