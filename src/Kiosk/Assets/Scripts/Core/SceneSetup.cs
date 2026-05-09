using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Auto-creates the LiveFilter scene hierarchy if it doesn't exist.
/// Used for rapid testing without manual Editor scene setup.
/// </summary>
public class SceneSetup : MonoBehaviour
{
    [MenuItem("Tools/Setup Scene/Create LiveFilter Scene")]
    public static void CreateLiveFilterScene()
    {
        Debug.Log("SceneSetup: Creating LiveFilter scene hierarchy...");

        // Find or create Canvas
        Canvas canvas = FindObjectOfType<Canvas>();
        if (canvas == null)
        {
            GameObject canvasObj = new GameObject("Canvas");
            canvas = canvasObj.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObj.AddComponent<GraphicRaycaster>();
            Debug.Log("Created Canvas");
        }

        // Find or create Managers
        Transform managersTransform = canvas.transform.Find("Managers");
        if (managersTransform == null)
        {
            GameObject managers = new GameObject("Managers");
            managers.transform.SetParent(canvas.transform, false);
            managersTransform = managers.transform;

            // Add KioskBootstrap
            KioskBootstrap bootstrap = managers.AddComponent<KioskBootstrap>();
            bootstrap.useMocks = true;

            // Add MockInferenceService (will be instantiated by KioskBootstrap)
            managers.AddComponent<MockInferenceService>();

            // Add CameraCapture
            managers.AddComponent<CameraCapture>();

            // Add FilterManager
            managers.AddComponent<FilterManager>();

            // Add FrameRenderer
            managers.AddComponent<FrameRenderer>();

            // Add KioskController
            KioskController kioskController = managers.AddComponent<KioskController>();

            Debug.Log("Created Managers with components");
        }

        // Find or create FrameDisplay (RawImage)
        Transform frameDisplayTransform = canvas.transform.Find("FrameDisplay");
        if (frameDisplayTransform == null)
        {
            GameObject frameDisplay = new GameObject("FrameDisplay");
            frameDisplay.transform.SetParent(canvas.transform, false);
            RectTransform rectTransform = frameDisplay.AddComponent<RectTransform>();
            rectTransform.anchorMin = Vector2.zero;
            rectTransform.anchorMax = Vector2.one;
            rectTransform.offsetMin = Vector2.zero;
            rectTransform.offsetMax = Vector2.zero;
            frameDisplay.AddComponent<RawImage>();
            frameDisplay.AddComponent<CanvasGroup>();
            Debug.Log("Created FrameDisplay RawImage");
        }

        // Find or create StatusText
        Transform statusTransform = canvas.transform.Find("StatusText");
        if (statusTransform == null)
        {
            GameObject statusText = new GameObject("StatusText");
            statusText.transform.SetParent(canvas.transform, false);
            RectTransform statusRect = statusText.AddComponent<RectTransform>();
            statusRect.anchorMin = new Vector2(0, 1);
            statusRect.anchorMax = new Vector2(0, 1);
            statusRect.pivot = new Vector2(0, 1);
            statusRect.anchoredPosition = new Vector2(10, -10);
            statusRect.sizeDelta = new Vector2(400, 100);
            Text statusTextComponent = statusText.AddComponent<Text>();
            statusTextComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            statusTextComponent.text = "Status: Initializing...";
            statusTextComponent.fontSize = 16;
            statusTextComponent.fontStyle = FontStyle.Bold;
            Debug.Log("Created StatusText");
        }

        // Find or create FPSCounter
        Transform fpsTransform = canvas.transform.Find("FPSCounter");
        if (fpsTransform == null)
        {
            GameObject fpsCounter = new GameObject("FPSCounter");
            fpsCounter.transform.SetParent(canvas.transform, false);
            RectTransform fpsRect = fpsCounter.AddComponent<RectTransform>();
            fpsRect.anchorMin = new Vector2(1, 1);
            fpsRect.anchorMax = new Vector2(1, 1);
            fpsRect.pivot = new Vector2(1, 1);
            fpsRect.anchoredPosition = new Vector2(-10, -10);
            fpsRect.sizeDelta = new Vector2(200, 50);
            Text fpsTextComponent = fpsCounter.AddComponent<Text>();
            fpsTextComponent.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            fpsTextComponent.text = "FPS: 0";
            fpsTextComponent.fontSize = 14;
            fpsTextComponent.alignment = TextAnchor.UpperRight;
            fpsCounter.AddComponent<FPSDisplay>();
            Debug.Log("Created FPSCounter");
        }

        // Find or create FilterButtonPanel
        Transform buttonPanelTransform = canvas.transform.Find("FilterButtonPanel");
        if (buttonPanelTransform == null)
        {
            GameObject buttonPanel = new GameObject("FilterButtonPanel");
            buttonPanel.transform.SetParent(canvas.transform, false);
            RectTransform buttonRect = buttonPanel.AddComponent<RectTransform>();
            buttonRect.anchorMin = new Vector2(0.5f, 0);
            buttonRect.anchorMax = new Vector2(0.5f, 0);
            buttonRect.pivot = new Vector2(0.5f, 0);
            buttonRect.anchoredPosition = new Vector2(0, 10);
            buttonRect.sizeDelta = new Vector2(800, 60);
            buttonPanel.AddComponent<HorizontalLayoutGroup>();
            Image panelImage = buttonPanel.AddComponent<Image>();
            panelImage.color = new Color(0, 0, 0, 0.5f);
            Debug.Log("Created FilterButtonPanel");

            // Add filter buttons
            for (int i = 0; i < 4; i++)
            {
                GameObject btnObj = new GameObject($"FilterButton_{i}");
                btnObj.transform.SetParent(buttonPanel.transform, false);
                Button btn = btnObj.AddComponent<Button>();
                Image btnImage = btnObj.AddComponent<Image>();
                btnImage.color = Color.gray;
                RectTransform btnRect = btnObj.GetComponent<RectTransform>();
                btnRect.sizeDelta = new Vector2(150, 50);
                Text btnText = btnObj.AddComponent<Text>();
                btnText.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
                btnText.text = $"Filter {i}";
                btnText.fontSize = 12;
                btnText.alignment = TextAnchor.MiddleCenter;
                Debug.Log($"Created FilterButton_{i}");
            }
        }

        Debug.Log("SceneSetup: Scene hierarchy created successfully!");
    }
}
