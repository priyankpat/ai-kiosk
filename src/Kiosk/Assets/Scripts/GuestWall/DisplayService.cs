using UnityEngine;

/// <summary>
/// Stub service for multi-monitor display management.
/// Detects secondary display and manages guest wall window placement.
/// </summary>
public class DisplayService : MonoBehaviour
{
    private static DisplayService instance;

    public static DisplayService Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<DisplayService>();
                if (instance == null)
                {
                    GameObject go = new GameObject("DisplayService");
                    instance = go.AddComponent<DisplayService>();
                }
            }
            return instance;
        }
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;
    }

    public int GetDisplayCount()
    {
        return Display.displays.Length;
    }

    public Display GetSecondaryDisplay()
    {
        if (Display.displays.Length > 1)
        {
            return Display.displays[1];
        }
        return null;
    }

    public bool HasSecondaryDisplay()
    {
        return Display.displays.Length > 1;
    }

    public void EnableSecondaryDisplay()
    {
        if (Display.displays.Length > 1 && !Display.displays[1].active)
        {
            Display.displays[1].Activate();
            Debug.Log("DisplayService: Secondary display activated");
        }
    }

    public void DisableSecondaryDisplay()
    {
        if (Display.displays.Length > 1 && Display.displays[1].active)
        {
            Display.displays[1].Deactivate();
            Debug.Log("DisplayService: Secondary display deactivated");
        }
    }
}
