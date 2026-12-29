using UnityEngine;

/// <summary>
/// While the ball flies, a ring on the water shows where it will come down, so Sealy can get there first.
/// In the last second before it lands the ring closes in on the spot: when it is small, the ball is about to hit.
/// The path is worked out ahead with the same rules as the real ball: gravity, mirror bounces off walls, the ceiling
/// and crates keeping 90% of the speed. Added to the ball automatically.
/// </summary>
[RequireComponent(typeof(BouncingBall))]
public class BallLandingMarker : MonoBehaviour
{
    private const float Step = 0.02f;
    private const float LookAhead = 3f;        // seconds of flight worked out ahead
    private const float ClosingTime = 1f;      // the ring closes in over the last second
    private const int MaxBounces = 4;

    private BouncingBall ball;
    private Rigidbody2D rb;
    private CircleCollider2D shape;
    private float radius = 0.25f;
    private int mask;

    private Transform marker;
    private SpriteRenderer ring, dot;
    private static Sprite ringSprite, dotSprite;
    private float alpha;
    private float shownX;
    private readonly RaycastHit2D[] hits = new RaycastHit2D[8];

    public bool Showing { get { return alpha > 0.5f; } }
    public Vector2 PredictedSpot { get; private set; }
    public float PredictedTime { get; private set; }

    private void Start()
    {
        ball = GetComponent<BouncingBall>();
        rb = GetComponent<Rigidbody2D>();
        foreach (var c in GetComponentsInChildren<CircleCollider2D>(true))
            if (c.name == "ObstacleCollider") shape = c;
        if (shape != null)
            radius = shape.radius * Mathf.Abs(shape.transform.lossyScale.y);
        // Everything any of the ball's solid colliders bounces off: walls and water, and also enemies, balloons and crates.
        mask = 0;
        foreach (var c in GetComponentsInChildren<Collider2D>(true))
            if (!c.isTrigger) mask |= Physics2D.GetLayerCollisionMask(c.gameObject.layer);
        if (mask == 0) mask = Physics2D.DefaultRaycastLayers;

        if (ringSprite == null) MakeSprites();
        marker = new GameObject("Ball Landing").transform;
        ring = NewPart("Ring", ringSprite, 471);
        dot = NewPart("Dot", dotSprite, 472);
        marker.gameObject.SetActive(false);
    }

    private SpriteRenderer NewPart(string name, Sprite sprite, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(marker, false);
        var r = go.AddComponent<SpriteRenderer>();
        r.sprite = sprite;
        r.sortingOrder = order;
        return r;
    }

    private void OnDestroy()
    {
        if (marker != null) Destroy(marker.gameObject);
    }

    private void LateUpdate()
    {
        Vector2 spot = PredictedSpot; float time = 0f;
        bool flying = ball.enabled && rb.bodyType == RigidbodyType2D.Dynamic && rb.linearVelocity.sqrMagnitude > 1f;
        bool found = flying && Predict(out spot, out time);
        if (!found) { spot = PredictedSpot; time = 0f; }
        else { PredictedSpot = spot; PredictedTime = time; }

        alpha = Mathf.MoveTowards(alpha, found ? 1f : 0f, Time.deltaTime * (found ? 20f : 4f));
        if (alpha <= 0f)
        {
            marker.gameObject.SetActive(false);
            return;
        }
        marker.gameObject.SetActive(true);

        // Slide rather than jump when the path changes a little (a wall bounce, a hit).
        shownX = found && Mathf.Abs(shownX - spot.x) < 1.5f ? Mathf.Lerp(shownX, spot.x, 1f - Mathf.Exp(-20f * Time.deltaTime)) : spot.x;
        float water; PlayArea.TryWaterTop(out water);
        marker.position = new Vector3(shownX, water + 0.02f, 0f);

        // Ring: wide and faint far out, closing to ball size in the last second.
        float closing = Mathf.Clamp01(1f - time / ClosingTime);
        float size = Mathf.Lerp(2f, 1.05f, closing) * radius * 2f;
        float pulse = 1f + Mathf.Sin(Time.time * 14f) * 0.05f * closing;
        ring.transform.localScale = new Vector3(size * pulse, size * pulse * 0.45f, 1f);   // flat, lying on the water
        Color gold = new Color(1f, 0.85f, 0.3f);
        ring.color = new Color(gold.r, gold.g, gold.b, alpha * Mathf.Lerp(0.45f, 0.95f, closing));
        dot.transform.localScale = Vector3.one * 0.24f;
        dot.color = new Color(1f, 1f, 1f, alpha * Mathf.Lerp(0.4f, 0.9f, closing));
    }

    //! Follows the ball's flight ahead of time until it reaches the water.
    private bool Predict(out Vector2 spot, out float time)
    {
        Vector2 p = rb.position;
        Vector2 v = rb.linearVelocity;
        Vector2 g = new Vector2(Flow.Wind, ball.Gravity);
        float damping = rb.linearDamping;
        float water;
        bool hasWater = PlayArea.TryWaterTop(out water);
        int bounces = 0;
        spot = p; time = 0f;
        if (!hasWater) return false;

        for (float t = 0f; t < LookAhead; t += Step)
        {
            v += g * Step;
            if (damping > 0f) v *= 1f / (1f + damping * Step);
            Vector2 move = v * Step;
            float dist = move.magnitude;

            // Reached the water line.
            if (p.y + move.y <= water + radius && v.y < 0f)
            {
                float k = Mathf.Clamp01((p.y - (water + radius)) / Mathf.Max(-move.y, 0.0001f));
                spot = new Vector2(p.x + move.x * k, water);
                time = t + Step * k;
                return true;
            }

            RaycastHit2D hit = Cast(p, move / Mathf.Max(dist, 0.0001f), dist);
            if (hit.collider != null && !hit.collider.CompareTag("Water"))
            {
                if (++bounces > MaxBounces) return false;
                p = hit.centroid + hit.normal * 0.01f;
                var bumper = hit.collider.GetComponent<BumperRule>();
                if (bumper != null) { v = bumper.owner.After(p, v, hit.normal, ball.HitSpeed); continue; }
                // Same as the real ball: enemies send it back softer, everything else keeps 90%.
                if (Vector2.Dot(v, hit.normal) < 0f)
                {
                    float speed = hit.collider.CompareTag("Enemy") ? Mathf.Min(v.magnitude, ball.HitSpeed * 0.55f) : v.magnitude * 0.9f;
                    v = Vector2.Reflect(v, hit.normal).normalized * speed;
                }
                continue;
            }
            p += move;
        }
        return false;
    }

    // First solid thing in the way that the ball bounces off (not Sealy, not items, not the ball itself).
    private RaycastHit2D Cast(Vector2 from, Vector2 direction, float distance)
    {
        int n = Physics2D.CircleCast(from, radius * 0.95f, direction, new ContactFilter2D { useLayerMask = true, layerMask = mask, useTriggers = false }, hits, distance);
        RaycastHit2D best = default(RaycastHit2D);
        float bestDistance = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            var c = hits[i].collider;
            if (c == null || c.transform.IsChildOf(transform)) continue;
            if (c.GetComponentInParent<PlayerMovement>() != null || c.CompareTag("Item") || c.CompareTag("Ball")) continue;
            if (hits[i].distance < bestDistance) { best = hits[i]; bestDistance = hits[i].distance; }
        }
        return best;
    }

    private static void MakeSprites()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var d = new Texture2D(32, 32, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(63.5f, 63.5f)) / 63.5f;
                float a = Mathf.Clamp01((1f - Mathf.Abs(r - 0.8f) / 0.17f) * 1.6f);
                // Flattened look: brighter on the near (bottom) half like a ring lying on the water.
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * (y < size / 2 ? 1f : 0.7f)));
            }
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                d.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - r) * 5f)));
            }
        tex.Apply();
        d.Apply();
        ringSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        dotSprite = Sprite.Create(d, new Rect(0, 0, 32, 32), new Vector2(0.5f, 0.5f), 32);
    }
}
