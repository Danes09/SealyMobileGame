using UnityEngine;

/// <summary>
/// A short dotted line from the ball showing where a hit would send it right now, while Sealy is close.
/// Uses the same rule as the real hit (BouncingBall.SealHitDirection), so what you see is what you get.
/// Added to the ball automatically.
/// </summary>
[RequireComponent(typeof(BouncingBall))]
public class BallAimGuide : MonoBehaviour
{
    private const int Dots = 9;
    private const float ShowDistance = 1.9f;   // between Sealy's and the ball's middles
    private const float Seconds = 0.55f;       // how much of the flight is shown

    private BouncingBall ball;
    private SpriteRenderer[] dots;
    private static Sprite dotSprite;
    private float alpha;

    private void Start()
    {
        ball = GetComponent<BouncingBall>();
        if (dotSprite == null) dotSprite = MakeDot();
        dots = new SpriteRenderer[Dots];
        var holder = new GameObject("Ball Aim");
        for (int i = 0; i < Dots; i++)
        {
            var go = new GameObject("Dot " + i);
            go.transform.SetParent(holder.transform, false);
            var r = go.AddComponent<SpriteRenderer>();
            r.sprite = dotSprite;
            r.sortingOrder = 470;
            r.enabled = false;
            dots[i] = r;
        }
    }

    private void OnDestroy()
    {
        if (dots != null && dots.Length > 0 && dots[0] != null) Destroy(dots[0].transform.parent.gameObject);
    }

    private void LateUpdate()
    {
        PlayerMovement sealy = PlayerMovement.FindMain();
        bool show = sealy != null && sealy.isActiveAndEnabled && ball.enabled && !TapReceiver.gameInputBlocked
            && Vector2.Distance(sealy.transform.position, transform.position) < ShowDistance;
        alpha = Mathf.MoveTowards(alpha, show ? 1f : 0f, Time.deltaTime * 6f);
        // A chosen target has its own path (KickAim).
        if (KickAim.ShowsPathFor(ball)) alpha = 0f;

        if (alpha <= 0f)
        {
            foreach (var d in dots) d.enabled = false;
            return;
        }

        Vector2 start = transform.position;
        Vector2 velocity = ball.SealHitDirection(sealy.transform.position, sealy.MoveVelocity) * ball.HitSpeed;
        float g = ball.Gravity;
        Rect area;
        bool walls = PlayArea.TryGet(out area);

        for (int i = 0; i < Dots; i++)
        {
            float t = (i + 1) * Seconds / Dots;
            Vector2 p = start + velocity * t + 0.5f * new Vector2(Flow.Wind, g) * t * t;
            // Fold at the side walls, like the ball's mirror bounce.
            if (walls)
            {
                float minX = area.xMin + 0.25f, maxX = area.xMax - 0.25f;
                if (p.x > maxX) p.x = maxX - (p.x - maxX);
                if (p.x < minX) p.x = minX + (minX - p.x);
            }
            var d = dots[i];
            d.enabled = true;
            d.transform.position = p;
            d.transform.localScale = Vector3.one * Mathf.Lerp(0.16f, 0.08f, i / (float)(Dots - 1));
            d.color = new Color(1f, 1f, 1f, alpha * Mathf.Lerp(0.85f, 0.25f, i / (float)(Dots - 1)));
        }
    }

    private static Sprite MakeDot()
    {
        const int size = 32;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) / 15.5f;
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01((1f - r) * 6f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }
}
