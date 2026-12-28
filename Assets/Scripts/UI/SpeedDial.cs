using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A small round dial in the bottom left corner that shows how fast Sealy is going. The white mark is the speed
/// Sealy needs to leap: past it, swimming up, the dial turns gold and says LEAP!
/// </summary>
public class SpeedDial : MonoBehaviour
{
    private const float Size = 150f, Arc = 0.75f;      // three quarters of a circle, open at the bottom

    public static SpeedDial Instance { get; private set; }
    /// <summary>What the dial shows, 0 to 1.</summary>
    public float Shown { get; private set; }

    private static readonly Color Slow = new Color(0.42f, 0.82f, 1f), Fast = new Color(0.45f, 0.95f, 0.55f), Leap = new Color(1f, 0.84f, 0.25f);
    private static Sprite band;

    private PlayerMovement player;
    private Image fill;
    private RectTransform mark;
    private TextMeshProUGUI word;
    private bool leaping;

    public static void Create(Transform parent, Vector2 at)
    {
        if (parent.Find("SpeedDial") != null) return;
        var rt = SealyUI.Rect(parent, "SpeedDial", at, new Vector2(Size, Size));
        rt.anchorMin = rt.anchorMax = Vector2.zero;
        rt.anchoredPosition = at;
        rt.gameObject.AddComponent<SpeedDial>().Build();
    }

    private void Build()
    {
        Instance = this;
        var plate = SealyUI.Icon(transform, SealyShapes.Circle, Vector2.zero, Size);
        plate.color = new Color(0.05f, 0.1f, 0.25f, 0.5f);
        Band("Back", Size - 12f, new Color(0.05f, 0.1f, 0.25f, 0.75f)).fillAmount = Arc;
        fill = Band("Fill", Size - 12f, Slow);
        fill.fillAmount = 0f;
        mark = SealyUI.Box(transform, "LeapMark", Vector2.zero, new Vector2(7f, 30f), Color.white).rectTransform;
        word = SealyUI.Label(transform, "SPEED", new Vector2(0f, 0f), 25f, Color.white, Size);
        word.textWrappingMode = TextWrappingModes.NoWrap;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    private Image Band(string name, float size, Color colour)
    {
        if (band == null) band = MakeBand();
        var img = SealyUI.Icon(transform, band, Vector2.zero, size);
        img.name = name;
        img.color = colour;
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Radial360;
        img.fillOrigin = (int)Image.Origin360.Bottom;
        img.fillClockwise = true;
        img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);   // the open quarter sits at the bottom
        return img;
    }

    private void Update()
    {
        if (player == null) player = PlayerMovement.FindMain();
        if (player == null) return;
        float top = Mathf.Max(0.1f, player.TopSpeed);
        float want = player.Stunned ? 0f : Share(player.MoveVelocity.magnitude, top);
        Shown = Mathf.Lerp(Shown, want, 1f - Mathf.Exp(-14f * Time.deltaTime));

        fill.fillAmount = Arc * Shown;
        bool fast = player.InAir || player.SwimVelocity.y >= player.LeapSpeed;
        fill.color = fast ? Leap : Color.Lerp(Slow, Fast, Shown);
        if (fast != leaping)
        {
            leaping = fast;
            word.text = fast ? "LEAP!" : "SPEED";
            word.color = fast ? Leap : Color.white;
        }

        // The mark sits on the band at the leaping speed. The arc runs clockwise from the bottom left.
        float at = 225f - 270f * Share(player.LeapSpeed, top);
        float r = (Size - 12f) * 0.5f * 0.86f;
        mark.anchoredPosition = new Vector2(Mathf.Cos(at * Mathf.Deg2Rad), Mathf.Sin(at * Mathf.Deg2Rad)) * r;
        mark.localRotation = Quaternion.Euler(0f, 0f, at - 90f);
    }

    // A resting Sealy still drifts up or down a little: that counts as standing still.
    private static float Share(float speed, float top) { return Mathf.InverseLerp(top * 0.3f, top, speed); }

    private static Sprite MakeBand()
    {
        const int n = 160;
        float c = (n - 1) * 0.5f;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(c - d + 0.5f) * Mathf.Clamp01(d - c * 0.72f + 0.5f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
    }
}
