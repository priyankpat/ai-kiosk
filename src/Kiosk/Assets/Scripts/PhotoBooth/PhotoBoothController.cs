using UnityEngine;
using System;

/// <summary>
/// Photo booth state machine (8 states).
/// Manages capture flow: LivePreview → StickerSelection → CountdownCapture →
/// Processing → ComparisonView → SaveDecision → GuestWallRegistration → ThankYouScreen
/// </summary>
public class PhotoBoothController : MonoBehaviour
{
    public enum PhotoBoothState
    {
        LivePreview,
        StickerSelection,
        CountdownCapture,
        Processing,
        ComparisonView,
        SaveDecision,
        GuestWallRegistration,
        ThankYouScreen
    }

    [SerializeField] private CaptureService captureService;
    [SerializeField] private float countdownDuration = 3f;
    [SerializeField] private float thankYouDuration = 5f;

    private PhotoBoothState currentState;
    private CaptureResult currentCapture;
    private float stateTimer;

    public event Action<PhotoBoothState> OnStateChanged;

    private void OnEnable()
    {
        if (captureService == null)
        {
            captureService = FindObjectOfType<CaptureService>();
        }

        SetState(PhotoBoothState.LivePreview);
    }

    private void Update()
    {
        switch (currentState)
        {
            case PhotoBoothState.LivePreview:
                UpdateLivePreview();
                break;
            case PhotoBoothState.CountdownCapture:
                UpdateCountdown();
                break;
            case PhotoBoothState.Processing:
                UpdateProcessing();
                break;
            case PhotoBoothState.ThankYouScreen:
                UpdateThankYou();
                break;
        }
    }

    public void EnterPhotoBooth()
    {
        SetState(PhotoBoothState.LivePreview);
    }

    public void StartCapture()
    {
        SetState(PhotoBoothState.StickerSelection);
    }

    public void ConfirmStickers()
    {
        SetState(PhotoBoothState.CountdownCapture);
        stateTimer = countdownDuration;
    }

    public void ConfirmCapture(CaptureResult result)
    {
        currentCapture = result;
        SetState(PhotoBoothState.Processing);

        if (captureService != null && currentCapture.rawFrame != null)
        {
            captureService.CaptureAndProcess(currentCapture.rawFrame, currentCapture);
        }
    }

    public void AcceptCapture()
    {
        SetState(PhotoBoothState.SaveDecision);
    }

    public void RetryCapture()
    {
        SetState(PhotoBoothState.LivePreview);
    }

    public void SaveAndRegister()
    {
        SetState(PhotoBoothState.GuestWallRegistration);
    }

    public void SkipGuestRegistration()
    {
        SetState(PhotoBoothState.ThankYouScreen);
        stateTimer = thankYouDuration;
    }

    public void CompleteSession()
    {
        SetState(PhotoBoothState.LivePreview);
    }

    private void UpdateLivePreview()
    {
        if (Input.GetKeyDown(KeyCode.Space))
        {
            StartCapture();
        }
    }

    private void UpdateCountdown()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0)
        {
            PerformCapture();
        }
    }

    private void UpdateProcessing()
    {
        if (currentCapture != null && currentCapture.portraitFrame != null)
        {
            SetState(PhotoBoothState.ComparisonView);
        }
    }

    private void UpdateThankYou()
    {
        stateTimer -= Time.deltaTime;

        if (stateTimer <= 0)
        {
            CompleteSession();
        }
    }

    private void PerformCapture()
    {
        Texture2D frame = CaptureCurrentFrame();
        CaptureResult result = new CaptureResult();
        result.rawFrame = frame;

        ConfirmCapture(result);
    }

    private Texture2D CaptureCurrentFrame()
    {
        Texture2D screenshot = ScreenCapture.CaptureScreenshot("temp.png", 1);
        return screenshot;
    }

    private void SetState(PhotoBoothState newState)
    {
        if (currentState == newState)
            return;

        currentState = newState;
        stateTimer = 0f;

        Debug.Log($"PhotoBoothController: State → {currentState}");
        OnStateChanged?.Invoke(currentState);
    }

    public PhotoBoothState GetCurrentState()
    {
        return currentState;
    }

    public CaptureResult GetCurrentCapture()
    {
        return currentCapture;
    }

    public float GetCountdownProgress()
    {
        return Mathf.Clamp01(1f - (stateTimer / countdownDuration));
    }
}
