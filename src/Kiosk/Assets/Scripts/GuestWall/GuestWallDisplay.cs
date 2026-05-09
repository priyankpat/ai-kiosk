using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Displays guest wall as a mosaic of photo cards.
/// Updates dynamically as new entries arrive from the database.
/// </summary>
public class GuestWallDisplay : MonoBehaviour
{
    [SerializeField] private Transform photoCardParent;
    [SerializeField] private GameObject photoCardPrefab;
    [SerializeField] private int cardsPerPage = 12;
    [SerializeField] private float refreshInterval = 3f;

    private GuestWallViewModel viewModel;
    private List<GameObject> displayedCards = new List<GameObject>();
    private float refreshTimer;

    private void OnEnable()
    {
        viewModel = FindObjectOfType<GuestWallViewModel>();

        if (viewModel != null)
        {
            viewModel.OnGuestAdded += OnGuestAdded;
            viewModel.OnGuestsUpdated += RefreshDisplay;
        }

        refreshTimer = 0f;
        RefreshDisplay();
    }

    private void OnDisable()
    {
        if (viewModel != null)
        {
            viewModel.OnGuestAdded -= OnGuestAdded;
            viewModel.OnGuestsUpdated -= RefreshDisplay;
        }
    }

    private void Update()
    {
        refreshTimer += Time.deltaTime;

        if (refreshTimer >= refreshInterval)
        {
            refreshTimer = 0f;
            RefreshDisplay();
        }
    }

    private void OnGuestAdded(GuestEntry entry)
    {
        Debug.Log($"GuestWallDisplay: Guest {entry.displayName} added to wall");
    }

    private void RefreshDisplay()
    {
        if (viewModel == null)
            return;

        var guests = viewModel.GetDisplayedGuests();
        int targetCardCount = Mathf.Min(guests.Count, cardsPerPage);

        while (displayedCards.Count > targetCardCount)
        {
            GameObject card = displayedCards[displayedCards.Count - 1];
            displayedCards.RemoveAt(displayedCards.Count - 1);
            Destroy(card);
        }

        for (int i = 0; i < targetCardCount; i++)
        {
            GuestEntry guest = guests[i];

            if (i >= displayedCards.Count)
            {
                GameObject card = Instantiate(photoCardPrefab, photoCardParent);
                displayedCards.Add(card);
            }

            UpdatePhotoCard(displayedCards[i], guest);
        }
    }

    private void UpdatePhotoCard(GameObject card, GuestEntry guest)
    {
        if (card == null)
            return;

        Text nameText = card.GetComponentInChildren<Text>();
        if (nameText != null)
        {
            nameText.text = guest.GetDisplayName();
        }

        Image photoImage = card.GetComponent<Image>();
        if (photoImage != null)
        {
            string photoPath = System.IO.Path.Combine(
                Application.persistentDataPath,
                "captures",
                guest.captureId,
                "portrait.png"
            );

            if (System.IO.File.Exists(photoPath))
            {
                byte[] imageData = System.IO.File.ReadAllBytes(photoPath);
                Texture2D texture = new Texture2D(1, 1, TextureFormat.RGB24, false);
                texture.LoadImage(imageData);

                photoImage.sprite = Sprite.Create(
                    texture,
                    new Rect(0, 0, texture.width, texture.height),
                    Vector2.one * 0.5f
                );
            }
        }
    }
}
