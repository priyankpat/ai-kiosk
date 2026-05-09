using UnityEngine;
using UnityEngine.UI;
using System;

/// <summary>
/// Animates sprite sheets on sticker Images.
/// Cycles through sprite frames at configurable speed.
/// </summary>
public class SpriteAnimator : MonoBehaviour
{
    private Image targetImage;
    private Sprite[] frames;
    private float frameRate;
    private bool loop;
    private Action onComplete;

    private int currentFrame;
    private float frameTimer;
    private bool isPlaying;

    public static SpriteAnimator Create(Image targetImage, Sprite[] frames, float fps = 10f)
    {
        var animator = targetImage.gameObject.AddComponent<SpriteAnimator>();
        animator.targetImage = targetImage;
        animator.frames = frames;
        animator.frameRate = fps;
        animator.loop = true;
        return animator;
    }

    public SpriteAnimator SetLooping(bool value)
    {
        loop = value;
        return this;
    }

    public SpriteAnimator OnComplete(Action callback)
    {
        onComplete = callback;
        return this;
    }

    public void Play()
    {
        isPlaying = true;
        currentFrame = 0;
        frameTimer = 0f;
        if (frames != null && frames.Length > 0 && targetImage != null)
        {
            targetImage.sprite = frames[0];
        }
    }

    public void Stop()
    {
        isPlaying = false;
    }

    public void Pause()
    {
        isPlaying = false;
    }

    public void Resume()
    {
        isPlaying = true;
    }

    private void Update()
    {
        if (!isPlaying || frames == null || frames.Length == 0 || targetImage == null)
            return;

        frameTimer += Time.deltaTime;
        float frameDuration = 1f / frameRate;

        if (frameTimer >= frameDuration)
        {
            frameTimer -= frameDuration;
            currentFrame++;

            if (currentFrame >= frames.Length)
            {
                if (loop)
                {
                    currentFrame = 0;
                }
                else
                {
                    currentFrame = frames.Length - 1;
                    isPlaying = false;
                    onComplete?.Invoke();
                    return;
                }
            }

            targetImage.sprite = frames[currentFrame];
        }
    }
}
