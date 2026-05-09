#pragma once

#include <string>
#include <vector>

// Configuration for a single filter
// These are loaded from filters.json at startup

struct FilterConfig {
  int id;
  std::string name;              // "dreamy", "cinematic", "anime", "background_replace"
  std::string model_type;        // "sd-turbo", "sdxl-lightning", etc.
  std::string model_path;        // Path to SAFETENSORS or ONNX model
  std::string lora_path;         // Path to LoRA weights file
  float strength;                // Img2img strength (0.0-1.0), controls how much change
  float controlnet_scale;        // ControlNet conditioning scale (0.0-1.0)
  bool use_controlnet_canny;     // Use canny edges for conditioning
  bool use_controlnet_depth;     // Use depth map for conditioning
  int inference_steps;           // Number of diffusion steps (2-4 for streaming)
  std::string prompt;            // Base prompt for diffusion
  std::string negative_prompt;   // Negative prompt
  int seed;                      // Random seed for reproducibility

  // Portrait generation settings (Phase 3)
  int portrait_steps;            // Higher steps for quality (20-40)
  float portrait_strength;       // Usually higher for stills
};

// Global filter registry
class FilterRegistry {
public:
  // Load all filters from filters.json
  static bool LoadFilters(const std::string& config_path);

  // Get filter by ID
  static const FilterConfig* GetFilter(int id);

  // Get all filters
  static const std::vector<FilterConfig>& GetAllFilters();

  // Get filter by name
  static const FilterConfig* GetFilterByName(const std::string& name);

private:
  static std::vector<FilterConfig> filters_;
  static bool loaded_;
};
