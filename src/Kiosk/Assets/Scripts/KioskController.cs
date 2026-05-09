using UnityEngine;
using UnityEngine.UI;
using System.IO;

/// <summary>
/// Main controller for the kiosk application.
/// Orchestrates camera, inference, filtering, and UI.
/// </summary>
public class KioskController : MonoBehaviour
{
    [SerializeField] private string configPath = "config/filters.json";
    [SerializeField] private int initialFilterId = 0;
    [SerializeField] private CameraCapture cameraCapture;
    [SerializeField] private FrameRenderer frameRenderer;
    [SerializeField] private Text statusText;
    [SerializeField] private Button nextFilterButton;
    [SerializeField] private Button prevFilterButton;
    [SerializeField] private Button captureButton;

    private enum AppMode
    {
        LiveFilter,
        PhotoBooth,
        GuestWall
    }

    private AppMode currentMode = AppMode.LiveFilter;
    private bool isProcessing = false;

    private void Awake()
    {
        // Create config path if it doesn't exist (use default path for now)
        if (!File.Exists(configPath))
        {
            configPath = Path.Combine(Application.streamingAssetsPath, "config", "filters.json");
        }
    }

    private void Start()
    {
        // Initialize inference service
        if (!InitializeInference())
        {
            DisplayError("Failed to initialize inference engine");
            return;
        }

        // Set up event handlers
        if (cameraCapture != null)
        {
            cameraCapture.OnFrameCaptured += OnFrameCaptured;
        }

        if (InferenceService.Instance != null)
        {
            InferenceService.Instance.OnError += DisplayError;
        }

        if (FilterManager.Instance != null)
        {
            FilterManager.Instance.OnFilterChanged += OnFilterChanged;
        }

        // Wire up UI buttons
        if (nextFilterButton != null)
        {
            nextFilterButton.onClick.AddListener(() => FilterManager.Instance?.NextFilter());
        }

        if (prevFilterButton != null)
        {
            prevFilterButton.onClick.AddListener(() => FilterManager.Instance?.PreviousFilter());
        }

        if (captureButton != null)
        {
            captureButton.onClick.AddListener(OnCaptureButtonClicked);
        }

        // Start in live filter mode
        EnterLiveFilterMode();
    }

    private void OnDestroy()
    {
        // Clean up
        if (cameraCapture != null)
        {
            cameraCapture.OnFrameCaptured -= OnFrameCaptured;
        }

        if (InferenceService.Instance != null)
        {
            InferenceService.Instance.OnError -= DisplayError;
            InferenceService.Instance.Shutdown();
        }

        if (FilterManager.Instance != null)
        {
            FilterManager.Instance.OnFilterChanged -= OnFilterChanged;
        }
    }

    /// <summary>
    /// Initialize the inference service.
    /// </summary>
    private bool InitializeInference()
    {
        if (InferenceService.Instance == null)
        {
            Debug.LogError("InferenceService not found in scene!");
            return false;
        }

        if (!InferenceService.Instance.Initialize(configPath, initialFilterId))
        {
            return false;
        }

        // Set initial filter
        if (FilterManager.Instance != null)
        {
            FilterManager.Instance.SwitchFilter(initialFilterId);
        }

        Debug.Log("Inference service initialized successfully");
        return true;
    }

    /// <summary>
    /// Called when camera provides a new frame.
    /// </summary>
    private void OnFrameCaptured(byte[] frameData)
    {
        if (currentMode != AppMode.LiveFilter || isProcessing)
        {
            return;
        }

        isProcessing = true;

        // Process frame through inference engine
        if (InferenceService.Instance != null)
        {
            InferenceService.Instance.ProcessFrame(frameData);
        }

        isProcessing = false;
    }

    /// <summary>
    /// Called when filter is changed.
    /// </summary>
    private void OnFilterChanged(int filterId)
    {
        FilterManager.FilterInfo info = FilterManager.Instance.GetFilterInfo(filterId);
        if (info != null)
        {
            Debug.Log($"Filter changed to: {info.name}");
        }
    }

    /// <summary>
    /// Handle capture button click.
    /// </summary>
    private void OnCaptureButtonClicked()
    {
        if (currentMode == AppMode.LiveFilter)
        {
            EnterPhotoBoothMode();
        }
    }

    /// <summary>
    /// Enter live filter mode.
    /// </summary>
    private void EnterLiveFilterMode()
    {
        currentMode = AppMode.LiveFilter;
        Debug.Log("Entered LiveFilter mode");

        if (cameraCapture != null && !cameraCapture.IsCapturing)
        {
            // Camera will start automatically
        }

        UpdateUI();
    }

    /// <summary>
    /// Enter photo booth mode.
    /// </summary>
    private void EnterPhotoBoothMode()
    {
        currentMode = AppMode.PhotoBooth;
        Debug.Log("Entered PhotoBooth mode");

        // TODO: Transition to PhotoBooth scene or UI
        // For now, just log
    }

    /// <summary>
    /// Enter guest wall mode.
    /// </summary>
    private void EnterGuestWallMode()
    {
        currentMode = AppMode.GuestWall;
        Debug.Log("Entered GuestWall mode");

        // TODO: Transition to GuestWall scene or UI
    }

    /// <summary>
    /// Display error message on screen.
    /// </summary>
    private void DisplayError(string message)
    {
        Debug.LogError(message);
        if (statusText != null)
        {
            statusText.text = $"<color=red>Error: {message}</color>";
        }
    }

    /// <summary>
    /// Update UI elements.
    /// </summary>
    private void Update()
    {
        // Update status text
        if (statusText != null && InferenceService.Instance != null)
        {
            string status = InferenceService.Instance.GetStatus();
            statusText.text = $"Mode: {currentMode} | {status}";
        }

        // Keyboard shortcuts
        if (Input.GetKeyDown(KeyCode.Space))
        {
            OnCaptureButtonClicked();
        }

        if (Input.GetKeyDown(KeyCode.RightArrow) || Input.GetKeyDown(KeyCode.E))
        {
            FilterManager.Instance?.NextFilter();
        }

        if (Input.GetKeyDown(KeyCode.LeftArrow) || Input.GetKeyDown(KeyCode.Q))
        {
            FilterManager.Instance?.PreviousFilter();
        }

        if (Input.GetKeyDown(KeyCode.Escape))
        {
            Application.Quit();
        }
    }

    private void UpdateUI()
    {
        // TODO: Update UI visibility based on mode
    }
}
