#include "filter_configs.h"
#include <nlohmann/json.hpp>
#include <fstream>

using json = nlohmann::json;

std::vector<FilterConfig> FilterRegistry::filters_;
bool FilterRegistry::loaded_ = false;

bool FilterRegistry::LoadFilters(const std::string& config_path) {
  try {
    // For now, hardcode the 4 filters
    // In production, load from filters.json

    filters_.clear();

    // Filter 0: Dreamy
    FilterConfig dreamy;
    dreamy.id = 0;
    dreamy.name = "dreamy";
    dreamy.model_type = "sd-turbo";
    dreamy.strength = 0.55f;
    dreamy.controlnet_scale = 0.6f;
    dreamy.use_controlnet_canny = true;
    dreamy.use_controlnet_depth = false;
    dreamy.inference_steps = 2;
    dreamy.prompt = "beautiful dreamy soft portrait, glowing ethereal, fantasy";
    dreamy.negative_prompt = "blurry, low quality";
    dreamy.seed = 42;
    dreamy.portrait_steps = 30;
    dreamy.portrait_strength = 0.65f;
    filters_.push_back(dreamy);

    // Filter 1: Cinematic
    FilterConfig cinematic;
    cinematic.id = 1;
    cinematic.name = "cinematic";
    cinematic.model_type = "sd-turbo";
    cinematic.strength = 0.55f;
    cinematic.controlnet_scale = 0.6f;
    cinematic.use_controlnet_canny = false;
    cinematic.use_controlnet_depth = true;
    cinematic.inference_steps = 2;
    cinematic.prompt = "cinematic film photography, bokeh background, film grain, color graded";
    cinematic.negative_prompt = "blurry, poorly lit";
    cinematic.seed = 123;
    cinematic.portrait_steps = 30;
    cinematic.portrait_strength = 0.65f;
    filters_.push_back(cinematic);

    // Filter 2: Anime
    FilterConfig anime;
    anime.id = 2;
    anime.name = "anime";
    anime.model_type = "sd-turbo";
    anime.strength = 0.70f;
    anime.controlnet_scale = 0.6f;
    anime.use_controlnet_canny = true;
    anime.use_controlnet_depth = false;
    anime.inference_steps = 2;
    anime.prompt = "anime illustration, beautiful eyes, cel shading, illustration style";
    anime.negative_prompt = "photorealistic, blurry";
    anime.seed = 456;
    anime.portrait_steps = 30;
    anime.portrait_strength = 0.65f;
    filters_.push_back(anime);

    // Filter 3: Background Replace
    FilterConfig bg_replace;
    bg_replace.id = 3;
    bg_replace.name = "background_replace";
    bg_replace.model_type = "none";  // Uses rembg, not diffusion
    bg_replace.strength = 1.0f;
    bg_replace.controlnet_scale = 0.0f;
    bg_replace.use_controlnet_canny = false;
    bg_replace.use_controlnet_depth = false;
    bg_replace.inference_steps = 0;
    bg_replace.prompt = "";
    bg_replace.seed = 0;
    bg_replace.portrait_steps = 0;
    bg_replace.portrait_strength = 0.0f;
    filters_.push_back(bg_replace);

    loaded_ = true;
    return true;
  } catch (const std::exception& e) {
    return false;
  }
}

const FilterConfig* FilterRegistry::GetFilter(int id) {
  if (id < 0 || id >= static_cast<int>(filters_.size())) {
    return nullptr;
  }
  return &filters_[id];
}

const std::vector<FilterConfig>& FilterRegistry::GetAllFilters() {
  return filters_;
}

const FilterConfig* FilterRegistry::GetFilterByName(const std::string& name) {
  for (const auto& filter : filters_) {
    if (filter.name == name) {
      return &filter;
    }
  }
  return nullptr;
}
