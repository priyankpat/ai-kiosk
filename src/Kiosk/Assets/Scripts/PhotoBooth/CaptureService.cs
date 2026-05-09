using UnityEngine;
using System;
using System.Collections;
using System.IO;

/// <summary>
/// Service for capturing stills, compositing stickers, and saving captures.
/// </summary>
public class CaptureService : MonoBehaviour
{
    [SerializeField] private string captureDirectory = "captures";
    [SerializeField] private float mockProcessingDelay = 2f;

    public event Action<Texture2D> OnPortraitReady;

    private void OnEnable()
    {
        string path = Path.Combine(Application.persistentDataPath, captureDirectory);
        Directory.CreateDirectory(path);
    }

    public void CaptureAndProcess(Texture2D rawFrame, CaptureResult result)
    {
        StartCoroutine(ProcessCapture(rawFrame, result));
    }

    private IEnumerator ProcessCapture(Texture2D rawFrame, CaptureResult result)
    {
        result.rawFrame = rawFrame;

        yield return new WaitForSeconds(mockProcessingDelay);

        Texture2D portrait = CreateMockPortrait(rawFrame);
        result.portraitFrame = portrait;
        OnPortraitReady?.Invoke(portrait);

        SaveCapture(result);
    }

    private Texture2D CreateMockPortrait(Texture2D rawFrame)
    {
        Texture2D portrait = new Texture2D(rawFrame.width, rawFrame.height, TextureFormat.RGB24, false);
        Color[] pixels = rawFrame.GetPixels();

        for (int i = 0; i < pixels.Length; i++)
        {
            Color c = pixels[i];
            float gray = c.r * 0.299f + c.g * 0.587f + c.b * 0.114f;
            float sepia = gray * 0.9f;
            pixels[i] = new Color(sepia * 1.2f, sepia, sepia * 0.8f, c.a);
        }

        portrait.SetPixels(pixels);
        portrait.Apply();
        return portrait;
    }

    private void SaveCapture(CaptureResult result)
    {
        string basePath = Path.Combine(Application.persistentDataPath, captureDirectory);
        string capturePath = Path.Combine(basePath, result.captureId);
        Directory.CreateDirectory(capturePath);

        if (result.rawFrame != null)
        {
            byte[] rawPng = result.rawFrame.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(capturePath, "raw.png"), rawPng);
        }

        if (result.portraitFrame != null)
        {
            byte[] portraitPng = result.portraitFrame.EncodeToPNG();
            File.WriteAllBytes(Path.Combine(capturePath, "portrait.png"), portraitPng);
        }

        string metadataJson = JsonUtility.ToJson(result.metadata, true);
        File.WriteAllText(Path.Combine(capturePath, "metadata.json"), metadataJson);

        Debug.Log($"CaptureService: Saved capture {result.captureId} to {capturePath}");
    }
}
