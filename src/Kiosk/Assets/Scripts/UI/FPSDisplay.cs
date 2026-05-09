using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays real-time FPS counter in a Text UI element.
/// Updates every second with current frame rate.
/// </summary>
public class FPSDisplay : MonoBehaviour
{
    private Text fpsText;
    private float updateInterval = 0.5f;
    private float accum = 0f;
    private int frames = 0;
    private float timeleft;

    private void Start()
    {
        fpsText = GetComponent<Text>();
        if (fpsText == null)
        {
            Debug.LogError("FPSDisplay must be on a GameObject with a Text component!");
        }
        timeleft = updateInterval;
    }

    private void Update()
    {
        timeleft -= Time.unscaledDeltaTime;
        accum += Time.unscaledDeltaTime;
        frames++;

        if (timeleft <= 0.0f)
        {
            float fps = frames / accum;
            if (fpsText != null)
            {
                fpsText.text = $"FPS: {fps:F1}";
            }
            timeleft = updateInterval;
            accum = 0f;
            frames = 0;
        }
    }
}
