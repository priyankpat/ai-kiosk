using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Manages idle timeout and screensaver display.
/// Shows idle screen after configurable period of inactivity.
/// </summary>
public class IdleController : MonoBehaviour
{
    [SerializeField] private GameObject idleScreenPanel;
    [SerializeField] private float resetDelay = 0.5f;

    private float idleTimer;
    private float idleTimeout;
    private bool isIdleScreenActive;

    private void OnEnable()
    {
        idleTimeout = ConfigService.Instance.GetIdleTimeout();
        idleTimer = 0f;
        isIdleScreenActive = false;

        if (idleScreenPanel != null)
        {
            idleScreenPanel.SetActive(false);
        }
    }

    private void Update()
    {
        if (HasUserInput())
        {
            idleTimer = 0f;

            if (isIdleScreenActive && idleScreenPanel != null)
            {
                idleScreenPanel.SetActive(false);
                isIdleScreenActive = false;
                Debug.Log("IdleController: User activity detected, hiding idle screen");
            }
        }
        else
        {
            idleTimer += Time.deltaTime;

            if (idleTimer >= idleTimeout && !isIdleScreenActive)
            {
                ShowIdleScreen();
            }
        }
    }

    private bool HasUserInput()
    {
        return Input.GetMouseButtonDown(0) ||
               Input.GetMouseButtonDown(1) ||
               Input.GetKeyDown(KeyCode.Escape) ||
               Input.GetKeyDown(KeyCode.Return) ||
               Input.touchCount > 0;
    }

    private void ShowIdleScreen()
    {
        if (idleScreenPanel != null)
        {
            idleScreenPanel.SetActive(true);
            isIdleScreenActive = true;
            Debug.Log("IdleController: Showing idle screen after " + idleTimeout + " seconds");
        }
    }

    public void ResetIdleTimer()
    {
        idleTimer = 0f;
    }

    public bool IsIdle()
    {
        return isIdleScreenActive;
    }
}
