using UnityEngine;

/// <summary>
/// "Touch the stars" levels. Glowing stars sit under and above the water; Sealy touches them to collect them.
/// Each star is one win point, so the level is won when every star is collected.
/// Star positions are offsets from the middle of the play area (x) and the water surface (y),
/// so a star at y = 1 always needs a leap and a star at y = -2 is under water.
/// </summary>
public class StarCourse : MonoBehaviour
{
    [System.Serializable]
    public class Star
    {
        public Vector2 offset;
        [Tooltip("Slides left and right this far (0 = still).")]
        public float slide;
        [Tooltip("Text shown next to the star while it is the one to get.")]
        public string hint;
        [Tooltip("Only the ball can take it, not Sealy.")]
        public bool byBall;
        [Tooltip("Not shown until a script puts it somewhere (Place).")]
        public bool waits;
    }

    public Star[] stars = new Star[0];
    [Tooltip("Show one star at a time, in order. Off: all stars show at once.")]
    public bool oneAtATime = true;
    public float slideSpeed = 0.8f;
    public float touchRadius = 0.6f;

    private static Sprite starSprite, glowSprite;
    private Transform[] shown;
    private Vector3[] home;
    private const float NextAfter = 0.8f;      // the ball that took a target flies on: the next one comes a moment later
    private float nextAt;
    private bool[] taken;
    private int next;
    private int collected;
    private float startTime;
    private FloatingText hintText;
    private int hintFor = -1;

    public int Collected { get { return collected; } }
    /// <summary>The star to get now (with one at a time).</summary>
    public int Next { get { return next; } }
    public int Total { get { return stars.Length; } }
    public Vector3 StarPosition(int i) { return shown != null && i < shown.Length && shown[i] != null ? shown[i].position : Vector3.zero; }
    public bool IsTaken(int i) { return taken != null && taken[i]; }
    public bool IsShown(int i) { return shown != null && !taken[i] && shown[i] != null && shown[i].gameObject.activeSelf; }

    /// <summary>Shows a waiting star here.</summary>
    public void Place(int i, Vector2 at)
    {
        if (shown == null || taken[i] || shown[i] == null) return;
        home[i] = shown[i].position = new Vector3(at.x, at.y, 0f);
        shown[i].gameObject.SetActive(true);
    }

    /// <summary>Gives a star without touching it.</summary>
    public void Take(int i) { if (shown != null && !taken[i] && shown[i] != null) Collect(i); }

    private void Start()
    {
        startTime = Time.time;
        shown = new Transform[stars.Length];
        home = new Vector3[stars.Length];
        taken = new bool[stars.Length];

        float surface = 0f;
        PlayArea.TryWaterTop(out surface);
        Rect area;
        float middle = PlayArea.TryGet(out area) ? area.center.x : 0f;

        for (int i = 0; i < stars.Length; i++)
        {
            home[i] = new Vector3(middle + stars[i].offset.x, surface + stars[i].offset.y, 0f);
            shown[i] = MakeStar(home[i], i);
            shown[i].gameObject.SetActive((!oneAtATime || i == 0) && !stars[i].waits);
        }

        if (GameManagerScript.Instance != null) GameManagerScript.Instance.gameEndCondition = stars.Length;
    }

    private void Update()
    {
        UpdateCounter();
        PlayerMovement sealy = PlayerMovement.FindMain();
        if (sealy == null || shown == null) return;
        Vector2 at = sealy.transform.position;
        if (nextAt > 0f && Time.time > nextAt) { nextAt = 0f; if (next < stars.Length && shown[next] != null) shown[next].gameObject.SetActive(true); }

        for (int i = 0; i < stars.Length; i++)
        {
            if (taken[i] || shown[i] == null || !shown[i].gameObject.activeSelf) continue;

            // Gentle bob, slide and pulse so the star reads as "touch me".
            float t = Time.time - startTime;
            Vector3 p = home[i] + Vector3.up * Mathf.Sin(t * 2.2f + i) * 0.08f;
            if (stars[i].slide > 0f) p.x += Mathf.Sin(t * slideSpeed + i * 1.3f) * stars[i].slide;
            shown[i].position = p;
            shown[i].localScale = Vector3.one * (0.55f + Mathf.Sin(t * 5f) * 0.04f);
            shown[i].GetChild(0).localScale = Vector3.one * (2.2f + Mathf.Sin(t * 3f) * 0.25f);
            shown[i].Rotate(0f, 0f, 40f * Time.deltaTime);

            ShowHint(i);

            if (stars[i].byBall)
            {
                foreach (var b in BouncingBall.All)
                    if (b != null && Vector2.Distance(b.transform.position, p) < touchRadius) { Collect(i); break; }
            }
            else if (Vector2.Distance(at, p) < touchRadius) Collect(i);
        }
    }

    private void Collect(int i)
    {
        taken[i] = true;
        collected++;
        Vector3 p = shown[i].position;
        Destroy(shown[i].gameObject);
        if (hintText != null && hintFor == i) { Destroy(hintText.gameObject); hintText = null; }

        Juice.ItemCollected(ItemDrop.ITEM_POINTS, p);
        Juice.Text(p + Vector3.up * 0.5f, collected < stars.Length ? collected + " / " + stars.Length : "ALL STARS!", new Color(1f, 0.86f, 0.3f), 1.2f);
        if (PlayerManagerScript.Instance != null) PlayerManagerScript.Instance.GainPoints(5);

        if (oneAtATime)
        {
            for (next = i + 1; next < stars.Length && taken[next]; next++) { }
            if (next < stars.Length && !stars[next].waits)
            {
                if (stars[next].byBall) nextAt = Time.time + NextAfter;
                else shown[next].gameObject.SetActive(true);
            }
        }

        if (GameManagerScript.Instance != null) GameManagerScript.Instance.AddGameEndPoints(1);
    }

    private void ShowHint(int i)
    {
        if (hintFor == i || string.IsNullOrEmpty(stars[i].hint)) return;
        if (Time.time - startTime < 2.7f) return;      // the level's title is in the same spot first
        if (oneAtATime && i != next) return;
        hintFor = i;
        if (hintText != null) Destroy(hintText.gameObject);
        // Centred in the play area so long hints never run off the screen edge.
        Rect area;
        Vector3 at = home[i] + Vector3.up * 0.85f;
        at.x = PlayArea.TryGet(out area) ? area.center.x : 0f;
        hintText = Juice.Hint(at, stars[i].hint, Color.white, 0.62f, 9999f);
    }

    private void UpdateCounter()
    {
        var ui = GameUIManagerScript.Instance;
        if (ui == null) return;
        ui.Firstscene = true;
        ui.goalWord = "STARS";
        ui.boxleft = stars.Length - collected;
    }

    private Transform MakeStar(Vector3 position, int index)
    {
        if (starSprite == null) BuildSprites();
        var star = new GameObject("Star " + (index + 1));
        star.transform.SetParent(transform, false);
        star.transform.position = position;
        star.transform.localScale = Vector3.one * 0.55f;

        var glow = new GameObject("Glow");
        glow.transform.SetParent(star.transform, false);
        var g = glow.AddComponent<SpriteRenderer>();
        g.sprite = glowSprite;
        g.color = new Color(1f, 0.85f, 0.35f, 0.45f);
        g.sortingOrder = 480;

        var s = star.AddComponent<SpriteRenderer>();
        s.sprite = starSprite;
        s.sortingOrder = 481;
        if (stars[index].byBall)
        {
            // A red ring, the colour of the ball: this one is a target.
            var ring = new GameObject("Target").AddComponent<SpriteRenderer>();
            ring.transform.SetParent(star.transform, false);
            ring.transform.localScale = Vector3.one * 1.75f;
            ring.sprite = SealyShapes.Ring;
            ring.color = new Color(0.95f, 0.25f, 0.25f, 0.95f);
            ring.sortingOrder = 479;
        }
        return star.transform;
    }

    // Drawn in code so the level needs no new art files.
    private static void BuildSprites()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        var glow = new Texture2D(64, 64, TextureFormat.RGBA32, false);
        Color gold = new Color(1f, 0.82f, 0.25f), light = new Color(1f, 0.96f, 0.7f), edge = new Color(0.85f, 0.45f, 0.1f);
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x - c) / c, dy = (y - c) / c;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Atan2(dy, dx) + Mathf.PI / 2f;
                float k = Mathf.Abs(Mathf.Repeat(a * 5f / (2f * Mathf.PI), 1f) - 0.5f) * 2f;   // 0 at a point, 1 between
                float outer = Mathf.Lerp(0.98f, 0.45f, Mathf.SmoothStep(0f, 1f, k));
                float d = outer - r;
                Color col = Color.clear;
                if (d > 0f)
                {
                    col = d < 0.07f ? edge : Color.Lerp(gold, light, Mathf.Clamp01(1f - r * 1.6f + dy * 0.4f));
                    col.a = Mathf.Clamp01(d * 60f);
                }
                tex.SetPixel(x, y, col);
            }
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float r = Vector2.Distance(new Vector2(x, y), new Vector2(31.5f, 31.5f)) / 31.5f;
                glow.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - r), 2f)));
            }
        tex.Apply();
        glow.Apply();
        starSprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        glowSprite = Sprite.Create(glow, new Rect(0, 0, 64, 64), new Vector2(0.5f, 0.5f), 64);
    }
}
