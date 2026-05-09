using UnityEngine;
using System.Collections.Generic;
using System.Linq;

/// <summary>
/// Central manager for all placed stickers.
/// Handles placement, removal, transformation, selection, undo/redo.
/// </summary>
public class StickerManager : MonoBehaviour
{
    private static StickerManager instance;

    [SerializeField] private int maxStickersPerCanvas = 8;
    [SerializeField] private RectTransform canvasRect;

    private List<StickerPlacement> placements = new List<StickerPlacement>();
    private StickerPlacement selectedPlacement;
    private List<StickerPlacement> undoStack = new List<StickerPlacement>();
    private List<StickerPlacement> redoStack = new List<StickerPlacement>();

    // Events
    public delegate void StickerEventHandler(StickerPlacement placement);
    public delegate void SelectionEventHandler(StickerPlacement placement);

    public event StickerEventHandler OnStickerAdded;
    public event StickerEventHandler OnStickerRemoved;
    public event StickerEventHandler OnStickerChanged;
    public event SelectionEventHandler OnSelectionChanged;

    public static StickerManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = FindObjectOfType<StickerManager>();
                if (instance == null)
                {
                    GameObject go = new GameObject("StickerManager");
                    instance = go.AddComponent<StickerManager>();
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

        if (canvasRect == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                canvasRect = canvas.GetComponent<RectTransform>();
            }
        }
    }

    public StickerPlacement AddSticker(string stickerId, Vector2 position, PlacementMode mode = PlacementMode.ScreenPosition)
    {
        if (placements.Count >= maxStickersPerCanvas)
        {
            Debug.LogWarning($"StickerManager: Max stickers ({maxStickersPerCanvas}) reached");
            return null;
        }

        Sticker sticker = StickerLibrary.Instance.GetStickerById(stickerId);
        if (sticker == null)
        {
            Debug.LogError($"StickerManager: Sticker '{stickerId}' not found");
            return null;
        }

        StickerPlacement placement = new StickerPlacement
        {
            id = System.Guid.NewGuid().ToString().Substring(0, 8),
            stickerId = stickerId,
            position = position,
            placementMode = mode,
            sortingOrder = placements.Count
        };

        placements.Add(placement);
        OnStickerAdded?.Invoke(placement);
        return placement;
    }

    public void RemoveSticker(string placementId)
    {
        StickerPlacement placement = GetPlacementById(placementId);
        if (placement == null)
            return;

        if (selectedPlacement == placement)
        {
            SelectSticker(null);
        }

        placements.Remove(placement);
        OnStickerRemoved?.Invoke(placement);
    }

    public void RemoveAll()
    {
        var temp = new List<StickerPlacement>(placements);
        foreach (var placement in temp)
        {
            RemoveSticker(placement.id);
        }
    }

    public void SelectSticker(string placementId)
    {
        StickerPlacement placement = placementId != null ? GetPlacementById(placementId) : null;
        SelectSticker(placement);
    }

    public void SelectSticker(StickerPlacement placement)
    {
        if (selectedPlacement != null)
        {
            selectedPlacement.isSelected = false;
        }

        selectedPlacement = placement;
        if (selectedPlacement != null)
        {
            selectedPlacement.isSelected = true;
        }

        OnSelectionChanged?.Invoke(selectedPlacement);
    }

    public void MoveSticker(string placementId, Vector2 newPosition)
    {
        StickerPlacement placement = GetPlacementById(placementId);
        if (placement == null)
            return;

        PushUndo(placement);
        placement.position = newPosition;
        OnStickerChanged?.Invoke(placement);
    }

    public void ScaleSticker(string placementId, float scale)
    {
        StickerPlacement placement = GetPlacementById(placementId);
        if (placement == null)
            return;

        PushUndo(placement);
        placement.scale = Mathf.Max(0.1f, scale);
        OnStickerChanged?.Invoke(placement);
    }

    public void RotateSticker(string placementId, float degrees)
    {
        StickerPlacement placement = GetPlacementById(placementId);
        if (placement == null)
            return;

        PushUndo(placement);
        placement.rotation = degrees % 360f;
        OnStickerChanged?.Invoke(placement);
    }

    public void ChangePlacementMode(string placementId, PlacementMode mode)
    {
        StickerPlacement placement = GetPlacementById(placementId);
        if (placement == null)
            return;

        PushUndo(placement);
        placement.placementMode = mode;
        OnStickerChanged?.Invoke(placement);
    }

    public StickerPlacement GetPlacementById(string id)
    {
        return placements.FirstOrDefault(p => p.id == id);
    }

    public StickerPlacement GetSelectedPlacement()
    {
        return selectedPlacement;
    }

    public List<StickerPlacement> GetAllPlacements()
    {
        return new List<StickerPlacement>(placements);
    }

    public int GetPlacementCount()
    {
        return placements.Count;
    }

    public void BringToFront(string placementId)
    {
        StickerPlacement placement = GetPlacementById(placementId);
        if (placement == null)
            return;

        placement.sortingOrder = placements.Count + 1;
        RearrangeSortingOrder();
    }

    public void SendToBack(string placementId)
    {
        StickerPlacement placement = GetPlacementById(placementId);
        if (placement == null)
            return;

        placement.sortingOrder = -1;
        RearrangeSortingOrder();
    }

    private void RearrangeSortingOrder()
    {
        var sorted = placements.OrderBy(p => p.sortingOrder).ToList();
        for (int i = 0; i < sorted.Count; i++)
        {
            sorted[i].sortingOrder = i;
        }
    }

    public void Undo()
    {
        if (undoStack.Count == 0)
            return;

        StickerPlacement prev = undoStack[undoStack.Count - 1];
        undoStack.RemoveAt(undoStack.Count - 1);

        StickerPlacement placement = GetPlacementById(prev.id);
        if (placement != null)
        {
            redoStack.Add(placement.Clone());
            // Copy state from prev
            placement.position = prev.position;
            placement.scale = prev.scale;
            placement.rotation = prev.rotation;
            placement.placementMode = prev.placementMode;
            OnStickerChanged?.Invoke(placement);
        }
    }

    public void Redo()
    {
        if (redoStack.Count == 0)
            return;

        StickerPlacement next = redoStack[redoStack.Count - 1];
        redoStack.RemoveAt(redoStack.Count - 1);

        StickerPlacement placement = GetPlacementById(next.id);
        if (placement != null)
        {
            undoStack.Add(placement.Clone());
            // Copy state from next
            placement.position = next.position;
            placement.scale = next.scale;
            placement.rotation = next.rotation;
            placement.placementMode = next.placementMode;
            OnStickerChanged?.Invoke(placement);
        }
    }

    private void PushUndo(StickerPlacement placement)
    {
        undoStack.Add(placement.Clone());
        redoStack.Clear();
    }

    private void Update()
    {
        // Update placements based on landmarks and physics
        foreach (var placement in placements)
        {
            if (!placement.isVisible)
                continue;

            switch (placement.placementMode)
            {
                case PlacementMode.FaceTracking:
                    UpdateFaceTracking(placement);
                    break;
                case PlacementMode.HandTracking:
                    UpdateHandTracking(placement);
                    break;
                case PlacementMode.Physics:
                    UpdatePhysics(placement);
                    break;
            }
        }
    }

    private void UpdateFaceTracking(StickerPlacement placement)
    {
        ILandmarkService landmarks = ServiceLocator.Get<ILandmarkService>();
        if (landmarks == null)
            return;

        // Get face landmarks and update position based on landmark
        // This will be fully implemented when ILandmarkService is integrated
    }

    private void UpdateHandTracking(StickerPlacement placement)
    {
        ILandmarkService landmarks = ServiceLocator.Get<ILandmarkService>();
        if (landmarks == null)
            return;

        // Get hand landmarks and update position based on hand location
    }

    private void UpdatePhysics(StickerPlacement placement)
    {
        if (placement.useGravity)
        {
            placement.velocity.y -= 0.98f * Time.deltaTime;
            placement.position += placement.velocity * Time.deltaTime;

            // Clamp to canvas
            if (placement.position.y < 0)
            {
                placement.position.y = 0;
                placement.velocity.y *= -0.8f; // Bounce
            }
        }
    }

    public void ClearUndoRedo()
    {
        undoStack.Clear();
        redoStack.Clear();
    }
}
