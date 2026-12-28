using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// The four places Sealy travels through, in level order. Used by the world map and to tint each level.
/// </summary>
public static class LevelAreas
{
    public class Area
    {
        public string name, subtitle;
        public int first, last;
        public int style;          // decorations: 0 pond, 1 house, 2 aquarium, 3 Antarctica
        public Color sky, ground, accent;
    }

    public static readonly List<Area> All = new List<Area>
    {
        new Area { name = "THE POND", subtitle = "Where Sealy learns to swim", first = 1, last = 4, sky = Cosmetics.Hex("8FD4A8"), ground = Cosmetics.Hex("3E9E6A"), accent = Cosmetics.Hex("FFE066") },
        new Area { name = "OUTSIDE THE HOUSE", subtitle = "Crates and party balloons", first = 5, last = 7, style = 1, sky = Cosmetics.Hex("FFC98F"), ground = Cosmetics.Hex("D98C4A"), accent = Cosmetics.Hex("FF6B8B") },
        new Area { name = "THE AQUARIUM", subtitle = "Penguins and Tuf", first = 8, last = 13, style = 2, sky = Cosmetics.Hex("6FD3FF"), ground = Cosmetics.Hex("2A7FBF"), accent = Cosmetics.Hex("B9F3FF") },
        new Area { name = "ANTARCTICA", subtitle = "The bears are waiting", first = 14, last = 16, style = 3, sky = Cosmetics.Hex("E6F4FF"), ground = Cosmetics.Hex("9CC4E4"), accent = Cosmetics.Hex("5A7FA8") },
        new Area { name = "SUNNY BEACH", subtitle = "Sand, surf and sea mines", first = 17, last = 24, style = 0, sky = Cosmetics.Hex("FFE3A3"), ground = Cosmetics.Hex("E0A84F"), accent = Cosmetics.Hex("3FC1E0") },
        new Area { name = "TOY TOWN", subtitle = "Tin penguins and balloons", first = 25, last = 32, style = 1, sky = Cosmetics.Hex("FFC2E2"), ground = Cosmetics.Hex("B07BE0"), accent = Cosmetics.Hex("FFE066") },
        new Area { name = "THE DEEP SEA", subtitle = "Dark water, sunken captain", first = 33, last = 41, style = 2, sky = Cosmetics.Hex("5AA8E6"), ground = Cosmetics.Hex("1F4F8F"), accent = Cosmetics.Hex("8FF0FF") },
        new Area { name = "THE NORTH POLE", subtitle = "The king's last stand", first = 42, last = 50, style = 3, sky = Cosmetics.Hex("F0F6FF"), ground = Cosmetics.Hex("A7B8E8"), accent = Cosmetics.Hex("E5383B") },
    };

    public static Area Of(int level)
    {
        foreach (var a in All) if (level >= a.first && level <= a.last) return a;
        return All[All.Count - 1];
    }
}

/// <summary>
/// Candy Crush style map: a winding path of level bubbles from the pond (bottom) up to Antarctica (top).
/// Opened by the menu's Play button. The next locked level can be opened early by watching a rewarded ad.
/// </summary>
public class WorldMap : MonoBehaviour
{
    private const float NodeGap = 250f, AreaPad = 330f, Width = 1080f;

    private static WorldMap open;
    // Banner per area: pond green, house orange, aquarium blue, Antarctica teal (same colours as the buttons).
    private static readonly Color[] BannerColours = { new Color(0.33f, 0.78f, 0.36f), new Color(1f, 0.6f, 0.2f), new Color(0.25f, 0.62f, 0.95f), new Color(0.3f, 0.8f, 0.8f),
        new Color(1f, 0.82f, 0.2f), new Color(0.6f, 0.4f, 0.9f), new Color(0.25f, 0.62f, 0.95f), new Color(0.95f, 0.35f, 0.35f) };
    private RectTransform content;
    private ScrollRect scroll;
    private TextMeshProUGUI coins, toast;
    private float toastTime;
    private RectTransform current;
    private GameObject popup;
    // Banners and level names are moved on top of the path stones and bubbles once the map is built.
    private readonly List<Transform> onTop = new List<Transform>();

    public static bool IsOpen { get { return open != null; } }

    public static void Open()
    {
        if (open != null) return;
        var canvas = SealyUI.Screen("WorldMap", 55);
        open = canvas.gameObject.AddComponent<WorldMap>();
        open.Build();
        GameAudio.Play("ui_open", 0.9f, 0f);
    }

    public static void Close()
    {
        if (open == null) return;
        GameAudio.Play("ui_back", 0.9f, 0f);
        Destroy(open.gameObject);
        open = null;
    }

    private void Build()
    {
        var t = transform;
        var view = SealyUI.Rect(t, "View", Vector2.zero, Vector2.zero);
        view.anchorMin = Vector2.zero;
        view.anchorMax = Vector2.one;
        view.sizeDelta = Vector2.zero;
        var viewImg = view.gameObject.AddComponent<Image>();
        viewImg.color = LevelAreas.All[LevelAreas.All.Count - 1].sky;
        view.gameObject.AddComponent<RectMask2D>();

        // Work out where every level bubble goes, bottom to top.
        var positions = new Dictionary<int, Vector2>();
        float y = 260f;
        var areaSpans = new List<Vector2>();
        foreach (var area in LevelAreas.All)
        {
            float start = y - 200f;
            y += 140f; // room for the area banner under the first bubble
            for (int level = area.first; level <= area.last; level++)
            {
                float x = Mathf.Sin(level * 1.15f) * 290f;
                positions[level] = new Vector2(x, y);
                y += NodeGap;
            }
            y += AreaPad - NodeGap;
            areaSpans.Add(new Vector2(start, y - 130f));
        }
        float height = y + 260f;

        content = SealyUI.Rect(view, "Content", Vector2.zero, new Vector2(Width, height));
        content.anchorMin = content.anchorMax = new Vector2(0.5f, 0f);
        content.pivot = new Vector2(0.5f, 0f);
        content.anchoredPosition = Vector2.zero;
        scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = content;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;

        // Area backgrounds with a title at the bottom of each.
        for (int i = 0; i < LevelAreas.All.Count; i++)
        {
            var area = LevelAreas.All[i];
            float bottom = i == 0 ? 0f : areaSpans[i].x, top = i == LevelAreas.All.Count - 1 ? height + 1200f : areaSpans[i + 1].x;
            var band = Block(content, "Area " + area.name, bottom, top, area.sky);
            Decorate(band, area, area.style, Mathf.Min(top, height) - bottom);
            Life(band, area.style, Mathf.Min(top, height) - bottom);
            if (i > 0) Ledge(content, area, bottom);
            onTop.Add(Piece(content, new Vector2(10f, bottom + 100f - 24f), new Vector2(770f, 134f), new Color(0f, 0f, 0f, 0.22f), false).transform);
            var banner = SealyUI.Box(content, "Banner", new Vector2(0f, bottom + 100f), new Vector2(760f, 130f), area.ground);
            Bottom(banner.rectTransform, bottom + 100f);
            var bannerSprite = SealyUITheme.Current != null ? SealyUITheme.Current.ButtonFor(BannerColours[Mathf.Min(i, BannerColours.Length - 1)]) : null;
            if (bannerSprite != null)
            {
                banner.sprite = bannerSprite;
                banner.type = Image.Type.Sliced;
                banner.pixelsPerUnitMultiplier = bannerSprite.rect.height / 130f;
                banner.color = Color.white;
            }
            SealyUI.Label(banner.transform, area.name, new Vector2(0f, 16f), 60f, Color.white, 740f);
            SealyUI.Label(banner.transform, area.subtitle.ToUpper(), new Vector2(0f, -38f), 32f, Color.white, 740f);
            onTop.Add(banner.transform);
        }

        // Dotted path between the bubbles.
        for (int level = 1; level < LevelInfo.Count; level++)
        {
            if (!positions.ContainsKey(level) || !positions.ContainsKey(level + 1)) continue;
            Vector2 a = positions[level], b = positions[level + 1];
            bool done = LevelProgress.IsUnlocked(level + 1);
            for (int d = 1; d < 6; d++)
                Solid(content, Vector2.Lerp(a, b, d / 6f), new Vector2(46f, 30f), done ? new Color(1f, 0.97f, 0.86f) : new Color(0.82f, 0.85f, 0.9f, 0.75f), true);
        }

        int highest = LevelProgress.HighestUnlocked;
        for (int level = 1; level <= LevelInfo.Count; level++)
            if (positions.ContainsKey(level)) Node(level, positions[level], highest);
        var layer = SealyUI.Rect(content, "OnTop", Vector2.zero, Vector2.zero);
        layer.anchorMin = Vector2.zero; layer.anchorMax = Vector2.one; layer.sizeDelta = Vector2.zero;
        foreach (var o in onTop) if (o != null) o.SetParent(layer, true);

        // Top bar.
        // Top: a soft fade instead of a hard black bar, so the map shows through. Stuck to the top edge on any screen.
        var navy = new Color(0.04f, 0.16f, 0.38f, 0.5f);
        var fade = SealyShapes.Picture(t, "TopFade", SealyShapes.Fade(navy, new Color(navy.r, navy.g, navy.b, 0f)), Vector2.zero, Vector2.zero, Color.white);
        fade.preserveAspect = false;
        fade.rectTransform.anchorMin = new Vector2(0f, 1f);
        fade.rectTransform.anchorMax = new Vector2(1f, 1f);
        fade.rectTransform.pivot = new Vector2(0.5f, 1f);
        fade.rectTransform.sizeDelta = new Vector2(0f, 260f);
        fade.rectTransform.anchoredPosition = Vector2.zero;
        var back = SealyUI.Button(t, "BACK", Vector2.zero, new Vector2(220f, 110f), new Color(0.95f, 0.45f, 0.35f), () =>
        {
            Close();
            var menu = FindFirstObjectByType<MainMenuManagerScript>();
            if (menu != null) menu.BackPlay();
        }, 40f);
        Top(back.transform, -400f);
        Top(SealyUI.Box(t, "CoinPill", Vector2.zero, new Vector2(290f, 84f), new Color(0.04f, 0.12f, 0.3f, 0.6f)).transform, -10f);
        coins = SealyUI.Label(t, "", Vector2.zero, 46f, new Color(1f, 0.86f, 0.3f), 200f);
        Top(coins.transform, 30f);
        if (SealyUITheme.Current != null) Top(SealyUI.Icon(t, SealyUITheme.Current.coin, Vector2.zero, 78f).transform, -120f);
        Top(SealyUI.Button(t, "SHOP", Vector2.zero, new Vector2(220f, 110f), new Color(0.33f, 0.78f, 0.36f), SealyShop.Open, 40f).transform, 400f);
        toast = SealyUI.Label(t, "", new Vector2(0f, -820f), 44f, Color.white);

        // Start scrolled to the newest open level.
        Canvas.ForceUpdateCanvases();
        if (positions.ContainsKey(highest))
        {
            float viewH = ((RectTransform)transform).rect.height;
            float target = positions[Mathf.Min(highest, LevelInfo.Count)].y - viewH * 0.45f;
            scroll.verticalNormalizedPosition = Mathf.Clamp01(target / Mathf.Max(1f, height - viewH));
        }
    }

    private static void Bottom(RectTransform rt, Vector2 at)
    {
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0f);
        rt.anchoredPosition = at;
    }

    private static void Top(Transform t, float x)
    {
        var rt = (RectTransform)t;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(x, -95f);
    }

    private static void Bottom(RectTransform rt, float y) { Bottom(rt, new Vector2(rt.anchoredPosition.x, y)); }

    private static RectTransform Block(RectTransform parent, string name, float bottom, float top, Color colour)
    {
        var img = SealyUI.Rect(parent, name, Vector2.zero, Vector2.zero).gameObject.AddComponent<Image>();
        img.sprite = Gradient;
        img.color = colour;
        img.raycastTarget = false;
        var rt = img.rectTransform;
        rt.anchorMin = new Vector2(0f, 0f);
        rt.anchorMax = new Vector2(1f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = new Vector2(0f, bottom);
        rt.sizeDelta = new Vector2(0f, top - bottom);
        return rt;
    }

    // Simple shapes so each place looks different: lily pads, a house and fence, fish and bubbles, icebergs and snow.
    private static void Decorate(RectTransform band, LevelAreas.Area area, int index, float height)
    {
        var rng = new System.Random(index * 97 + 5);
        System.Func<float> r = () => (float)rng.NextDouble();
        switch (index)
        {
            case 0:
                for (int i = 0; i < 9; i++) Bob(Shape(band, new Vector2(-480f + r() * 960f, 200f + r() * (height - 300f)), new Vector2(160f, 90f) * (0.7f + r() * 0.6f), Cosmetics.Hex("4FB07A")), 5f, 3f);
                for (int i = 0; i < 6; i++) Shape(band, new Vector2(-480f + r() * 960f, 200f + r() * (height - 300f)), new Vector2(36f, 36f), Cosmetics.Hex("FF9EC7"));
                break;
            case 1:
                Shape(band, new Vector2(-330f, height * 0.55f), new Vector2(300f, 230f), Cosmetics.Hex("F4E1C1"));
                Shape(band, new Vector2(-330f, height * 0.55f + 170f), new Vector2(360f, 110f), Cosmetics.Hex("C2554B"));
                Shape(band, new Vector2(-330f, height * 0.55f - 40f), new Vector2(80f, 150f), Cosmetics.Hex("8A5A3B"));
                for (int i = 0; i < 12; i++) Shape(band, new Vector2(-520f + i * 95f, 220f), new Vector2(40f, 120f), Cosmetics.Hex("FFF3DE"));
                for (int i = 0; i < 7; i++) Move(Shape(band, new Vector2(-460f + r() * 920f, 400f + r() * (height - 500f)), new Vector2(70f, 85f), Color.HSVToRGB(r(), 0.5f, 1f)), UIMotion.Kind.Rise, 25f + r() * 20f, 0f, height + 60f, 300f);
                break;
            case 2:
                for (int i = 0; i < 8; i++) Move(Shape(band, new Vector2(-480f + r() * 960f, 200f + r() * (height - 300f)), new Vector2(110f, 60f), Color.HSVToRGB(0.05f + r() * 0.15f, 0.7f, 1f)), UIMotion.Kind.Patrol, 50f + r() * 30f, 90f + r() * 60f, 0f, 0f);
                for (int i = 0; i < 26; i++) { float s = 16f + r() * 30f; Move(Shape(band, new Vector2(-500f + r() * 1000f, 150f + r() * (height - 200f)), new Vector2(s, s), new Color(1f, 1f, 1f, 0.45f)), UIMotion.Kind.Rise, 30f + r() * 50f, 0f, height, 60f); }
                break;
            case 3:
                for (int i = 0; i < 5; i++) Bob(Shape(band, new Vector2(-480f + r() * 960f, 250f + r() * (height - 400f)), new Vector2(240f, 150f) * (0.5f + r() * 0.5f), Cosmetics.Hex("B8DDF5")), 6f, 1f);
                for (int i = 0; i < 40; i++) { float s = 10f + r() * 16f; Move(Shape(band, new Vector2(-520f + r() * 1040f, r() * height), new Vector2(s, s), new Color(1f, 1f, 1f, 0.9f)), UIMotion.Kind.Fall, 30f + r() * 40f, 0f, height, 0f); }
                break;
        }
    }

    // Big shapes become raised 3D blocks (shadow, darker side, top, shine); small ones are soft sparkles.
    private static RectTransform Shape(RectTransform parent, Vector2 at, Vector2 size, Color colour)
    {
        if (size.x >= 40f && size.y >= 40f) return Solid(parent, at, size, Color.Lerp(colour, Color.white, 0.12f), size.y < size.x * 0.8f);
        colour.a *= 0.6f;
        return Piece(parent, at, size, colour, true).rectTransform;
    }

    private static RectTransform Bob(RectTransform rt, float height, float tilt)
    {
        if (rt == null) return null;
        var bob = rt.gameObject.AddComponent<UIBob>();
        bob.height = height;
        bob.tilt = tilt;
        bob.speed = 1.2f + Random.value * 0.8f;
        return rt;
    }

    private static RectTransform Move(RectTransform rt, UIMotion.Kind kind, float speed, float range, float top, float bottom)
    {
        if (rt == null) return null;
        var m = rt.gameObject.AddComponent<UIMotion>();
        m.kind = kind; m.speed = speed; m.range = range; m.top = top; m.bottom = bottom;
        return rt;
    }

    /// <summary>Game characters and props on the map: penguins on patrol, Tuf's shrimp, crates, stars, ripples.</summary>
    private static void Life(RectTransform band, int index, float height)
    {
        var theme = SealyUITheme.Current;
        if (theme == null) return;
        var rng = new System.Random(index * 31 + 7);
        System.Func<float> r = () => (float)rng.NextDouble();
        System.Func<Sprite, Vector2, float, RectTransform> pic = (sprite, at, size) =>
        {
            if (sprite == null) return null;
            var img = SealyShapes.Picture(band, sprite.name, sprite, Vector2.zero, new Vector2(size, size), Color.white);
            img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            img.rectTransform.anchoredPosition = at;
            return img.rectTransform;
        };
        System.Func<float, float> edge = (y) => (r() < 0.5f ? -1f : 1f) * (380f + r() * 60f);

        // Twinkling stars to collect, like in the levels.
        for (int i = 0; i < 4; i++)
        {
            var star = pic(theme.star, new Vector2(edge(0f), 260f + r() * (height - 420f)), 64f);
            if (star != null) { var b = star.gameObject.AddComponent<UIBob>(); b.height = 10f; b.tilt = 12f; b.pulse = 0.15f; b.speed = 2f + r(); }
        }
        // Water rings on the pond and in the aquarium.
        if (index == 0 || index == 2)
            for (int i = 0; i < 6; i++)
            {
                var ring = SealyShapes.Picture(band, "Ripple", SealyShapes.Ring, Vector2.zero, new Vector2(150f, 70f), new Color(1f, 1f, 1f, 0.7f));
                ring.rectTransform.anchorMin = ring.rectTransform.anchorMax = new Vector2(0.5f, 0f);
                ring.rectTransform.anchoredPosition = new Vector2(-460f + r() * 920f, 200f + r() * (height - 300f));
                var m = ring.gameObject.AddComponent<UIMotion>(); m.kind = UIMotion.Kind.Ripple; m.duration = 2.2f + r() * 1.5f;
            }

        switch (index)
        {
            case 0: // pond: Tuf's shrimp swimming about
                for (int i = 0; i < 3; i++) Move(pic(theme.shrimp, new Vector2(edge(0f), 300f + r() * (height - 450f)), 90f), UIMotion.Kind.Patrol, 45f, 80f, 0f, 0f);
                break;
            case 1: // outside the house: a penguin guard and crates
                Move(pic(theme.penguin, new Vector2(380f, 330f), 140f), UIMotion.Kind.Patrol, 40f, 70f, 0f, 0f);
                for (int i = 0; i < 3; i++) Bob(pic(theme.crate, new Vector2(edge(0f), 380f + r() * (height - 560f)), 90f), 8f, 6f);
                break;
            case 2: // aquarium: penguins on patrol and shrimp
                for (int i = 0; i < 3; i++) Move(pic(i % 2 == 0 ? theme.penguin : theme.penguin2, new Vector2(edge(0f), 280f + i * (height - 450f) / 3f), 130f), UIMotion.Kind.Patrol, 40f, 70f, 0f, 0f);
                for (int i = 0; i < 2; i++) Move(pic(theme.shrimp, new Vector2(edge(0f), 400f + r() * (height - 550f)), 80f), UIMotion.Kind.Patrol, 55f, 90f, 0f, 0f);
                break;
            case 3: // Antarctica: penguin army and a big boss penguin near the top
                for (int i = 0; i < 2; i++) Move(pic(theme.penguin2, new Vector2(edge(0f), 300f + i * (height - 500f) / 2f), 130f), UIMotion.Kind.Patrol, 40f, 60f, 0f, 0f);
                Bob(pic(theme.penguin, new Vector2(330f, height - 260f), 230f), 10f, 4f);
                break;
        }
    }

    /// <summary>A raised cartoon block: drop shadow, darker underside, top face and a shine spot.</summary>
    private static RectTransform Solid(RectTransform parent, Vector2 at, Vector2 size, Color colour, bool circle)
    {
        // All the layers share one holder so the block can bob or move as one.
        var box = SealyUI.Rect(parent, "Solid", Vector2.zero, Vector2.zero);
        box.anchorMin = box.anchorMax = new Vector2(0.5f, 0f);
        box.anchoredPosition = at;
        float depth = Mathf.Clamp(size.y * 0.18f, 6f, 26f);
        Piece(box, new Vector2(size.x * 0.06f, -depth - 8f), size * 1.03f, new Color(0f, 0f, 0f, 0.2f * colour.a), circle);
        Piece(box, new Vector2(0f, -depth), size, Shade(colour, 0.68f), circle);
        Piece(box, Vector2.zero, size, colour, circle);
        Piece(box, new Vector2(-size.x * 0.2f, size.y * 0.2f), new Vector2(size.x * 0.3f, size.y * 0.24f), new Color(1f, 1f, 1f, 0.45f * colour.a), true);
        return box;
    }

    private static Image Piece(RectTransform parent, Vector2 at, Vector2 size, Color colour, bool circle)
    {
        var img = SealyUI.Box(parent, "Deco", Vector2.zero, size, colour);
        if (circle) { img.sprite = Circle; img.type = Image.Type.Simple; }
        img.raycastTarget = false;
        img.rectTransform.anchorMin = img.rectTransform.anchorMax = new Vector2(0.5f, 0f);
        img.rectTransform.anchoredPosition = at;
        return img;
    }

    private static Color Shade(Color c, float k) { return new Color(c.r * k, c.g * k, c.b * k, c.a); }

    /// <summary>Scalloped cliff edge so each area looks like a raised plateau above the one before.</summary>
    private static void Ledge(RectTransform parent, LevelAreas.Area area, float y)
    {
        for (float x = -600f; x <= 600f; x += 110f) Piece(parent, new Vector2(x, y - 34f), new Vector2(150f, 90f), new Color(0f, 0f, 0f, 0.14f), true);
        for (float x = -600f; x <= 600f; x += 110f) Piece(parent, new Vector2(x, y - 14f), new Vector2(150f, 90f), Shade(area.sky, 0.72f), true);
        for (float x = -600f; x <= 600f; x += 110f) Piece(parent, new Vector2(x, y + 6f), new Vector2(150f, 90f), Shade(area.sky, 0.93f), true);
    }

    private static Sprite circle, gradient;

    private static Sprite Circle
    {
        get
        {
            if (circle != null) return circle;
            const int n = 128;
            var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
            float r = n * 0.5f - 1f;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Mathf.Sqrt((x - r) * (x - r) + (y - r) * (y - r));
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(r - d + 0.5f)));
                }
            tex.Apply();
            circle = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), 100f);
            return circle;
        }
    }

    // Lighter at the top, darker at the bottom, so each area has depth instead of one flat colour.
    private static Sprite Gradient
    {
        get
        {
            if (gradient != null) return gradient;
            var tex = new Texture2D(2, 64, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            for (int y = 0; y < 64; y++)
            {
                float v = Mathf.Lerp(0.8f, 1f, y / 63f);
                tex.SetPixel(0, y, new Color(v, v, v, 1f)); tex.SetPixel(1, y, new Color(v, v, v, 1f));
            }
            tex.Apply();
            gradient = Sprite.Create(tex, new Rect(0, 0, 2, 64), new Vector2(0.5f, 0.5f), 100f);
            return gradient;
        }
    }

    private void Node(int level, Vector2 at, int highest)
    {
        bool unlocked = LevelProgress.IsUnlocked(level);
        bool boss = LevelInfo.IsBoss(level);
        bool isCurrent = level == Mathf.Min(highest, LevelInfo.Count);
        Color c = !unlocked ? new Color(0.55f, 0.58f, 0.65f) : boss ? new Color(0.92f, 0.3f, 0.3f) : isCurrent ? new Color(1f, 0.62f, 0.2f) : new Color(0.3f, 0.7f, 0.95f);
        int lvl = level;
        var theme = SealyUITheme.Current;
        bool lockPic = !unlocked && theme != null && theme.lockIcon != null;
        // 3D stand under the bubble: a soft ground shadow and a darker base so it looks like a raised button.
        Piece(content, at + new Vector2(8f, -70f), new Vector2(180f, 60f), new Color(0f, 0f, 0f, 0.25f), true);
        Piece(content, at + new Vector2(0f, -18f), new Vector2(146f, 146f), Shade(c, 0.55f), true);
        var b = SealyUI.Button(content, unlocked ? level.ToString() : lockPic ? "" : "?", Vector2.zero, new Vector2(150f, 150f), c, () => OnNode(lvl), 64f, true);
        var rt = (RectTransform)b.transform;
        Bottom(rt, at);
        if (lockPic) SealyUI.Icon(rt, theme.lockIcon, new Vector2(0f, 4f), 80f);
        if (boss)
        {
            var tag = SealyUI.Box(rt, "BossTag", new Vector2(0f, -98f), new Vector2(110f, 46f), new Color(0.75f, 0.12f, 0.15f, 0.95f));
            SealyUI.Label(tag.transform, "BOSS", Vector2.zero, 28f, new Color(1f, 0.9f, 0.4f), 110f);
            onTop.Add(tag.transform);
        }
        // Level name on a dark pill so it reads on light snow and ice too.
        var title = LevelInfo.TitleOf(level);
        var pill = SealyUI.Box(rt, "TitlePill", new Vector2(at.x > 0 ? -250f : 250f, 0f), new Vector2(Mathf.Min(320f, 40f + title.Length * 19f), title.Length > 15 ? 96f : 58f), new Color(0.04f, 0.12f, 0.3f, 0.6f));
        SealyUI.Label(pill.transform, title, Vector2.zero, 34f, Color.white, 300f);
        onTop.Add(pill.transform);
        if (isCurrent)
        {
            current = rt;
            var marker = SealyUI.Rect(rt, "Sealy", new Vector2(at.x > 0 ? 130f : -130f, 40f), new Vector2(120f, 120f)).gameObject.AddComponent<Image>();
            var config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
            if (config != null) marker.sprite = config.sealy;
            if (!Seals.Is(Seals.Kind.Sealy)) marker.sprite = Seals.Picture(Seals.Current);
            marker.color = Cosmetics.ColourNow(Cosmetics.Equipped(Cosmetics.Kind.Sealy));
            marker.preserveAspect = true;
            marker.raycastTarget = false;
            marker.gameObject.AddComponent<UIBob>();
            SeasonEvent.WearHat(marker.rectTransform, Cosmetics.Equipped(Cosmetics.Kind.Sealy));
        }
    }

    private void OnNode(int level)
    {
        if (LevelProgress.IsUnlocked(level))
        {
            // Choose a seal first. The very first levels start at once while there is only Sealy.
            if (level <= 2 && !Seals.IsUnlocked(Seals.Kind.Secelia)) SceneManager.LoadScene(LevelProgress.SceneNameFor(level));
            else SealScreen.Open(LevelProgress.SceneNameFor(level), "LEVEL " + level + ": " + LevelInfo.TitleOf(level));
            return;
        }
        if (level == LevelProgress.HighestUnlocked + 1) AskAdUnlock(level);
        else { GameAudio.Play("ui_locked", 0.8f, 0f); Toast("FINISH LEVEL " + LevelProgress.HighestUnlocked + " FIRST"); }
    }

    private void AskAdUnlock(int level)
    {
        if (popup != null) Destroy(popup);
        var p = SealyUI.Panel(transform, "Popup", Vector2.zero, new Vector2(820f, 640f), new Color(0.1f, 0.16f, 0.3f, 0.98f));
        p.raycastTarget = true;
        popup = p.gameObject;
        SealyUI.Label(p.transform, "LEVEL " + level, new Vector2(0f, 190f), 70f, new Color(1f, 0.86f, 0.3f), 760f);
        SealyUI.Label(p.transform, "Watch an ad to open it now?", new Vector2(0f, 70f), 40f, Color.white, 760f);
        SealyUI.Button(p.transform, "WATCH AD", new Vector2(0f, -70f), new Vector2(460f, 120f), new Color(0.6f, 0.42f, 0.95f), () =>
        {
            Destroy(popup);
            SealyAds.ShowRewarded("unlock_level_" + level, () =>
            {
                LevelProgress.SetHighestUnlocked(level);
                GameAudio.Play("unlock", 1f, 0f);
                // Rebuild the map so the new bubble shows as open.
                Destroy(gameObject);
                open = null;
                Open();
            });
        }, 44f);
        SealyUI.Button(p.transform, "NOT NOW", new Vector2(0f, -210f), new Vector2(360f, 100f), new Color(0.55f, 0.58f, 0.65f), () => Destroy(popup), 36f);
    }

    private void Toast(string text)
    {
        toast.text = text;
        toastTime = 2f;
    }

    private void Update()
    {
        if (coins != null) coins.text = PlayerSave.Coins.ToString();
        if (toastTime > 0f) { toastTime -= Time.unscaledDeltaTime; toast.alpha = Mathf.Clamp01(toastTime * 2f); }
        if (current != null) current.localScale = Vector3.one * (1f + 0.06f * Mathf.Sin(Time.unscaledTime * 4f));
        if (Input.GetKeyDown(KeyCode.Escape) && !SealyShop.IsOpen && !SealScreen.IsOpen) Close();
    }
}
