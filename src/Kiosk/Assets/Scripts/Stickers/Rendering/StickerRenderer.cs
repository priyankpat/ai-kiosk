using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Renders StickerPlacement instances to canvas using Image components.
/// Transforms normalized coordinates to canvas-space and manages pooled Image lifecycle.
/// </summary>
public class StickerRenderer : MonoBehaviour
{
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private StickerImagePool imagePool;

    private Dictionary<string, Image> placementToImage = new Dictionary<string, Image>();
    private StickerManager stickerManager;

    private void OnEnable()
    {
        stickerManager = StickerManager.Instance;
        if (stickerManager != null)
        {
            stickerManager.OnStickerAdded += OnStickerAdded;
            stickerManager.OnStickerRemoved += OnStickerRemoved;
            stickerManager.OnStickerChanged += OnStickerChanged;
            stickerManager.OnSelectionChanged += OnSelectionChanged;
        }

        if (canvasRect == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                canvasRect = canvas.GetComponent<RectTransform>();
            }
        }

        if (imagePool == null)
        {
            imagePool = FindObjectOfType<StickerImagePool>();
        }
    }

    private void OnDisable()
    {
        if (stickerManager != null)
        {
            stickerManager.OnStickerAdded -= OnStickerAdded;
            stickerManager.OnStickerRemoved -= OnStickerRemoved;
            stickerManager.OnStickerChanged -= OnStickerChanged;
            stickerManager.OnSelectionChanged -= OnSelectionChanged;
        }

        ReturnAllImages();
    }

    private void OnStickerAdded(StickerPlacement placement)
    {
        if (placement == null || imagePool == null)
            return;

        Sticker sticker = StickerLibrary.Instance.GetStickerById(placement.stickerId);
        if (sticker == null)
            return;

        Image image = imagePool.GetImage();
        image.sprite = sticker.sprite;
        image.SetNativeSize();

        placementToImage[placement.id] = image;
        UpdateImageTransform(placement, image);
    }

    private void OnStickerRemoved(StickerPlacement placement)
    {
        if (placement == null)
            return;

        if (placementToImage.TryGetValue(placement.id, out Image image))
        {
            imagePool.ReturnImage(image);
            placementToImage.Remove(placement.id);
        }
    }

    private void OnStickerChanged(StickerPlacement placement)
    {
        if (placement == null)
            return;

        if (placementToImage.TryGetValue(placement.id, out Image image))
        {
            UpdateImageTransform(placement, image);
        }
    }

    private void OnSelectionChanged(StickerPlacement placement)
    {
        foreach (var kvp in placementToImage)
        {
            Image image = kvp.Value;
            if (image == null)
                continue;

            Outline outline = image.GetComponent<Outline>();
            if (outline == null && placement != null && kvp.Key == placement.id)
            {
                outline = image.gameObject.AddComponent<Outline>();
                outline.effectColor = new Color(1f, 0.84f, 0f, 1f);
                outline.effectDistance = new Vector2(3, 3);
            }
            else if (outline != null)
            {
                if (placement != null && kvp.Key == placement.id)
                {
                    outline.enabled = true;
                }
                else
                {
                    outline.enabled = false;
                }
            }
        }
    }

    private void UpdateImageTransform(StickerPlacement placement, Image image)
    {
        if (image == null || canvasRect == null)
            return;

        RectTransform imageRect = image.GetComponent<RectTransform>();
        if (imageRect == null)
            return;

        Vector2 canvasPos = NormalizedToCanvasSpace(placement.position);
        imageRect.anchoredPosition = canvasPos;

        imageRect.localScale = Vector3.one * placement.scale;
        imageRect.localRotation = Quaternion.Euler(0, 0, placement.rotation);

        image.color = new Color(1f, 1f, 1f, placement.alpha);

        Canvas.GetComponent<GraphicRaycaster>().GetComponent<Canvas>().sortingOrder = placement.sortingOrder;
        image.enabled = placement.isVisible;
    }

    private Vector2 NormalizedToCanvasSpace(Vector2 normalizedPos)
    {
        if (canvasRect == null)
            return Vector2.zero;

        return new Vector2(
            normalizedPos.x * canvasRect.rect.width,
            normalizedPos.y * canvasRect.rect.height
        ) - canvasRect.rect.size * 0.5f;
    }

    private void ReturnAllImages()
    {
        foreach (var image in placementToImage.Values)
        {
            if (image != null && imagePool != null)
            {
                imagePool.ReturnImage(image);
            }
        }
        placementToImage.Clear();
    }
}
