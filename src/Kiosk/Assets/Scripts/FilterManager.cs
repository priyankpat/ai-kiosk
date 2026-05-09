using UnityEngine;

/// <summary>
/// Manages available filters and provides high-level filtering operations.
/// </summary>
public class FilterManager : MonoBehaviour
{
    [System.Serializable]
    public class FilterInfo
    {
        public int id;
        public string name;
        public string description;
        public Color accentColor = Color.white;
    }

    [SerializeField] private FilterInfo[] availableFilters = new FilterInfo[]
    {
        new FilterInfo { id = 0, name = "Dreamy", description = "Soft, ethereal aesthetic", accentColor = new Color(0.8f, 0.6f, 1f) },
        new FilterInfo { id = 1, name = "Cinematic", description = "Professional film look", accentColor = new Color(0.8f, 0.9f, 1f) },
        new FilterInfo { id = 2, name = "Anime", description = "Stylized illustration", accentColor = new Color(1f, 0.7f, 0.9f) },
        new FilterInfo { id = 3, name = "Background Replace", description = "Custom backdrop", accentColor = new Color(0.6f, 1f, 0.8f) }
    };

    private int currentFilterIndex = 0;

    public static FilterManager Instance { get; private set; }

    // Events
    public event System.Action<int> OnFilterChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>
    /// Switch to a different filter.
    /// </summary>
    public bool SwitchFilter(int filterId)
    {
        if (!IsValidFilter(filterId))
        {
            Debug.LogError($"Invalid filter ID: {filterId}");
            return false;
        }

        if (InferenceService.Instance != null && InferenceService.Instance.IsInitialized)
        {
            if (!InferenceService.Instance.SwitchFilter(filterId))
            {
                return false;
            }
        }

        currentFilterIndex = filterId;
        OnFilterChanged?.Invoke(filterId);
        Debug.Log($"Switched to filter: {GetFilterName(filterId)}");
        return true;
    }

    /// <summary>
    /// Get information about a filter.
    /// </summary>
    public FilterInfo GetFilterInfo(int filterId)
    {
        if (IsValidFilter(filterId))
        {
            return availableFilters[filterId];
        }
        return null;
    }

    /// <summary>
    /// Get all available filters.
    /// </summary>
    public FilterInfo[] GetAllFilters()
    {
        return availableFilters;
    }

    /// <summary>
    /// Get current filter ID.
    /// </summary>
    public int GetCurrentFilterId()
    {
        return currentFilterIndex;
    }

    /// <summary>
    /// Get filter name by ID.
    /// </summary>
    public string GetFilterName(int filterId)
    {
        FilterInfo info = GetFilterInfo(filterId);
        return info?.name ?? "Unknown";
    }

    /// <summary>
    /// Cycle to next filter.
    /// </summary>
    public void NextFilter()
    {
        int nextId = (currentFilterIndex + 1) % availableFilters.Length;
        SwitchFilter(nextId);
    }

    /// <summary>
    /// Cycle to previous filter.
    /// </summary>
    public void PreviousFilter()
    {
        int prevId = (currentFilterIndex - 1 + availableFilters.Length) % availableFilters.Length;
        SwitchFilter(prevId);
    }

    /// <summary>
    /// Check if filter ID is valid.
    /// </summary>
    private bool IsValidFilter(int filterId)
    {
        return filterId >= 0 && filterId < availableFilters.Length;
    }
}
