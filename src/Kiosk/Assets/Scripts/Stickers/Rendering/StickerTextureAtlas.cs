using UnityEngine;
using System.Collections.Generic;

/// <summary>
/// Manages sticker texture atlases for efficient GPU memory usage.
/// Maps stickers to atlas UV rectangles and provides lookup for rendering.
/// </summary>
[System.Serializable]
public class AtlasEntry
{
    public string category;
    public string stickerId;
    public Texture2D atlasTexture;
    public Rect uvRect;
}

public class StickerTextureAtlas : MonoBehaviour
{
    private static StickerTextureAtlas instance;

    [SerializeField] private int atlasSize = 2048;
    private Dictionary<string, AtlasEntry> atlasLookup = new Dictionary<string, AtlasEntry>();
    private Dictionary<string, Texture2D> atlases = new Dictionary<string, Texture2D>();

    public static StickerTextureAtlas Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<StickerTextureAtlas>();
                if (instance == null)
                {
                    GameObject go = new GameObject("StickerTextureAtlas");
                    instance = go.AddComponent<StickerTextureAtlas>();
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

    public void BuildAtlases()
    {
        var library = StickerLibrary.Instance;
        if (library == null)
            return;

        var categories = library.GetAllCategories();
        foreach (var category in categories)
        {
            BuildAtlasForCategory(category);
        }

        Debug.Log($"StickerTextureAtlas: Built {atlases.Count} atlases");
    }

    private void BuildAtlasForCategory(string category)
    {
        var stickers = StickerLibrary.Instance.GetStickersByCategory(category);
        if (stickers == null || stickers.Count == 0)
            return;

        List<Sprite> sprites = new List<Sprite>();
        List<Sticker> stickerList = new List<Sticker>();

        foreach (var sticker in stickers)
        {
            if (sticker.sprite != null)
            {
                sprites.Add(sticker.sprite);
                stickerList.Add(sticker);
            }
        }

        if (sprites.Count == 0)
            return;

        Texture2D atlasTexture = new Texture2D(atlasSize, atlasSize, TextureFormat.RGBA32, false);
        Rect[] packingRects = atlasTexture.PackTextures(sprites.ToArray(), 0, atlasSize);

        for (int i = 0; i < packingRects.Length; i++)
        {
            string stickerId = stickerList[i].id;
            atlasLookup[stickerId] = new AtlasEntry
            {
                category = category,
                stickerId = stickerId,
                atlasTexture = atlasTexture,
                uvRect = packingRects[i]
            };
        }

        atlases[category] = atlasTexture;
    }

    public AtlasEntry GetAtlasEntry(string stickerId)
    {
        AtlasEntry result = null;
        atlasLookup.TryGetValue(stickerId, out result);
        return result;
    }

    public Texture2D GetAtlas(string category)
    {
        Texture2D result = null;
        atlases.TryGetValue(category, out result);
        return result;
    }

    public Rect GetUVRect(string stickerId)
    {
        var entry = GetAtlasEntry(stickerId);
        return entry != null ? entry.uvRect : Rect.zero;
    }

    public int GetTotalMemoryUsage()
    {
        int total = 0;
        foreach (var atlas in atlases.Values)
        {
            if (atlas != null)
            {
                total += atlas.width * atlas.height * 4;
            }
        }
        return total;
    }
}
