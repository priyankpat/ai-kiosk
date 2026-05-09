using UnityEngine;

/// <summary>
/// Stub service for print preview and thermal printer integration.
/// Plans 4x6 photo layout; real printer integration TBD.
/// </summary>
public class PrintPreviewService : MonoBehaviour
{
    [SerializeField] private bool enablePrinting = false;
    [SerializeField] private float paperWidth = 4f;
    [SerializeField] private float paperHeight = 6f;

    public void PreviewPrint(CaptureResult capture)
    {
        if (capture == null)
            return;

        Debug.Log($"PrintPreviewService: Print preview for capture {capture.captureId}");
        Debug.Log($"Layout: {paperWidth}\" x {paperHeight}\" photo");

        if (enablePrinting)
        {
            Print(capture);
        }
    }

    public void Print(CaptureResult capture)
    {
        if (capture == null || !enablePrinting)
            return;

        Debug.Log($"PrintPreviewService: Printing capture {capture.captureId} to default printer");
    }

    public bool IsPrinterAvailable()
    {
        return enablePrinting;
    }
}
