using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Singleton registry of all available stickers.
/// Loads from StreamingAssets/stickers/registry.json.
/// Caches loaded sprites in memory.
/// </summary>
public class StickerLibrary : MonoBehaviour
{
    private static StickerLibrary instance;

    [SerializeField] private string registryPath = "stickers/registry";
    private Dictionary<string, Sticker> stickersById = new Dictionary<string, Sticker>();
    private Dictionary<string, List<Sticker>> stickersByCategory = new Dictionary<string, List<Sticker>>();
    private List<string> categories = new List<string>();

    public static StickerLibrary Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<StickerLibrary>();
                if (instance == null)
                {
                    GameObject go = new GameObject("StickerLibrary");
                    instance = go.AddComponent<StickerLibrary>();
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
    }

    private void Start()
    {
        LoadRegistry();
    }

    public void LoadRegistry()
    {
        stickersById.Clear();
        stickersByCategory.Clear();
        categories.Clear();

        TextAsset registryJson = Resources.Load<TextAsset>(registryPath);
        if (registryJson == null)
        {
            Debug.LogError($"StickerLibrary: Registry not found at {registryPath}");
            return;
        }

        var registryData = JsonUtility.FromJson<StickerRegistryData>(registryJson.text);
        if (registryData?.stickers == null)
        {
            Debug.LogError("StickerLibrary: Registry has no stickers");
            return;
        }

        foreach (var stickerData in registryData.stickers)
        {
            Sticker sticker = new Sticker
            {
                id = stickerData.id,
                name = stickerData.name,
                category = stickerData.category,
                tags = stickerData.tags != null ? new List<string>(stickerData.tags) : new List<string>(),
                width = stickerData.width,
                height = stickerData.height,
                defaultScale = stickerData.defaultScale > 0 ? stickerData.defaultScale : 1.0f,
                flipX = stickerData.flipX,
                flipY = stickerData.flipY
            };

            // Load sprite from Resources
            string spritePath = $"Stickers/{stickerData.category}/{stickerData.id}";
            Sprite sprite = Resources.Load<Sprite>(spritePath);
            if (sprite != null)
            {
                sticker.sprite = sprite;
            }
            else
            {
                Debug.LogWarning($"StickerLibrary: Sprite not found for {sticker.id} at {spritePath}");
            }

            stickersById[sticker.id] = sticker;

            // Index by category
            if (!stickersByCategory.ContainsKey(sticker.category))
            {
                stickersByCategory[sticker.category] = new List<Sticker>();
                categories.Add(sticker.category);
            }
            stickersByCategory[sticker.category].Add(sticker);
        }

        Debug.Log($"StickerLibrary: Loaded {stickersById.Count} stickers in {categories.Count} categories");
    }

    public Sticker GetStickerById(string id)
    {
        Sticker result = null;
        stickersById.TryGetValue(id, out result);
        return result;
    }

    public List<Sticker> GetStickersByCategory(string category)
    {
        List<Sticker> result = null;
        stickersByCategory.TryGetValue(category, out result);
        return result ?? new List<Sticker>();
    }

    public List<Sticker> SearchByTag(string tag)
    {
        return stickersById.Values
            .Where(s => s.HasTag(tag))
            .ToList();
    }

    public List<Sticker> SearchByName(string query)
    {
        string lower = query.ToLower();
        return stickersById.Values
            .Where(s => s.name.ToLower().Contains(lower))
            .ToList();
    }

    public List<string> GetAllCategories()
    {
        return new List<string>(categories);
    }

    public List<Sticker> GetAllStickers()
    {
        return new List<Sticker>(stickersById.Values);
    }

    public int GetTotalStickerCount()
    {
        return stickersById.Count;
    }

    [System.Serializable]
    private class StickerRegistryData
    {
        public List<StickerData> stickers;
    }

    [System.Serializable]
    private class StickerData
    {
        public string id;
        public string name;
        public string category;
        public string[] tags;
        public int width;
        public int height;
        public float defaultScale;
        public bool flipX;
        public bool flipY;
    }
}
