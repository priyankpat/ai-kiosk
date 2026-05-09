using UnityEngine;
using System;

/// <summary>
/// Simple tweening system for animating StickerPlacement properties.
/// Supports easing functions and callbacks on completion.
/// </summary>
public class StickerTween : MonoBehaviour
{
    public enum EaseType
    {
        Linear,
        InQuad,
        OutQuad,
        InOutQuad,
        InCubic,
        OutCubic,
        InOutCubic
    }

    private string placementId;
    private float duration;
    private float elapsed;
    private EaseType easeType;
    private Action onComplete;

    private Vector2 startPos, endPos;
    private float startScale, endScale;
    private float startAlpha, endAlpha;
    private bool tweenPosition, tweenScale, tweenAlpha;

    public static StickerTween Animate(string placementId, float duration, EaseType easeType = EaseType.OutQuad)
    {
        var go = new GameObject("StickerTween");
        var tween = go.AddComponent<StickerTween>();
        tween.placementId = placementId;
        tween.duration = duration;
        tween.easeType = easeType;
        tween.elapsed = 0f;
        return tween;
    }

    public StickerTween Position(Vector2 target)
    {
        StickerPlacement placement = StickerManager.Instance.GetPlacementById(placementId);
        if (placement != null)
        {
            startPos = placement.position;
            endPos = target;
            tweenPosition = true;
        }
        return this;
    }

    public StickerTween Scale(float target)
    {
        StickerPlacement placement = StickerManager.Instance.GetPlacementById(placementId);
        if (placement != null)
        {
            startScale = placement.scale;
            endScale = target;
            tweenScale = true;
        }
        return this;
    }

    public StickerTween Alpha(float target)
    {
        StickerPlacement placement = StickerManager.Instance.GetPlacementById(placementId);
        if (placement != null)
        {
            startAlpha = placement.alpha;
            endAlpha = target;
            tweenAlpha = true;
        }
        return this;
    }

    public StickerTween OnComplete(Action callback)
    {
        onComplete = callback;
        return this;
    }

    private void Update()
    {
        if (elapsed >= duration)
        {
            StickerManager manager = StickerManager.Instance;
            StickerPlacement placement = manager.GetPlacementById(placementId);

            if (placement != null)
            {
                if (tweenPosition)
                    manager.MoveSticker(placementId, endPos);
                if (tweenScale)
                    manager.ScaleSticker(placementId, endScale);
                if (tweenAlpha)
                    placement.alpha = endAlpha;
            }

            onComplete?.Invoke();
            Destroy(gameObject);
            return;
        }

        float t = elapsed / duration;
        float eased = Ease(t, easeType);

        StickerManager stickerManager = StickerManager.Instance;
        StickerPlacement p = stickerManager.GetPlacementById(placementId);
        if (p != null)
        {
            if (tweenPosition)
            {
                Vector2 newPos = Vector2.Lerp(startPos, endPos, eased);
                stickerManager.MoveSticker(placementId, newPos);
            }
            if (tweenScale)
            {
                float newScale = Mathf.Lerp(startScale, endScale, eased);
                stickerManager.ScaleSticker(placementId, newScale);
            }
            if (tweenAlpha)
            {
                p.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);
            }
        }

        elapsed += Time.deltaTime;
    }

    private float Ease(float t, EaseType type)
    {
        return type switch
        {
            EaseType.Linear => t,
            EaseType.InQuad => t * t,
            EaseType.OutQuad => t * (2f - t),
            EaseType.InOutQuad => t < 0.5f ? 2f * t * t : -1f + (4f - 2f * t) * t,
            EaseType.InCubic => t * t * t,
            EaseType.OutCubic => 1f + (t - 1f) * (t - 1f) * (t - 1f),
            EaseType.InOutCubic => t < 0.5f ? 4f * t * t * t : 1f + (t - 1f) * (2f * (t - 2f)) * (2f * (t - 2f)),
            _ => t
        };
    }
}
