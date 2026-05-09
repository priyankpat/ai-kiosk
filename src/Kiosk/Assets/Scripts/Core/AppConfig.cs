using UnityEngine;

/// <summary>
/// Application configuration loaded from StreamingAssets/config/app.json.
/// Controls FPS target, idle timeouts, display settings, and mock mode.
/// </summary>
[System.Serializable]
public class AppConfig
{
    public int targetFPS = 30;
    public float idleTimeoutSeconds = 60f;
    public int displayWidth = 1920;
    public int displayHeight = 1080;
    public int secondaryDisplayIndex = 1;
    public string eventName = "Event";
    public string capturesDirectory = "captures";
    public bool enablePrinting = false;
    public int maxStickersPerPhoto = 8;
    public bool mockMode = true;
}
