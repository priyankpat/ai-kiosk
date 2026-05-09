using UnityEngine;
using System;

/// <summary>
/// Particle effect system for stickers (spawn, impact, removal).
/// Uses simple procedural particles without a full particle system for lightweight rendering.
/// </summary>
public class StickerParticleEffect : MonoBehaviour
{
    [SerializeField] private int particleCount = 20;
    [SerializeField] private float lifetime = 0.6f;
    [SerializeField] private float speed = 2f;

    private struct Particle
    {
        public Vector2 position;
        public Vector2 velocity;
        public float life;
        public float maxLife;
    }

    private Particle[] particles;
    private float elapsedTime;
    private bool isActive;

    public static StickerParticleEffect SpawnAt(Vector2 worldPos, Color color, int count = 20)
    {
        var go = new GameObject("StickerParticles");
        go.transform.position = worldPos;

        var effect = go.AddComponent<StickerParticleEffect>();
        effect.particleCount = count;
        effect.Initialize();
        effect.Emit(color);

        return effect;
    }

    private void Initialize()
    {
        particles = new Particle[particleCount];
        elapsedTime = 0f;
        isActive = true;
    }

    private void Emit(Color color)
    {
        for (int i = 0; i < particleCount; i++)
        {
            float angle = (i / (float)particleCount) * 360f * Mathf.Deg2Rad;
            particles[i] = new Particle
            {
                position = Vector2.zero,
                velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * speed,
                life = lifetime,
                maxLife = lifetime
            };
        }
    }

    private void Update()
    {
        if (!isActive)
            return;

        elapsedTime += Time.deltaTime;

        for (int i = 0; i < particles.Length; i++)
        {
            particles[i].position += particles[i].velocity * Time.deltaTime;
            particles[i].life -= Time.deltaTime;

            if (particles[i].life <= 0)
            {
                particles[i].life = 0;
            }
        }

        if (elapsedTime >= lifetime)
        {
            isActive = false;
            Destroy(gameObject, 0.1f);
        }
    }

    private void OnGUI()
    {
        if (!isActive)
            return;

        for (int i = 0; i < particles.Length; i++)
        {
            float alpha = particles[i].life / particles[i].maxLife;
            if (alpha <= 0)
                continue;

            Vector3 screenPos = Camera.main.WorldToScreenPoint(transform.position + (Vector3)particles[i].position);
            float size = 4f * alpha;
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(new Rect(screenPos.x - size * 0.5f, Screen.height - screenPos.y - size * 0.5f, size, size), Texture2D.whiteTexture);
        }
    }
}
