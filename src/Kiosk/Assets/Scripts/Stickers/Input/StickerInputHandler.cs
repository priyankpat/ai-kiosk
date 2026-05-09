using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Input handling for sticker manipulation.
/// Supports drag/drop, pinch-zoom, rotation, keyboard shortcuts, and delete.
/// </summary>
public class StickerInputHandler : MonoBehaviour
{
    [SerializeField] private RectTransform canvasRect;
    [SerializeField] private float zoomSensitivity = 0.1f;
    [SerializeField] private float rotationSensitivity = 1f;

    private StickerManager stickerManager;
    private string draggingPlacementId;
    private Vector2 dragStartPos;
    private float pinchStartDistance;

    private void OnEnable()
    {
        stickerManager = StickerManager.Instance;
        if (canvasRect == null)
        {
            Canvas canvas = FindObjectOfType<Canvas>();
            if (canvas != null)
            {
                canvasRect = canvas.GetComponent<RectTransform>();
            }
        }
    }

    private void Update()
    {
        HandleKeyboardInput();
        HandleMouseInput();
        HandleTouchInput();
    }

    private void HandleKeyboardInput()
    {
        if (stickerManager == null)
            return;

        StickerPlacement selected = stickerManager.GetSelectedPlacement();

        if (Input.GetKeyDown(KeyCode.Delete))
        {
            if (selected != null)
            {
                stickerManager.RemoveSticker(selected.id);
            }
        }

        if (Input.GetKeyDown(KeyCode.Z) && Input.GetKey(KeyCode.LeftControl))
        {
            stickerManager.Undo();
        }

        if (Input.GetKeyDown(KeyCode.Y) && Input.GetKey(KeyCode.LeftControl))
        {
            stickerManager.Redo();
        }

        if (Input.GetKeyDown(KeyCode.B) && selected != null)
        {
            stickerManager.BringToFront(selected.id);
        }

        if (Input.GetKeyDown(KeyCode.S) && selected != null)
        {
            stickerManager.SendToBack(selected.id);
        }

        if (Input.GetKey(KeyCode.E) && selected != null)
        {
            float currentRotation = selected.rotation;
            stickerManager.RotateSticker(selected.id, currentRotation + rotationSensitivity);
        }

        if (Input.GetKey(KeyCode.Q) && selected != null)
        {
            float currentRotation = selected.rotation;
            stickerManager.RotateSticker(selected.id, currentRotation - rotationSensitivity);
        }
    }

    private void HandleMouseInput()
    {
        if (stickerManager == null || canvasRect == null)
            return;

        if (Input.GetMouseButtonDown(0))
        {
            Vector2 mousePos = Input.mousePosition;
            StickerPlacement hitPlacement = GetPlacementAtScreenPos(mousePos);

            if (hitPlacement != null)
            {
                stickerManager.SelectSticker(hitPlacement);
                draggingPlacementId = hitPlacement.id;
                dragStartPos = ScreenToNormalizedPos(mousePos);
            }
            else
            {
                stickerManager.SelectSticker((string)null);
            }
        }

        if (Input.GetMouseButton(0) && !string.IsNullOrEmpty(draggingPlacementId))
        {
            Vector2 currentNormalizedPos = ScreenToNormalizedPos(Input.mousePosition);
            stickerManager.MoveSticker(draggingPlacementId, currentNormalizedPos);
        }

        if (Input.GetMouseButtonUp(0))
        {
            draggingPlacementId = null;
        }

        float scrollDelta = Input.GetAxis("Mouse ScrollWheel");
        if (scrollDelta != 0 && !string.IsNullOrEmpty(draggingPlacementId))
        {
            StickerPlacement placement = stickerManager.GetPlacementById(draggingPlacementId);
            if (placement != null)
            {
                float newScale = placement.scale + scrollDelta * zoomSensitivity;
                stickerManager.ScaleSticker(draggingPlacementId, newScale);
            }
        }
    }

    private void HandleTouchInput()
    {
        if (stickerManager == null || canvasRect == null)
            return;

        if (Input.touchCount == 1)
        {
            Touch touch = Input.GetTouch(0);

            if (touch.phase == TouchPhase.Began)
            {
                StickerPlacement hitPlacement = GetPlacementAtScreenPos(touch.position);
                if (hitPlacement != null)
                {
                    stickerManager.SelectSticker(hitPlacement);
                    draggingPlacementId = hitPlacement.id;
                    dragStartPos = ScreenToNormalizedPos(touch.position);
                }
                else
                {
                    stickerManager.SelectSticker((string)null);
                }
            }

            if (touch.phase == TouchPhase.Moved && !string.IsNullOrEmpty(draggingPlacementId))
            {
                Vector2 currentNormalizedPos = ScreenToNormalizedPos(touch.position);
                stickerManager.MoveSticker(draggingPlacementId, currentNormalizedPos);
            }

            if (touch.phase == TouchPhase.Ended || touch.phase == TouchPhase.Canceled)
            {
                draggingPlacementId = null;
            }
        }

        if (Input.touchCount == 2)
        {
            Touch touch1 = Input.GetTouch(0);
            Touch touch2 = Input.GetTouch(1);

            float currentDistance = Vector2.Distance(touch1.position, touch2.position);

            if (Input.touchCount == 2 && !string.IsNullOrEmpty(draggingPlacementId))
            {
                StickerPlacement placement = stickerManager.GetPlacementById(draggingPlacementId);
                if (placement != null)
                {
                    if (touch1.phase == TouchPhase.Began || touch2.phase == TouchPhase.Began)
                    {
                        pinchStartDistance = currentDistance;
                    }
                    else
                    {
                        float scaleDelta = (currentDistance - pinchStartDistance) * 0.01f;
                        float newScale = placement.scale + scaleDelta;
                        stickerManager.ScaleSticker(draggingPlacementId, newScale);
                        pinchStartDistance = currentDistance;
                    }
                }
            }
        }
    }

    private StickerPlacement GetPlacementAtScreenPos(Vector2 screenPos)
    {
        var placements = stickerManager.GetAllPlacements();
        for (int i = placements.Count - 1; i >= 0; i--)
        {
            StickerPlacement placement = placements[i];
            if (!placement.isVisible)
                continue;

            Vector2 normalizedPos = ScreenToNormalizedPos(screenPos);
            Sticker sticker = StickerLibrary.Instance.GetStickerById(placement.stickerId);
            if (sticker == null)
                continue;

            float halfWidth = (sticker.width / (float)Screen.width) * placement.scale;
            float halfHeight = (sticker.height / (float)Screen.height) * placement.scale;

            if (Mathf.Abs(normalizedPos.x - placement.position.x) < halfWidth &&
                Mathf.Abs(normalizedPos.y - placement.position.y) < halfHeight)
            {
                return placement;
            }
        }

        return null;
    }

    private Vector2 ScreenToNormalizedPos(Vector2 screenPos)
    {
        if (canvasRect == null)
            return Vector2.zero;

        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            canvasRect,
            screenPos,
            null,
            out Vector2 localPos
        );

        return new Vector2(
            (localPos.x + canvasRect.rect.width * 0.5f) / canvasRect.rect.width,
            (localPos.y + canvasRect.rect.height * 0.5f) / canvasRect.rect.height
        );
    }
}
