using System;
using System.Runtime.InteropServices;
using UnityEngine;

/// <summary>
/// Service for communicating with the InferenceEngine.dll C++ backend.
/// Wraps P/Invoke calls and manages the inference pipeline lifecycle.
/// </summary>
public class InferenceService : MonoBehaviour, IInferenceService
{
    // P/Invoke declarations for InferenceEngine.dll
    private const string DLL_NAME = "InferenceEngine";

    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    private static extern int InitPipeline(string configPath, int filterIndex);

    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    private static extern void ProcessFrame(IntPtr rawFrameBuffer, IntPtr outputFrameBuffer);

    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    private static extern void SetFilter(int filterIndex);

    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    private static extern int CaptureStill(string outputPath);

    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    private static extern void GetStatus(IntPtr statusBuffer, int bufferSize);

    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    private static extern void ShutdownPipeline();

    [DllImport(DLL_NAME, CallingConvention = CallingConvention.Cdecl)]
    private static extern IntPtr GetLastError();

    // Constants
    private const int RAW_FRAME_WIDTH = 640;
    private const int RAW_FRAME_HEIGHT = 480;
    private const int RAW_FRAME_CHANNELS = 3;
    private const int RAW_FRAME_SIZE = RAW_FRAME_WIDTH * RAW_FRAME_HEIGHT * RAW_FRAME_CHANNELS;

    private const int OUTPUT_FRAME_WIDTH = 512;
    private const int OUTPUT_FRAME_HEIGHT = 512;
    private const int OUTPUT_FRAME_CHANNELS = 3;
    private const int OUTPUT_FRAME_SIZE = OUTPUT_FRAME_WIDTH * OUTPUT_FRAME_HEIGHT * OUTPUT_FRAME_CHANNELS;

    // Instance
    public static InferenceService Instance { get; private set; }

    // State
    private bool isInitialized = false;
    private int currentFilterIndex = 0;

    // Buffers for frame data (pinned in memory for P/Invoke)
    private byte[] rawFrameBuffer;
    private byte[] outputFrameBuffer;
    private GCHandle rawFrameHandle;
    private GCHandle outputFrameHandle;

    // Events
    public event Action<byte[]> OnFrameProcessed;
    public event Action<string> OnError;

    private void Awake()
    {
        // Singleton pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Shutdown();
        }
    }

    /// <summary>
    /// Initialize the inference pipeline.
    /// </summary>
    public bool Initialize(string configPath, int filterIndex = 0)
    {
        try
        {
            // Allocate buffers
            rawFrameBuffer = new byte[RAW_FRAME_SIZE];
            outputFrameBuffer = new byte[OUTPUT_FRAME_SIZE];

            // Pin buffers to prevent GC from moving them
            rawFrameHandle = GCHandle.Alloc(rawFrameBuffer, GCHandleType.Pinned);
            outputFrameHandle = GCHandle.Alloc(outputFrameBuffer, GCHandleType.Pinned);

            // Call C++ initialization
            int result = InitPipeline(configPath, filterIndex);
            if (result != 0)
            {
                string error = GetErrorMessage();
                OnError?.Invoke($"Failed to initialize pipeline: {error}");
                return false;
            }

            currentFilterIndex = filterIndex;
            isInitialized = true;
            Debug.Log($"Inference pipeline initialized with filter {filterIndex}");
            return true;
        }
        catch (DllNotFoundException ex)
        {
            string error = $"InferenceEngine.dll not found: {ex.Message}";
            OnError?.Invoke(error);
            Debug.LogError(error);
            return false;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Exception during initialization: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }

    /// <summary>
    /// Process a single frame: raw camera frame -> stylized output.
    /// </summary>
    public bool ProcessFrame(byte[] rawFrame)
    {
        if (!isInitialized || rawFrame == null)
        {
            return false;
        }

        try
        {
            // Copy input frame to pinned buffer
            System.Buffer.BlockCopy(rawFrame, 0, rawFrameBuffer, 0, Mathf.Min(rawFrame.Length, RAW_FRAME_SIZE));

            // Call C++ inference
            IntPtr rawPtr = rawFrameHandle.AddrOfPinnedObject();
            IntPtr outputPtr = outputFrameHandle.AddrOfPinnedObject();
            ProcessFrame(rawPtr, outputPtr);

            // Notify listeners with output frame
            OnFrameProcessed?.Invoke(outputFrameBuffer);
            return true;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Exception during frame processing: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }

    /// <summary>
    /// Switch to a different filter.
    /// </summary>
    public bool SwitchFilter(int filterIndex)
    {
        if (!isInitialized)
        {
            return false;
        }

        try
        {
            SetFilter(filterIndex);
            currentFilterIndex = filterIndex;
            Debug.Log($"Switched to filter {filterIndex}");
            return true;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Exception during filter switch: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }

    /// <summary>
    /// Capture and process a high-quality still image.
    /// </summary>
    public bool CaptureStill(string outputPath)
    {
        if (!isInitialized)
        {
            return false;
        }

        try
        {
            int result = CaptureStill(outputPath);
            return result != 0;
        }
        catch (Exception ex)
        {
            OnError?.Invoke($"Exception during capture: {ex.Message}");
            Debug.LogError(ex);
            return false;
        }
    }

    /// <summary>
    /// Get current pipeline status (FPS, memory, etc).
    /// </summary>
    public string GetStatus()
    {
        if (!isInitialized)
        {
            return "{\"status\":\"not_initialized\"}";
        }

        try
        {
            const int STATUS_BUFFER_SIZE = 256;
            IntPtr statusBuffer = Marshal.AllocHGlobal(STATUS_BUFFER_SIZE);
            GetStatus(statusBuffer, STATUS_BUFFER_SIZE);
            string status = Marshal.PtrToStringAnsi(statusBuffer);
            Marshal.FreeHGlobal(statusBuffer);
            return status ?? "{\"status\":\"error\"}";
        }
        catch
        {
            return "{\"status\":\"error\"}";
        }
    }

    /// <summary>
    /// Shutdown the pipeline and release resources.
    /// </summary>
    public void Shutdown()
    {
        if (isInitialized)
        {
            try
            {
                ShutdownPipeline();
                isInitialized = false;
                Debug.Log("Inference pipeline shut down");
            }
            catch (Exception ex)
            {
                Debug.LogError($"Exception during shutdown: {ex.Message}");
            }
        }

        // Unpin and release buffers
        if (rawFrameHandle.IsAllocated)
        {
            rawFrameHandle.Free();
        }
        if (outputFrameHandle.IsAllocated)
        {
            outputFrameHandle.Free();
        }

        rawFrameBuffer = null;
        outputFrameBuffer = null;
    }

    /// <summary>
    /// Get the last error message from the C++ backend.
    /// </summary>
    private string GetErrorMessage()
    {
        try
        {
            IntPtr errorPtr = GetLastError();
            if (errorPtr != IntPtr.Zero)
            {
                return Marshal.PtrToStringAnsi(errorPtr);
            }
        }
        catch { }
        return "Unknown error";
    }

    /// <summary>
    /// Get output frame dimensions.
    /// </summary>
    public (int width, int height) GetOutputDimensions()
    {
        return (OUTPUT_FRAME_WIDTH, OUTPUT_FRAME_HEIGHT);
    }

    /// <summary>
    /// Get current filter index.
    /// </summary>
    public int GetCurrentFilterIndex()
    {
        return currentFilterIndex;
    }

    /// <summary>
    /// Check if pipeline is initialized and ready.
    /// </summary>
    public bool IsInitialized => isInitialized;
}
