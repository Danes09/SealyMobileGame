using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Christmas event, on from 1 December to 6 January (by the phone's date):
/// a free Santa Sealy (kept for good), Christmas skins in the shop, snow in every level,
/// a festive main menu (snow, fairy lights, MERRY CHRISTMAS banner) and Jingle Bells on the menu and map.
/// </summary>
public static class SeasonEvent
{
    /// <summary>True from 1 December to 6 January (the shop sells Christmas items then).</summary>
    public static bool InSeason
    {
        get
        {
            var now = System.DateTime.Now;
            return now.Month == 12 || (now.Month == 1 && now.Day <= 6);
        }
    }

    /// <summary>The player's CHRISTMAS switch in Settings (on by default): snow, lights, banner and music.</summary>
    public static bool Enabled
    {
        get { return PlayerPrefs.GetInt("sealy.xmas.on", 1) == 1; }
        set { PlayerPrefs.SetInt("sealy.xmas.on", value ? 1 : 0); PlayerPrefs.Save(); }
    }

    /// <summary>Show the Christmas look: in season and switched on.</summary>
    public static bool IsChristmas { get { return InSeason && Enabled; } }

    public static bool Active(string season)
    {
        return season == "xmas" && InSeason;
    }

    private static Sprite hat, flake;
    private static Material snowMaterial;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        if (!InSeason) return;
        // The Santa Sealy gift is kept after the event ends.
        var santa = Cosmetics.Find("sealy_santa");
        if (santa != null && PlayerPrefs.GetInt("sealy.own." + santa.id, 0) == 0)
        {
            Cosmetics.Give(santa);
            if (!PlayerPrefs.HasKey("sealy.equip." + Cosmetics.Kind.Sealy)) Cosmetics.Equip(santa);
        }
        SceneManager.sceneLoaded += (scene, mode) => OnScene(scene);
        OnScene(SceneManager.GetActiveScene());
    }

    private static void OnScene(Scene scene)
    {
        if (IsChristmas && LevelLook.LevelOf(scene) > 0) LevelSnow();
    }

    /// <summary>Adds a CHRISTMAS on/off row under VIBRATE in a settings card (copied from the VIBRATE row).</summary>
    public static void AddSettingsRow()
    {
        if (!InSeason) return;
        AudioToggle vib = null, sound = null;
        foreach (var t in Object.FindObjectsByType<AudioToggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.kind == AudioToggle.Kind.Vibration && t.transform.parent.Find("VibrateRowLabel") != null) vib = t;
            if (t.kind == AudioToggle.Kind.Christmas) return;
        }
        if (vib == null) return;
        var card = (RectTransform)vib.transform.parent;
        foreach (var t in card.GetComponentsInChildren<AudioToggle>(true)) if (t.kind == AudioToggle.Kind.Sound) sound = t;
        if (sound == null) return;
        float step = vib.transform.position.y - sound.transform.position.y;
        float stepLocal = ((RectTransform)vib.transform).anchoredPosition.y - ((RectTransform)sound.transform).anchoredPosition.y;
        float rowY = vib.transform.position.y;

        // Everything under the VIBRATE row moves down one row, and the card grows to fit.
        var kids = new System.Collections.Generic.List<Transform>();
        foreach (Transform c in card) kids.Add(c);
        var keep = new System.Collections.Generic.Dictionary<Transform, Vector3>();
        foreach (var c in kids) keep[c] = c.position.y < rowY - Mathf.Abs(step) * 0.4f ? c.position + new Vector3(0f, step, 0f) : c.position;
        card.sizeDelta += new Vector2(0f, Mathf.Abs(stepLocal));
        card.anchoredPosition += new Vector2(0f, -Mathf.Abs(stepLocal) * (1f - card.pivot.y));
        foreach (var c in kids) c.position = keep[c];

        foreach (var c in kids)
        {
            if (c != vib.transform && c.name != "VibrateRowLabel" && c.name != "VibrateRowIcon") continue;
            var copy = Object.Instantiate(c.gameObject, card);
            copy.transform.position = c.position + new Vector3(0f, step, 0f);
            var toggle = copy.GetComponent<AudioToggle>();
            if (toggle != null) { toggle.kind = AudioToggle.Kind.Christmas; copy.name = "ChristmasToggle"; copy.SetActive(false); copy.SetActive(true); continue; }
            var text = copy.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (text != null) { text.text = "CHRISTMAS"; copy.name = "ChristmasRowLabel"; continue; }
            copy.name = "ChristmasRowIcon";
            var img = copy.GetComponentInChildren<Image>(true);
            if (img != null)
            {
                img.sprite = Hat; img.color = new Color(0.9f, 0.22f, 0.23f); img.preserveAspect = true;
                var trim = SealyShapes.Picture(img.transform, "Trim", HatTrim, Vector2.zero, Vector2.zero, Color.white);
                trim.preserveAspect = true;
                trim.rectTransform.anchorMin = Vector2.zero; trim.rectTransform.anchorMax = Vector2.one;
                trim.rectTransform.offsetMin = Vector2.zero; trim.rectTransform.offsetMax = Vector2.zero;
            }
        }
    }

    // ------------------------------------------------------------------ Christmas hat

    private static Sprite hatTrim;

    /// <summary>The hat's cone (white, so it takes the item's colour) and its white trim and pom-pom, drawn once in code.</summary>
    public static Sprite Hat { get { if (hat == null) MakeHat(); return hat; } }
    public static Sprite HatTrim { get { if (hatTrim == null) MakeHat(); return hatTrim; } }

    private static void MakeHat()
    {
        const int n = 128;
        var cone = new Texture2D(n, n, TextureFormat.RGBA32, false);
        var trim = new Texture2D(n, n, TextureFormat.RGBA32, false);
        Vector2 a = new Vector2(18f, 38f), b = new Vector2(110f, 38f), tip = new Vector2(104f, 112f);
        Color outline = new Color(0.12f, 0.08f, 0.1f, 1f);
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                var p = new Vector2(x, y);
                Color c = Color.clear;
                if (InTri(p, a, b, tip, 4f)) c = outline;
                if (InTri(p, a, b, tip, 0f)) c = Color.Lerp(Color.white, new Color(0.72f, 0.72f, 0.72f, 1f), Mathf.Clamp01((x - 18f) / 110f));
                cone.SetPixel(x, y, c);

                c = Color.clear;
                bool pom = Vector2.Distance(p, tip) < 15f, pomO = Vector2.Distance(p, tip) < 19f;
                bool band = x > 10 && x < 118 && y > 22 && y < 50, bandO = x > 6 && x < 122 && y > 18 && y < 54;
                if (pomO || bandO) c = outline;
                if (band) c = y < 30 ? new Color(0.86f, 0.88f, 0.92f, 1f) : Color.white;
                if (pom) c = Vector2.Distance(p, tip + new Vector2(4f, -4f)) > 10f ? new Color(0.86f, 0.88f, 0.92f, 1f) : Color.white;
                trim.SetPixel(x, y, c);
            }
        cone.Apply(); trim.Apply();
        hat = Sprite.Create(cone, new Rect(0, 0, n, n), new Vector2(0.5f, 0.3f), 100f);
        hatTrim = Sprite.Create(trim, new Rect(0, 0, n, n), new Vector2(0.5f, 0.3f), 100f);
    }

    // The cone is white and gets its colour from a second, coloured copy layered under the white parts.
    private static bool InTri(Vector2 p, Vector2 a, Vector2 b, Vector2 c, float grow)
    {
        Vector2 m = (a + b + c) / 3f;
        a += (a - m).normalized * grow; b += (b - m).normalized * grow; c += (c - m).normalized * grow;
        float d1 = Cross(p, a, b), d2 = Cross(p, b, c), d3 = Cross(p, c, a);
        bool neg = d1 < 0 || d2 < 0 || d3 < 0, pos = d1 > 0 || d2 > 0 || d3 > 0;
        return !(neg && pos);
    }

    private static float Cross(Vector2 p, Vector2 a, Vector2 b) { return (p.x - b.x) * (a.y - b.y) - (a.x - b.x) * (p.y - b.y); }

    /// <summary>
    /// Puts the hat of a Sealy item on a sprite of Sealy (in a level). The hat sits on the head:
    /// near the top of the picture, a little to the right, tilted.
    /// </summary>
    public static void WearHat(SpriteRenderer sealy, Cosmetics.Item item, bool isHead = false)
    {
        if (sealy == null) return;
        var old = sealy.transform.Find("ChristmasHat");
        if (item == null || !item.hat) { if (old != null) { old.name = "OldHat"; Object.Destroy(old.gameObject); } return; }
        var go = old != null ? old.gameObject : new GameObject("ChristmasHat");
        go.transform.SetParent(sealy.transform, false);
        var sr = go.GetComponent<SpriteRenderer>();
        if (sr == null) sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = Hat;
        sr.color = item.hatColour;
        sr.sortingLayerID = sealy.sortingLayerID;
        sr.sortingOrder = sealy.sortingOrder + 1;
        var b = sealy.sprite != null ? sealy.sprite.bounds : new Bounds(Vector3.zero, Vector3.one);
        // On a head part (rigged Sealy) the hat covers most of the head; on a whole-body picture it is smaller.
        float width = b.size.x * (isHead ? 0.8f : 0.42f);
        go.transform.localScale = Vector3.one * (width / 1.28f);
        go.transform.localPosition = isHead
            ? new Vector3(b.center.x, b.center.y + b.size.y * 0.3f, 0f)
            : new Vector3(b.center.x + b.size.x * 0.04f, b.center.y + b.size.y * 0.36f, 0f);
        go.transform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        var trimT = go.transform.Find("Trim");
        var trimGo = trimT != null ? trimT.gameObject : new GameObject("Trim");
        trimGo.transform.SetParent(go.transform, false);
        var tr = trimGo.GetComponent<SpriteRenderer>();
        if (tr == null) tr = trimGo.AddComponent<SpriteRenderer>();
        tr.sprite = HatTrim;
        tr.sortingLayerID = sr.sortingLayerID;
        tr.sortingOrder = sr.sortingOrder + 1;
    }

    /// <summary>Same hat for a UI picture of Sealy (menu, world map marker).</summary>
    public static void WearHat(RectTransform sealy, Cosmetics.Item item)
    {
        if (sealy == null) return;
        var old = sealy.Find("ChristmasHat");
        if (old != null) Object.Destroy(old.gameObject);
        if (item == null || !item.hat) return;
        float w = sealy.rect.width;
        var img = SealyShapes.Picture(sealy, "ChristmasHat", Hat, new Vector2(w * 0.04f, w * 0.36f), new Vector2(w * 0.42f, w * 0.42f), item.hatColour);
        img.rectTransform.pivot = new Vector2(0.5f, 0.3f);
        img.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -12f);
        var trim = SealyShapes.Picture(img.transform, "Trim", HatTrim, Vector2.zero, img.rectTransform.sizeDelta, Color.white);
        trim.rectTransform.anchorMin = Vector2.zero; trim.rectTransform.anchorMax = Vector2.one;
        trim.rectTransform.offsetMin = Vector2.zero; trim.rectTransform.offsetMax = Vector2.zero;
    }

    // ------------------------------------------------------------------ snow

    private static Sprite Flake
    {
        get { return flake != null ? flake : (flake = SealyShapes.Circle); }
    }

    /// <summary>Gentle snow in front of the level, following the camera.</summary>
    private static void LevelSnow()
    {
        var cam = Camera.main;
        if (cam == null || cam.transform.Find("XmasSnow") != null) return;
        var go = new GameObject("XmasSnow");
        go.transform.SetParent(cam.transform, false);
        go.transform.localPosition = new Vector3(0f, cam.orthographicSize + 0.5f, 10f);
        var ps = go.AddComponent<ParticleSystem>();
        ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = ps.main;
        main.loop = true;
        main.prewarm = true;
        main.startLifetime = 14f;
        main.startSpeed = 0f;
        main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.15f);
        main.startColor = new Color(1f, 1f, 1f, 0.85f);
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = 250;

        var emission = ps.emission;
        emission.rateOverTime = 14f;

        var shape = ps.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(cam.orthographicSize * cam.aspect * 2.4f, 0.1f, 0.1f);

        var vel = ps.velocityOverLifetime;
        vel.enabled = true;
        vel.space = ParticleSystemSimulationSpace.World;
        vel.x = new ParticleSystem.MinMaxCurve(-0.25f, 0.25f);
        vel.y = new ParticleSystem.MinMaxCurve(-1.3f, -0.7f);
        vel.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        if (snowMaterial == null)
        {
            var baseMat = Resources.Load<Material>("SealyTrail");
            snowMaterial = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default"));
            snowMaterial.mainTexture = Flake.texture;
        }
        renderer.sharedMaterial = snowMaterial;
        renderer.sortingOrder = 35;
        ps.Play();
    }

    // ------------------------------------------------------------------ menu

    /// <summary>Snow, fairy lights and a MERRY CHRISTMAS banner on the main menu.</summary>
    public static void DecorateMenu(RectTransform world, Transform home)
    {
        if (!IsChristmas || world == null) return;
        for (int i = 0; i < 40; i++)
        {
            float s = 8f + Random.value * 14f;
            var f = SealyShapes.Picture(world, "Snow", Flake, new Vector2(-540f + Random.value * 1080f, -960f + Random.value * 1920f), new Vector2(s, s), new Color(1f, 1f, 1f, 0.9f));
            var m = f.gameObject.AddComponent<UIMotion>();
            m.kind = UIMotion.Kind.Fall; m.speed = 40f + Random.value * 50f; m.top = 1000f; m.bottom = -1000f;
        }

        // Fairy lights hanging across the top in a curve.
        Color[] bulbs = { Cosmetics.Hex("FF4D4D"), Cosmetics.Hex("FFD166"), Cosmetics.Hex("2DC653"), Cosmetics.Hex("4DA3FF") };
        for (int i = 0; i < 13; i++)
        {
            float x = -540f + i * 90f;
            float y = 945f - Mathf.Sin(i / 12f * Mathf.PI) * 55f;
            var wire = SealyShapes.Picture(world, "Wire", SealyShapes.Circle, new Vector2(x, y + 14f), new Vector2(10f, 10f), new Color(0.1f, 0.3f, 0.15f, 0.9f));
            var bulb = SealyShapes.Picture(world, "Bulb", SealyShapes.Circle, new Vector2(x, y), new Vector2(30f, 40f), bulbs[i % bulbs.Length]);
            bulb.preserveAspect = false;
            var bob = bulb.gameObject.AddComponent<UIBob>();
            bob.height = 0f; bob.pulse = 0.25f; bob.speed = 3f + (i % 3);
        }

        if (home != null)
        {
            var theme = SealyUITheme.Current;
            var flag = SealyShapes.Picture(home, "XmasBanner", theme != null ? theme.headline : null, new Vector2(0f, 835f), new Vector2(500f, 140f), new Color(1f, 0.55f, 0.55f));
            flag.preserveAspect = true;
            var label = SealyUI.Label(flag.transform, "MERRY CHRISTMAS!", new Vector2(0f, 8f), 40f, Color.white, 520f);
            var bob = flag.gameObject.AddComponent<UIBob>();
            bob.height = 6f; bob.tilt = 2f; bob.speed = 1.3f;
            flag.transform.SetSiblingIndex(home.childCount - 1);
            label.raycastTarget = false;
        }
    }
}
