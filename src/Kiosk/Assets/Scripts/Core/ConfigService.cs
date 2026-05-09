using UnityEngine;

/// <summary>
/// Service for loading and accessing application configuration.
/// Loads app.json from StreamingAssets/config/ at startup.
/// </summary>
public class ConfigService : MonoBehaviour
{
    private static ConfigService instance;
    private AppConfig config;

    public static ConfigService Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<ConfigService>();
                if (instance == null)
                {
                    GameObject go = new GameObject("ConfigService");
                    instance = go.AddComponent<ConfigService>();
                }
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        LoadConfig();
    }

    private void LoadConfig()
    {
        TextAsset configFile = Resources.Load<TextAsset>("config/app");
        if (configFile != null)
        {
            config = JsonUtility.FromJson<AppConfig>(configFile.text);
            Debug.Log($"ConfigService: Loaded configuration for {config.eventName}");
        }
        else
        {
            config = new AppConfig();
            Debug.LogWarning("ConfigService: No config file found, using defaults");
        }

        Application.targetFrameRate = config.targetFPS;
    }

    public AppConfig GetConfig()
    {
        return config ?? new AppConfig();
    }

    public float GetIdleTimeout()
    {
        return config?.idleTimeoutSeconds ?? 60f;
    }

    public bool IsMockMode()
    {
        return config?.mockMode ?? true;
    }

    public string GetEventName()
    {
        return config?.eventName ?? "Event";
    }

    public int GetMaxStickersPerPhoto()
    {
        return config?.maxStickersPerPhoto ?? 8;
    }
}
