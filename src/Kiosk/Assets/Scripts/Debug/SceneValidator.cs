using UnityEngine;

/// <summary>
/// Validates that all required scene components are properly wired.
/// Run via context menu: right-click → Validate Scene.
/// </summary>
public class SceneValidator : MonoBehaviour
{
    [ContextMenu("Validate Scene")]
    public void ValidateScene()
    {
        Debug.Log("=== Scene Validation ===");
        bool allChecks = true;

        // Check FrameRenderer
        FrameRenderer frameRenderer = FindObjectOfType<FrameRenderer>();
        if (frameRenderer == null)
        {
            Debug.LogError("FAIL: FrameRenderer not found in scene");
            allChecks = false;
        }
        else
        {
            Debug.Log("OK: FrameRenderer found");
        }

        // Check CameraCapture
        CameraCapture cameraCapture = FindObjectOfType<CameraCapture>();
        if (cameraCapture == null)
        {
            Debug.LogError("FAIL: CameraCapture not found in scene");
            allChecks = false;
        }
        else
        {
            Debug.Log("OK: CameraCapture found");
        }

        // Check KioskController
        KioskController kioskController = FindObjectOfType<KioskController>();
        if (kioskController == null)
        {
            Debug.LogError("FAIL: KioskController not found in scene");
            allChecks = false;
        }
        else
        {
            Debug.Log("OK: KioskController found");
        }

        // Check FilterManager
        FilterManager filterManager = FilterManager.Instance;
        if (filterManager == null)
        {
            Debug.LogError("FAIL: FilterManager.Instance is null");
            allChecks = false;
        }
        else
        {
            Debug.Log("OK: FilterManager.Instance found");
            Debug.Log($"   Available filters: {filterManager.GetAllFilters().Length}");
        }

        // Check ServiceLocator registration
        if (!ServiceLocator.IsRegistered<IInferenceService>())
        {
            Debug.LogError("FAIL: IInferenceService not registered in ServiceLocator");
            allChecks = false;
        }
        else
        {
            IInferenceService service = ServiceLocator.Get<IInferenceService>();
            Debug.Log($"OK: IInferenceService registered ({service.GetType().Name})");
        }

        if (!ServiceLocator.IsRegistered<ILandmarkService>())
        {
            Debug.LogError("FAIL: ILandmarkService not registered in ServiceLocator");
            allChecks = false;
        }
        else
        {
            ILandmarkService service = ServiceLocator.Get<ILandmarkService>();
            Debug.Log($"OK: ILandmarkService registered ({service.GetType().Name})");
        }

        // Summary
        if (allChecks)
        {
            Debug.Log("=== All checks PASSED ===");
        }
        else
        {
            Debug.LogError("=== Some checks FAILED ===");
        }
    }
}
