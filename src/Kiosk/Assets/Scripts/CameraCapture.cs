using UnityEngine;

/// <summary>
/// Manages camera input and captures frames for processing.
/// Resizes camera frames to the inference engine's expected size.
/// </summary>
public class CameraCapture : MonoBehaviour
{
    private const int TARGET_WIDTH = 640;
    private const int TARGET_HEIGHT = 480;

    [SerializeField] private bool useFrontCamera = false;
    [SerializeField] private int targetFPS = 30;

    private WebCamTexture webCamTexture;
    private Texture2D processedFrame;
    private bool isCapturing = false;
    private float captureInterval = 0f;

    // Events
    public event System.Action<byte[]> OnFrameCaptured;

    private void Start()
    {
        InitializeCamera();
    }

    private void OnDestroy()
    {
        StopCapturing();
    }

    /// <summary>
    /// Initialize and start the camera.
    /// </summary>
    private void InitializeCamera()
    {
        // List available cameras
        WebCamDevice[] devices = WebCamTexture.devices;
        if (devices.Length == 0)
        {
            Debug.LogError("No cameras found!");
            return;
        }

        // Select camera (front or back)
        WebCamDevice device = devices[0];
        for (int i = 0; i < devices.Length; i++)
        {
            if (devices[i].isFrontFacing == useFrontCamera)
            {
                device = devices[i];
                break;
            }
        }

        Debug.Log($"Using camera: {device.name}");

        // Create and start WebCamTexture
        webCamTexture = new WebCamTexture(device.name);
        webCamTexture.Play();

        // Create texture for frame processing
        processedFrame = new Texture2D(TARGET_WIDTH, TARGET_HEIGHT, TextureFormat.RGB24, false);

        captureInterval = 1f / targetFPS;
        isCapturing = true;
    }

    private void Update()
    {
        if (!isCapturing || webCamTexture == null || !webCamTexture.isPlaying)
        {
            return;
        }

        captureInterval -= Time.deltaTime;
        if (captureInterval <= 0)
        {
            CaptureFrame();
            captureInterval = 1f / targetFPS;
        }
    }

    /// <summary>
    /// Capture and process a frame from the camera.
    /// </summary>
    private void CaptureFrame()
    {
        if (webCamTexture == null || webCamTexture.width == 0)
        {
            return;
        }

        // Resize camera frame to target size
        RenderTexture rt = RenderTexture.GetTemporary(
            TARGET_WIDTH, TARGET_HEIGHT, 0, RenderTextureFormat.Default
        );
        Graphics.Blit(webCamTexture, rt);

        // Read back to Texture2D
        RenderTexture.active = rt;
        processedFrame.ReadPixels(new Rect(0, 0, TARGET_WIDTH, TARGET_HEIGHT), 0, 0);
        processedFrame.Apply();
        RenderTexture.active = null;
        RenderTexture.ReleaseTemporary(rt);

        // Convert to byte array (RGB24)
        byte[] frameData = processedFrame.GetRawTextureData();
        OnFrameCaptured?.Invoke(frameData);
    }

    /// <summary>
    /// Stop camera capture.
    /// </summary>
    public void StopCapturing()
    {
        if (webCamTexture != null)
        {
            webCamTexture.Stop();
            Destroy(webCamTexture);
        }

        if (processedFrame != null)
        {
            Destroy(processedFrame);
        }

        isCapturing = false;
    }

    /// <summary>
    /// Check if camera is actively capturing.
    /// </summary>
    public bool IsCapturing => isCapturing && webCamTexture != null && webCamTexture.isPlaying;

    /// <summary>
    /// List all available cameras.
    /// </summary>
    public static string[] GetAvailableCameras()
    {
        WebCamDevice[] devices = WebCamTexture.devices;
        string[] names = new string[devices.Length];
        for (int i = 0; i < devices.Length; i++)
        {
            names[i] = devices[i].name;
        }
        return names;
    }
}
