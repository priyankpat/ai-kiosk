using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// UI for comparing raw capture with AI-processed portrait.
/// Shows side-by-side with accept/retry/print buttons.
/// </summary>
public class ComparisonViewUI : MonoBehaviour
{
    [SerializeField] private Image rawImage;
    [SerializeField] private Image portraitImage;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button retryButton;
    [SerializeField] private Button printButton;

    private PhotoBoothController photoBoothController;

    private void OnEnable()
    {
        photoBoothController = FindObjectOfType<PhotoBoothController>();

        if (acceptButton != null)
            acceptButton.onClick.AddListener(OnAcceptClicked);
        if (retryButton != null)
            retryButton.onClick.AddListener(OnRetryClicked);
        if (printButton != null)
            printButton.onClick.AddListener(OnPrintClicked);
    }

    private void OnDisable()
    {
        if (acceptButton != null)
            acceptButton.onClick.RemoveListener(OnAcceptClicked);
        if (retryButton != null)
            retryButton.onClick.RemoveListener(OnRetryClicked);
        if (printButton != null)
            printButton.onClick.RemoveListener(OnPrintClicked);
    }

    public void DisplayCapture(CaptureResult result)
    {
        if (result == null)
            return;

        if (rawImage != null && result.rawFrame != null)
        {
            rawImage.sprite = Sprite.Create(
                result.rawFrame,
                new Rect(0, 0, result.rawFrame.width, result.rawFrame.height),
                Vector2.one * 0.5f
            );
        }

        if (portraitImage != null && result.portraitFrame != null)
        {
            portraitImage.sprite = Sprite.Create(
                result.portraitFrame,
                new Rect(0, 0, result.portraitFrame.width, result.portraitFrame.height),
                Vector2.one * 0.5f
            );
        }
    }

    private void OnAcceptClicked()
    {
        if (photoBoothController != null)
        {
            photoBoothController.AcceptCapture();
        }
    }

    private void OnRetryClicked()
    {
        if (photoBoothController != null)
        {
            photoBoothController.RetryCapture();
        }
    }

    private void OnPrintClicked()
    {
        CaptureResult result = photoBoothController?.GetCurrentCapture();
        if (result != null)
        {
            Debug.Log($"ComparisonViewUI: Print requested for capture {result.captureId}");
        }
    }
}
