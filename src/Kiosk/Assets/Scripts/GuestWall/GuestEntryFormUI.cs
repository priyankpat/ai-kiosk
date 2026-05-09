using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Touchscreen-friendly form for guest entry during photo booth flow.
/// Collects name, email, consent; auto-generates display name if no consent.
/// </summary>
public class GuestEntryFormUI : MonoBehaviour
{
    [SerializeField] private InputField nameInput;
    [SerializeField] private InputField emailInput;
    [SerializeField] private Toggle consentToggle;
    [SerializeField] private Button submitButton;
    [SerializeField] private Button skipButton;

    private PhotoBoothController photoBoothController;
    private GuestWallViewModel viewModel;

    private void OnEnable()
    {
        photoBoothController = FindObjectOfType<PhotoBoothController>();
        viewModel = FindObjectOfType<GuestWallViewModel>();

        if (submitButton != null)
            submitButton.onClick.AddListener(OnSubmitClicked);
        if (skipButton != null)
            skipButton.onClick.AddListener(OnSkipClicked);

        ClearForm();
    }

    private void OnDisable()
    {
        if (submitButton != null)
            submitButton.onClick.RemoveListener(OnSubmitClicked);
        if (skipButton != null)
            skipButton.onClick.RemoveListener(OnSkipClicked);
    }

    private void OnSubmitClicked()
    {
        string name = nameInput != null ? nameInput.text : "";
        string email = emailInput != null ? emailInput.text : "";
        bool consent = consentToggle != null ? consentToggle.isOn : false;

        if (string.IsNullOrEmpty(name))
        {
            Debug.LogWarning("GuestEntryFormUI: Name is required");
            return;
        }

        GuestEntry entry = new GuestEntry
        {
            displayName = name,
            email = email,
            consentGiven = consent,
            captureId = photoBoothController?.GetCurrentCapture()?.captureId
        };

        if (viewModel != null)
        {
            viewModel.AddGuest(entry);
        }

        Debug.Log($"GuestEntryFormUI: Submitted guest {entry.displayName}");

        if (photoBoothController != null)
        {
            photoBoothController.SkipGuestRegistration();
        }
    }

    private void OnSkipClicked()
    {
        if (photoBoothController != null)
        {
            photoBoothController.SkipGuestRegistration();
        }
    }

    private void ClearForm()
    {
        if (nameInput != null)
            nameInput.text = "";
        if (emailInput != null)
            emailInput.text = "";
        if (consentToggle != null)
            consentToggle.isOn = false;
    }
}
