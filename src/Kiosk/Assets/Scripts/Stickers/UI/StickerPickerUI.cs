using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// UI for selecting and placing stickers.
/// Displays category tabs and grid of stickers with multi-select and confirm dialog.
/// </summary>
public class StickerPickerUI : MonoBehaviour
{
    [SerializeField] private Transform categoryButtonParent;
    [SerializeField] private Transform stickerGridParent;
    [SerializeField] private GameObject categoryButtonPrefab;
    [SerializeField] private GameObject stickerButtonPrefab;
    [SerializeField] private Button confirmButton;
    [SerializeField] private Button cancelButton;

    private StickerLibrary stickerLibrary;
    private string currentCategory;
    private List<string> selectedStickerIds = new List<string>();
    private List<GameObject> categoryButtons = new List<GameObject>();
    private List<GameObject> stickerButtons = new List<GameObject>();

    private void OnEnable()
    {
        stickerLibrary = StickerLibrary.Instance;
        if (stickerLibrary != null)
        {
            PopulateCategoryTabs();
            SelectCategory(stickerLibrary.GetAllCategories()[0]);
        }

        if (confirmButton != null)
            confirmButton.onClick.AddListener(OnConfirmClicked);
        if (cancelButton != null)
            cancelButton.onClick.AddListener(OnCancelClicked);
    }

    private void OnDisable()
    {
        if (confirmButton != null)
            confirmButton.onClick.RemoveListener(OnConfirmClicked);
        if (cancelButton != null)
            cancelButton.onClick.RemoveListener(OnCancelClicked);
    }

    private void PopulateCategoryTabs()
    {
        var categories = stickerLibrary.GetAllCategories();
        foreach (var category in categories)
        {
            GameObject buttonGo = Instantiate(categoryButtonPrefab, categoryButtonParent);
            Button button = buttonGo.GetComponent<Button>();
            Text text = buttonGo.GetComponentInChildren<Text>();

            if (text != null)
                text.text = category;

            string cat = category;
            button.onClick.AddListener(() => SelectCategory(cat));
            categoryButtons.Add(buttonGo);
        }
    }

    private void SelectCategory(string category)
    {
        currentCategory = category;
        RefreshStickerGrid();

        for (int i = 0; i < categoryButtons.Count; i++)
        {
            var btn = categoryButtons[i].GetComponent<Button>();
            var text = categoryButtons[i].GetComponentInChildren<Text>();
            if (text != null && text.text == category)
            {
                btn.GetComponent<Image>().color = new Color(0.2f, 0.8f, 1f, 1f);
            }
            else
            {
                btn.GetComponent<Image>().color = new Color(1f, 1f, 1f, 1f);
            }
        }
    }

    private void RefreshStickerGrid()
    {
        foreach (var buttonGo in stickerButtons)
        {
            Destroy(buttonGo);
        }
        stickerButtons.Clear();

        var stickers = stickerLibrary.GetStickersByCategory(currentCategory);
        foreach (var sticker in stickers)
        {
            GameObject buttonGo = Instantiate(stickerButtonPrefab, stickerGridParent);
            Button button = buttonGo.GetComponent<Button>();
            Image image = buttonGo.GetComponent<Image>();

            image.sprite = sticker.sprite;

            string stickerId = sticker.id;
            button.onClick.AddListener(() => ToggleStickerSelection(stickerId));
            stickerButtons.Add(buttonGo);
        }
    }

    private void ToggleStickerSelection(string stickerId)
    {
        if (selectedStickerIds.Contains(stickerId))
        {
            selectedStickerIds.Remove(stickerId);
        }
        else
        {
            selectedStickerIds.Add(stickerId);
        }
    }

    private void OnConfirmClicked()
    {
        StickerManager manager = StickerManager.Instance;
        if (manager == null)
            return;

        foreach (var stickerId in selectedStickerIds)
        {
            Vector2 randomPos = new Vector2(
                Random.Range(0.2f, 0.8f),
                Random.Range(0.2f, 0.8f)
            );
            manager.AddSticker(stickerId, randomPos, PlacementMode.ScreenPosition);
        }

        selectedStickerIds.Clear();
        gameObject.SetActive(false);
    }

    private void OnCancelClicked()
    {
        selectedStickerIds.Clear();
        gameObject.SetActive(false);
    }

    public void Show()
    {
        gameObject.SetActive(true);
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
