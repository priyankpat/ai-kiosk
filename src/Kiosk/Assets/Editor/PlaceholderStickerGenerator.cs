using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Generates placeholder sticker assets for development.
/// Creates colored squares with sticker metadata for each category.
/// </summary>
public class PlaceholderStickerGenerator
{
    private static string[] categories = { "love", "celebration", "emoji", "nature", "royal", "music", "weather" };

    private static Color[] categoryColors = new Color[]
    {
        new Color(1f, 0.2f, 0.4f, 1f),  // love - pink
        new Color(1f, 0.8f, 0.2f, 1f),  // celebration - gold
        new Color(1f, 0.9f, 0.3f, 1f),  // emoji - yellow
        new Color(0.2f, 0.8f, 0.4f, 1f),  // nature - green
        new Color(1f, 0.7f, 0.2f, 1f),  // royal - orange
        new Color(0.6f, 0.3f, 0.8f, 1f),  // music - purple
        new Color(0.3f, 0.7f, 1f, 1f)   // weather - light blue
    };

    [MenuItem("Stickers/Generate Placeholder Assets")]
    public static void GeneratePlaceholders()
    {
        string basePath = Path.Combine(Application.dataPath, "Resources/Stickers");
        Directory.CreateDirectory(basePath);

        int stickerIndex = 0;
        foreach (var category in categories)
        {
            string categoryPath = Path.Combine(basePath, category);
            Directory.CreateDirectory(categoryPath);

            Color categoryColor = categoryColors[stickerIndex];

            Texture2D texture = CreatePlaceholderTexture(128, 128, categoryColor);
            string texturePath = Path.Combine(categoryPath, $"sticker-{category}-01.png");
            SaveTextureAsPNG(texture, texturePath);

            AssetDatabase.ImportAsset("Assets/Resources/Stickers/" + category + "/sticker-" + category + "-01.png", ImportAssetOptions.ForceUpdate);

            stickerIndex++;
        }

        AssetDatabase.Refresh();
        Debug.Log("PlaceholderStickerGenerator: Generated placeholder assets for all categories");
    }

    private static Texture2D CreatePlaceholderTexture(int width, int height, Color color)
    {
        Texture2D texture = new Texture2D(width, height, TextureFormat.RGBA32, false);

        Color[] pixels = new Color[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            pixels[i] = color;
        }

        texture.SetPixels(pixels);
        texture.Apply();

        return texture;
    }

    private static void SaveTextureAsPNG(Texture2D texture, string path)
    {
        byte[] pngData = texture.EncodeToPNG();
        File.WriteAllBytes(path, pngData);
        Object.DestroyImmediate(texture);
    }
}
