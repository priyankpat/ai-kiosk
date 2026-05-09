using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;

/// <summary>
/// Object pool for UI Image components displaying stickers.
/// Reuses Image components to reduce instantiation overhead.
/// </summary>
public class StickerImagePool : MonoBehaviour
{
    [SerializeField] private int initialPoolSize = 16;
    [SerializeField] private Image imagePrefab;

    private Queue<Image> availableImages = new Queue<Image>();
    private HashSet<Image> activeImages = new HashSet<Image>();
    private Transform poolParent;

    private void OnEnable()
    {
        if (poolParent == null)
        {
            GameObject parentGo = new GameObject("StickerImagePool");
            parentGo.transform.SetParent(transform);
            poolParent = parentGo.transform;
            poolParent.gameObject.SetActive(false);
        }

        // Pre-create pool
        for (int i = 0; i < initialPoolSize; i++)
        {
            CreateImageInstance();
        }
    }

    private void CreateImageInstance()
    {
        Image image;
        if (imagePrefab != null)
        {
            image = Instantiate(imagePrefab, poolParent);
        }
        else
        {
            GameObject go = new GameObject("StickerImage");
            go.transform.SetParent(poolParent);
            image = go.AddComponent<Image>();
        }
        image.gameObject.SetActive(false);
        availableImages.Enqueue(image);
    }

    public Image GetImage()
    {
        Image image;
        if (availableImages.Count == 0)
        {
            CreateImageInstance();
        }

        image = availableImages.Dequeue();
        image.gameObject.SetActive(true);
        activeImages.Add(image);
        return image;
    }

    public void ReturnImage(Image image)
    {
        if (image == null)
            return;

        activeImages.Remove(image);
        image.sprite = null;
        image.gameObject.SetActive(false);
        availableImages.Enqueue(image);
    }

    public void ReturnAllImages()
    {
        var images = new List<Image>(activeImages);
        foreach (var image in images)
        {
            ReturnImage(image);
        }
    }

    public int GetActiveCount()
    {
        return activeImages.Count;
    }

    public int GetAvailableCount()
    {
        return availableImages.Count;
    }

    public int GetTotalCount()
    {
        return activeImages.Count + availableImages.Count;
    }
}
