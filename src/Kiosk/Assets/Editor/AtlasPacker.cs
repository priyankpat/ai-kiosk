using UnityEngine;
using UnityEditor;
using System.Collections.Generic;
using System.IO;

/// <summary>
/// Editor tool to pack sticker sprites into texture atlases per category.
/// Generates atlases_manifest.json for runtime lookup.
/// </summary>
public class AtlasPacker
{
    [System.Serializable]
    private class AtlasManifest
    {
        public List<AtlasEntry> atlases = new List<AtlasEntry>();
    }

    [System.Serializable]
    private class AtlasEntry
    {
        public string category;
        public string atlasPath;
        public List<StickerAtlasInfo> stickers = new List<StickerAtlasInfo>();
    }

    [System.Serializable]
    private class StickerAtlasInfo
    {
        public string stickerId;
        public float x, y, width, height;
    }

    [MenuItem("Stickers/Build Atlases")]
    public static void BuildAtlases()
    {
        string resourcesPath = Path.Combine(Application.dataPath, "Resources/Stickers");
        string atlasOutputPath = Path.Combine(Application.dataPath, "Stickers/Atlases");
        Directory.CreateDirectory(atlasOutputPath);

        AtlasManifest manifest = new AtlasManifest();
        string[] categories = Directory.GetDirectories(resourcesPath);

        foreach (var categoryPath in categories)
        {
            string categoryName = Path.GetFileName(categoryPath);
            string[] stickerFiles = Directory.GetFiles(categoryPath, "*.png");

            if (stickerFiles.Length == 0)
                continue;

            List<Texture2D> textures = new List<Texture2D>();
            List<string> stickerIds = new List<string>();

            foreach (var stickerFile in stickerFiles)
            {
                string relativePath = "Assets/Resources/Stickers/" + categoryName + "/" + Path.GetFileName(stickerFile);
                Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(relativePath);

                if (sprite != null && sprite.texture != null)
                {
                    textures.Add(sprite.texture);
                    stickerIds.Add(Path.GetFileNameWithoutExtension(stickerFile));
                }
            }

            if (textures.Count == 0)
                continue;

            Texture2D atlas = new Texture2D(2048, 2048, TextureFormat.RGBA32, false);
            Rect[] rects = atlas.PackTextures(textures.ToArray(), 0, 2048);

            string atlasPath = Path.Combine(atlasOutputPath, categoryName + "_atlas.png");
            byte[] pngData = atlas.EncodeToPNG();
            File.WriteAllBytes(atlasPath, pngData);

            AtlasEntry entry = new AtlasEntry
            {
                category = categoryName,
                atlasPath = "Assets/Stickers/Atlases/" + categoryName + "_atlas.png"
            };

            for (int i = 0; i < stickerIds.Count; i++)
            {
                entry.stickers.Add(new StickerAtlasInfo
                {
                    stickerId = stickerIds[i],
                    x = rects[i].x,
                    y = rects[i].y,
                    width = rects[i].width,
                    height = rects[i].height
                });
            }

            manifest.atlases.Add(entry);

            Object.DestroyImmediate(atlas);
        }

        string manifestPath = Path.Combine(Application.streamingAssetsPath, "stickers/atlases_manifest.json");
        Directory.CreateDirectory(Path.GetDirectoryName(manifestPath));
        File.WriteAllText(manifestPath, JsonUtility.ToJson(manifest, true));

        AssetDatabase.Refresh();
        Debug.Log($"AtlasPacker: Built {manifest.atlases.Count} atlases");
    }
}
