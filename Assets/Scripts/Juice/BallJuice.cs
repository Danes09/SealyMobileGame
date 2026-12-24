using UnityEngine;

/// <summary>
/// Gives the ball a trail and a quick squash when it is hit. Added automatically to every ball when a scene loads.
/// </summary>
public class BallJuice : MonoBehaviour
{
    private Transform visual;
    private Vector3 visualScale;
    private float pop;          // 1 right after a hit, falls to 0
    private float glow;         // 1 right after a Sealy hit, falls to 0: the trail turns gold and wide
    private TrailRenderer trail;
    private Gradient normalTrail;
    private Gradient hitTrail;

    private void Start()
    {
        var sprite = GetComponentInChildren<SpriteRenderer>();

        // Only squash a child sprite: scaling the root would also resize the collider.
        if (sprite != null && sprite.transform != transform)
        {
            visual = sprite.transform;
            visualScale = visual.localScale;
        }

        float width = sprite != null ? Mathf.Min(sprite.bounds.size.x, sprite.bounds.size.y) * 0.7f : 0.3f;

        // A copied ball (MULTI-BALL) already has the trail.
        trail = GetComponent<TrailRenderer>();
        if (trail == null) trail = gameObject.AddComponent<TrailRenderer>();
        trail.time = 0.22f;
        trail.startWidth = width;
        trail.endWidth = 0f;
        trail.minVertexDistance = 0.05f;
        trail.numCapVertices = 4;
        trail.material = new Material(Shader.Find("Sprites/Default"));
        var gradient = new Gradient();
        gradient.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(new Color(0.7f, 0.9f, 1f), 1f) },
            new[] { new GradientAlphaKey(0.55f, 0f), new GradientAlphaKey(0f, 1f) });
        trail.colorGradient = gradient;
        normalTrail = gradient;
        hitTrail = new Gradient();
        hitTrail.SetKeys(
            new[] { new GradientColorKey(new Color(1f, 0.95f, 0.6f), 0f), new GradientColorKey(new Color(1f, 0.6f, 0.2f), 1f) },
            new[] { new GradientAlphaKey(0.9f, 0f), new GradientAlphaKey(0f, 1f) });
        if (sprite != null)
        {
            trail.sortingLayerID = sprite.sortingLayerID;
            trail.sortingOrder = sprite.sortingOrder - 1;
        }
    }

    /// <summary>Squashes the ball for a moment.</summary>
    public void Pop(float strength = 1f)
    {
        pop = Mathf.Max(pop, strength);
    }

    /// <summary>Sealy hit the ball: a bigger squash and a gold, wider trail for a moment.</summary>
    public void Hit(float power = 1f)
    {
        pop = Mathf.Max(pop, Mathf.Min(1.4f, power));
        glow = 1f;
        if (trail != null) trail.colorGradient = hitTrail;
    }

    private void Update()
    {
        if (trail != null && glow > 0f)
        {
            glow = Mathf.Max(0f, glow - Time.unscaledDeltaTime / 0.45f);
            trail.widthMultiplier = 1f + glow;
            trail.time = 0.22f + 0.2f * glow;
            if (glow <= 0f) trail.colorGradient = normalTrail;
        }

        if (visual == null || pop <= 0f) return;
        pop = Mathf.Max(0f, pop - Time.unscaledDeltaTime / 0.18f);
        float s = 1f + 0.35f * pop * Mathf.Sin(Mathf.Min(pop, 1f) * Mathf.PI);
        visual.localScale = visualScale * s;
    }
}
