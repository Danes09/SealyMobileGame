using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// A big health bar at the top of the screen while a boss (Spear Captain, Polar Bear) is on screen:
/// the boss's name, red health and blue armour in one bar with a tick for every hit, and "HITS LEFT".
/// A hit shakes the bar and a white chunk slides off; at the end it says DEFEATED!.
/// Creates itself; no scene needs it.
/// </summary>
public class BossBar : MonoBehaviour
{
    // In the top row, between the pause button and the points: the boss at the top, Sealy's own bars at the bottom.
    private const float Width = 626f, BarHeight = 44f, Middle = -61f;
    private static float Top { get { return -38f - SafeArea.TopInset; } }

    private static BossBar instance;
    private RectTransform panel;
    private Image back, chip, armour, health, flash;
    private RectTransform ticks;
    private TextMeshProUGUI title, count;
    private CanvasGroup group;

    private EnemyManagerScript boss;
    private float searchTimer;
    private float shownChip = 1f;
    private float lastLeft = -1f;
    private float shake, flashAlpha;
    private float defeatedTime = -1f;
    private int tickTotal = -1;

    public static BossBar Instance { get { return instance; } }
    public bool Showing { get { return group != null && group.alpha > 0.5f; } }
    public string Title { get { return title != null ? title.text : ""; } }
    public string Count { get { return count != null ? count.text : ""; } }
    public float HealthFill { get { return health != null ? health.fillAmount : 0f; } }
    public float ArmourFill { get { return armour != null ? armour.fillAmount : 0f; } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Create()
    {
        if (instance != null) return;
        var go = new GameObject("BossBar");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<BossBar>();
        instance.Build();
        SceneManager.sceneLoaded += (s, m) => { if (instance != null) instance.ResetForScene(); };
    }

    private void ResetForScene()
    {
        boss = null;
        defeatedTime = -1f;
        lastLeft = -1f;
        tickTotal = -1;
        group.alpha = 0f;
    }

    private void Build()
    {
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 40;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.matchWidthOrHeight = 0f;

        panel = new GameObject("Panel", typeof(RectTransform)).GetComponent<RectTransform>();
        panel.SetParent(transform, false);
        panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 1f);
        panel.pivot = new Vector2(0.5f, 1f);
        panel.anchoredPosition = new Vector2(Middle, Top);
        panel.sizeDelta = new Vector2(Width + 16f, BarHeight + 16f);
        group = panel.gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;
        group.blocksRaycasts = false;
        group.interactable = false;

        Sprite round = RoundSprite();
        back = Box("Back", round, Vector2.zero, new Vector2(Width + 16f, BarHeight + 16f), new Color(0.08f, 0.1f, 0.18f, 0.92f));
        chip = Bar("Chip", Color.white);
        armour = Bar("Armour", new Color(0.42f, 0.78f, 1f));
        health = Bar("Health", new Color(0.93f, 0.25f, 0.27f));
        ticks = new GameObject("Ticks", typeof(RectTransform)).GetComponent<RectTransform>();
        ticks.SetParent(panel, false);
        Place(ticks, new Vector2(0f, -8f), new Vector2(Width, BarHeight));
        flash = Bar("Flash", new Color(1f, 1f, 1f, 0f));
        flash.fillAmount = 1f;
        // The name sits inside the bar on the left, the hits left on the right.
        title = Text("Name", TextAlignmentOptions.Left);
        count = Text("Hits", TextAlignmentOptions.Right);
    }

    private TextMeshProUGUI Text(string name, TextAlignmentOptions align)
    {
        var t = new GameObject(name, typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        t.rectTransform.SetParent(panel, false);
        Place(t.rectTransform, new Vector2(0f, -8f), new Vector2(Width - 32f, BarHeight));
        t.font = Juice.Font;
        t.fontSize = 28f;
        t.alignment = align == TextAlignmentOptions.Left ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
        t.color = Color.white;
        t.outlineWidth = 0.25f;
        t.outlineColor = new Color32(20, 24, 40, 255);
        t.textWrappingMode = TextWrappingModes.NoWrap;
        return t;
    }

    private Image Box(string name, Sprite sprite, Vector2 at, Vector2 size, Color colour)
    {
        var img = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
        img.rectTransform.SetParent(panel, false);
        Place(img.rectTransform, at, size);
        img.sprite = sprite;
        img.type = Image.Type.Sliced;
        img.color = colour;
        img.raycastTarget = false;
        return img;
    }

    private static Sprite square;

    private Image Bar(string name, Color colour)
    {
        // A filled Image needs a sprite to cut; a plain square one, framed by the rounded back.
        if (square == null)
        {
            var tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color[16];
            for (int i = 0; i < 16; i++) px[i] = Color.white;
            tex.SetPixels(px);
            tex.Apply();
            square = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 100f);
        }
        var img = Box(name, square, new Vector2(0f, -8f), new Vector2(Width, BarHeight), colour);
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Horizontal;
        img.fillOrigin = 0;
        img.fillAmount = 1f;
        return img;
    }

    private static void Place(RectTransform rt, Vector2 at, Vector2 size)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = at;
        rt.sizeDelta = size;
    }

    private void Update()
    {
        // Hidden while the game is paused or over, so it never shows on top of the pause card.
        var cv = GetComponent<Canvas>();
        if (cv != null) cv.enabled = Time.timeScale > 0f;
        float dt = Time.unscaledDeltaTime;
        FindBoss(dt);

        bool alive = boss != null && boss.gameObject.activeInHierarchy && boss.enemyHealth > 0f && boss.GetComponentInParent<EnemyFall>() == null;
        if (boss != null && !alive && defeatedTime < 0f && lastLeft >= 0f)
        {
            defeatedTime = Time.unscaledTime;
            title.text = "DEFEATED!";
            title.alignment = TextAlignmentOptions.Midline;
            title.color = new Color(1f, 0.86f, 0.3f);
            count.text = "";
            Juice.Text(Camera.main != null ? Camera.main.transform.position + Vector3.up * 2f : Vector3.zero, "BOSS DEFEATED!", new Color(1f, 0.86f, 0.3f), 1.6f);
        }

        bool show = (alive && OnScreen(boss)) || (defeatedTime >= 0f && Time.unscaledTime - defeatedTime < 1.6f);
        group.alpha = Mathf.MoveTowards(group.alpha, show ? 1f : 0f, dt * 4f);
        if (group.alpha <= 0f || boss == null) return;

        float maxHealth = Mathf.Max(boss.MaxHealth, 0.01f), maxArmour = Mathf.Max(boss.MaxArmor, 0f);
        float total = maxHealth + maxArmour;
        float h = Mathf.Max(boss.enemyHealth, 0f), a = Mathf.Max(boss.enemyArmorHP, 0f);
        if (defeatedTime >= 0f) { h = 0f; a = 0f; }

        health.fillAmount = h / total;
        armour.fillAmount = (h + a) / total;
        float now = (h + a) / total;
        shownChip = Mathf.MoveTowards(Mathf.Max(shownChip, now), now, dt * 0.6f);
        chip.fillAmount = shownChip;

        if (alive)
        {
            title.text = NameOf(boss);
            title.alignment = TextAlignmentOptions.MidlineLeft;
            title.color = Color.white;
            int left = Mathf.CeilToInt(h + a);
            count.text = left + (left == 1 ? " HIT LEFT" : " HITS LEFT");
            if (lastLeft >= 0f && left < lastLeft) { shake = 1f; flashAlpha = 0.85f; }
            lastLeft = left;
        }

        if (tickTotal != Mathf.RoundToInt(total)) BuildTicks(Mathf.RoundToInt(total));

        shake = Mathf.MoveTowards(shake, 0f, dt * 4f);
        flashAlpha = Mathf.MoveTowards(flashAlpha, 0f, dt * 3f);
        flash.color = new Color(1f, 1f, 1f, flashAlpha);
        panel.anchoredPosition = new Vector2(Middle + Mathf.Sin(Time.unscaledTime * 70f) * 10f * shake, Top);
    }

    private void FindBoss(float dt)
    {
        if (boss != null && boss.gameObject.activeInHierarchy) return;
        if (boss != null && defeatedTime >= 0f) return;
        searchTimer -= dt;
        if (searchTimer > 0f) return;
        searchTimer = 0.25f;
        foreach (var e in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
        {
            if (e.IsBoss && e.gameObject.activeInHierarchy && e.enemyHealth > 0f)
            {
                if (boss != e) { lastLeft = -1f; shownChip = 1f; defeatedTime = -1f; }
                boss = e;
                return;
            }
        }
    }

    // The bar shows only once the boss is actually in view (bosses wait in the top part of the level).
    private static bool OnScreen(EnemyManagerScript e)
    {
        Camera cam = Camera.main;
        if (cam == null) return true;
        Vector3 v = cam.WorldToViewportPoint(e.transform.position);
        return v.x > -0.1f && v.x < 1.1f && v.y > -0.05f && v.y < 1.05f;
    }

    public static string NameOf(EnemyManagerScript e)
    {
        int level = LevelProgress.CurrentLevelNumber();
        if (e.isPolarBear) return level == 14 || level == 32 ? "POLAR BEAR" : level == 48 ? "GREAT BEAR" : "POLAR KING";
        return level == 13 || level == 24 ? "SPEAR CAPTAIN" : level == 47 ? "ICE CAPTAIN" : "CAPTAIN'S REVENGE";
    }

    private void BuildTicks(int total)
    {
        tickTotal = total;
        for (int i = ticks.childCount - 1; i >= 0; i--) Destroy(ticks.GetChild(i).gameObject);
        if (total < 2 || total > 40) return;
        for (int i = 1; i < total; i++)
        {
            var t = new GameObject("Tick", typeof(RectTransform)).AddComponent<Image>();
            t.rectTransform.SetParent(ticks, false);
            t.rectTransform.anchorMin = t.rectTransform.anchorMax = new Vector2(i / (float)total, 0.5f);
            t.rectTransform.sizeDelta = new Vector2(4f, BarHeight - 10f);
            t.color = new Color(0.08f, 0.1f, 0.18f, 0.55f);
            t.raycastTarget = false;
        }
    }

    private static Sprite RoundSprite()
    {
        const int size = 64, r = 20;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(r - x, x - (size - 1 - r), 0), dy = Mathf.Max(r - y, y - (size - 1 - r), 0);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f)));
            }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
    }
}
