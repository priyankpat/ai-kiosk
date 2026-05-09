using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Displays keyboard shortcut help overlay (toggled with ?).
/// Shows available commands for the current mode.
/// </summary>
public class KeyboardShortcutOverlay : MonoBehaviour
{
    [SerializeField] private GameObject overlayPanel;
    [SerializeField] private Text shortcutText;

    private bool isVisible;

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Slash) || Input.GetKeyDown(KeyCode.Question))
        {
            ToggleOverlay();
        }
    }

    private void ToggleOverlay()
    {
        isVisible = !isVisible;
        if (overlayPanel != null)
        {
            overlayPanel.SetActive(isVisible);
        }
    }

    private void OnEnable()
    {
        UpdateShortcutText();
    }

    private void UpdateShortcutText()
    {
        if (shortcutText == null)
            return;

        string shortcuts = @"
<b>Photo Booth</b>
Space        Capture photo
E            Rotate sticker +
Q            Rotate sticker -
Scroll       Scale sticker
Delete       Remove selected sticker
Ctrl+Z       Undo
Ctrl+Y       Redo
B            Bring to front
S            Send to back

<b>General</b>
Ctrl+G       Toggle guest wall display
?            Toggle this help
";

        shortcutText.text = shortcuts;
    }

    public void Show()
    {
        isVisible = true;
        if (overlayPanel != null)
        {
            overlayPanel.SetActive(true);
        }
    }

    public void Hide()
    {
        isVisible = false;
        if (overlayPanel != null)
        {
            overlayPanel.SetActive(false);
        }
    }
}
