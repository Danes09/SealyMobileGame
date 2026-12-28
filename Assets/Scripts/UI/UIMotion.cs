using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Small looping moves for UI pictures so menus and the world map feel alive:
/// Patrol (walk left and right, turning around), Rise (bubbles, balloons), Fall (snow),
/// Drift (endless sideways scroll for waves and clouds) and Ripple (a ring that grows and fades).
/// Set the RectTransform position before adding this; that position is the starting point.
/// </summary>
public class UIMotion : MonoBehaviour
{
    public enum Kind { Patrol, Rise, Fall, Drift, Ripple }

    public Kind kind;
    [Tooltip("UI units per second (Rise, Fall, Drift) or walk speed (Patrol).")]
    public float speed = 60f;
    [Tooltip("Patrol: how far left and right. Drift: distance before it wraps back.")]
    public float range = 200f;
    [Tooltip("Rise and Fall: the pictures loop between these heights.")]
    public float top = 400f, bottom = 0f;
    [Tooltip("Ripple: seconds per ring.")]
    public float duration = 2.5f;

    private RectTransform rect;
    private Vector2 start;
    private Vector3 baseScale;
    private Graphic graphic;
    private float baseAlpha = 1f, time;

    private void Awake()
    {
        rect = (RectTransform)transform;
        start = rect.anchoredPosition;
        baseScale = rect.localScale;
        graphic = GetComponent<Graphic>();
        if (graphic != null) baseAlpha = graphic.color.a;
        time = Random.value * 10f;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        time += dt;
        Vector2 p = rect.anchoredPosition;
        switch (kind)
        {
            case Kind.Patrol:
            {
                float w = speed / Mathf.Max(1f, range);
                p.x = start.x + Mathf.Sin(time * w) * range;
                p.y = start.y + Mathf.Abs(Mathf.Sin(time * 7f)) * 8f; // little hops while walking
                float facing = Mathf.Cos(time * w) >= 0f ? 1f : -1f;
                rect.localScale = new Vector3(Mathf.Abs(baseScale.x) * facing, baseScale.y, baseScale.z);
                break;
            }
            case Kind.Rise:
                p.y += speed * dt;
                p.x = start.x + Mathf.Sin(time * 2f) * 14f;
                if (p.y > top) p.y = bottom;
                break;
            case Kind.Fall:
                p.y -= speed * dt;
                p.x = start.x + Mathf.Sin(time * 1.5f) * 20f;
                if (p.y < bottom) p.y = top;
                break;
            case Kind.Drift:
                // Wraps inside -range/2 .. +range/2 (off screen for clouds; one wave apart for wave rows, so it looks endless).
                p.x = -range * 0.5f + Mathf.Repeat(start.x + range * 0.5f + time * speed, range);
                break;
            case Kind.Ripple:
            {
                float k = Mathf.Repeat(time, duration) / duration;
                rect.localScale = baseScale * (0.3f + 1.3f * k);
                if (graphic != null) { var c = graphic.color; c.a = baseAlpha * (1f - k); graphic.color = c; }
                break;
            }
        }
        rect.anchoredPosition = p;
    }
}

/// <summary>Picks how the 1080x1920 layout scales so it always fits: by width on tall phones, by height on wide screens.</summary>
public class AutoMatch : MonoBehaviour
{
    private CanvasScaler scaler;

    private void Awake() { scaler = GetComponent<CanvasScaler>(); Apply(); }
    private void Update() { Apply(); }

    private void Apply()
    {
        if (scaler == null) return;
        float aspect = CameraFit.TestAspect > 0f ? CameraFit.TestAspect : (float)Screen.width / Mathf.Max(1, Screen.height);
        scaler.matchWidthOrHeight = aspect > 1080f / 1920f ? 1f : 0f;
    }
}

/// <summary>Simple shapes made in code: a soft circle, a ring, and a top-to-bottom colour fade.</summary>
public static class SealyShapes
{
    private static Sprite circle, ring;

    public static Sprite Circle { get { return circle != null ? circle : (circle = Make(false)); } }
    public static Sprite Ring { get { return ring != null ? ring : (ring = Make(true)); } }

    private static Sprite Make(bool hollow)
    {
        const int n = 128;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n * 0.5f - 1f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - r) * (x - r) + (y - r) * (y - r));
                float a = Mathf.Clamp01(r - d + 0.5f);
                if (hollow) a *= Mathf.Clamp01(d - (r - 10f) + 0.5f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>A tall sprite that fades from one colour at the top to another at the bottom.</summary>
    public static Sprite Fade(Color topColour, Color bottomColour)
    {
        var tex = new Texture2D(2, 128, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        for (int y = 0; y < 128; y++)
        {
            Color c = Color.Lerp(bottomColour, topColour, y / 127f);
            tex.SetPixel(0, y, c); tex.SetPixel(1, y, c);
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, 2, 128), new Vector2(0.5f, 0.5f), 100f);
    }

    /// <summary>A plain picture placed in a parent at a position (centre anchored unless changed).</summary>
    public static Image Picture(Transform parent, string name, Sprite sprite, Vector2 at, Vector2 size, Color colour)
    {
        var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rt.SetParent(parent, false);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = at;
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = colour;
        img.raycastTarget = false;
        img.preserveAspect = sprite != null && sprite != circle && sprite != ring;
        return img;
    }
}
