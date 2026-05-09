using UnityEngine;
using UnityEditor;
using System.IO;

/// <summary>
/// Asset postprocessor for validating sticker asset integrity.
/// Enforces texture format, dimensions, and metadata requirements.
/// </summary>
public class StickerAssetValidator : AssetPostprocessor
{
    private void OnPostprocessTexture()
    {
        if (!assetPath.Contains("Resources/Stickers"))
            return;

        Texture2D texture = assetImporter.GetInstanceID() != 0 ?
            AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath) : null;

        if (texture == null)
            return;

        TextureImporter importer = (TextureImporter)assetImporter;

        if (importer.textureType != TextureImporterType.Default)
        {
            importer.textureType = TextureImporterType.Default;
            importer.SaveAndReimport();
        }

        if (importer.textureCompression != TextureImporterCompression.Uncompressed)
        {
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }

        if (importer.filterMode != FilterMode.Bilinear)
        {
            importer.filterMode = FilterMode.Bilinear;
            importer.SaveAndReimport();
        }

        if (!IsPowerOfTwo(texture.width) || !IsPowerOfTwo(texture.height))
        {
            Debug.LogWarning($"StickerAssetValidator: {assetPath} dimensions ({texture.width}x{texture.height}) are not power-of-two. Consider resizing.");
        }

        if (texture.width < 64 || texture.height < 64)
        {
            Debug.LogWarning($"StickerAssetValidator: {assetPath} is too small ({texture.width}x{texture.height}). Minimum 64x64.");
        }

        if (texture.width > 2048 || texture.height > 2048)
        {
            Debug.LogWarning($"StickerAssetValidator: {assetPath} is too large ({texture.width}x{texture.height}). Maximum 2048x2048.");
        }

        FileInfo fileInfo = new FileInfo(Path.Combine(Application.dataPath, assetPath.Substring("Assets/".Length)));
        if (fileInfo.Exists && fileInfo.Length > 5 * 1024 * 1024)
        {
            Debug.LogWarning($"StickerAssetValidator: {assetPath} is too large ({fileInfo.Length / (1024 * 1024)}MB). Maximum 5MB.");
        }
    }

    private bool IsPowerOfTwo(int value)
    {
        return (value & (value - 1)) == 0 && value != 0;
    }
}
