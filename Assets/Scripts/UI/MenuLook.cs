using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Dresses the main menu as a living scene: bright sky, drifting clouds, Sealy floating in moving water,
/// bubbles, a bouncing ball, a penguin on an ice floe and a floating crate. The logo and Sealy bob, and
/// the PLAY button sends out rings. Built in code when MainMenuScene loads, on top of the scene's own UI.
/// </summary>
public static class MenuLook
{
    private const float WaterLine = 40f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Apply(scene);
        Apply(SceneManager.GetActiveScene());
    }

    private static void Apply(Scene scene)
    {
        if (scene.name != "MainMenuScene") return;
        var menu = GameObject.Find("Canvas/SealyMenu");
        var home = GameObject.Find("Canvas/SealyMenu/Safe/Home");
        if (menu == null || home == null || menu.transform.Find("MenuWorld") != null) return;
        var theme = SealyUITheme.Current;

        // Bright sky instead of the dark brick wall.
        var bg = GameObject.Find("Canvas/MainMenuPanel/BG");
        if (bg != null && bg.GetComponent<Image>() != null)
        {
            var img = bg.GetComponent<Image>();
            img.sprite = SealyShapes.Fade(Cosmetics.Hex("9BE5FF"), Cosmetics.Hex("62C9F4"));
            img.type = Image.Type.Simple;
            img.preserveAspect = false;
            img.color = Color.white;
        }
        var shade = menu.transform.Find("Shade");
        if (shade != null && shade.GetComponent<Image>() != null) shade.GetComponent<Image>().color = Color.clear;

        // Everything behind the buttons lives in one full-screen holder.
        var world = Stretch(new GameObject("MenuWorld", typeof(RectTransform)).GetComponent<RectTransform>(), menu.transform);
        world.SetSiblingIndex(shade != null ? shade.GetSiblingIndex() + 1 : 0);

        var glow = SealyShapes.Picture(world, "Glow", SealyShapes.Circle, new Vector2(0f, 620f), new Vector2(1100f, 1100f), new Color(1f, 1f, 0.9f, 0.25f));
        Bob(glow.rectTransform, 0f, 0f, 0.05f, 0.8f);

        for (int i = 0; i < 4; i++) Cloud(world, new Vector2(-1100f + i * 550f, 720f + (i % 2) * 170f), 0.8f + 0.25f * (i % 3));

        // Water: the back of the sea, then a moving wave line.
        var sea = SealyShapes.Picture(world, "Sea", SealyShapes.Fade(Cosmetics.Hex("4FC8F5"), Cosmetics.Hex("1C76D2")), Vector2.zero, Vector2.zero, Color.white);
        sea.preserveAspect = false;
        sea.rectTransform.anchorMin = Vector2.zero;
        sea.rectTransform.anchorMax = new Vector2(1f, 0.5f);
        sea.rectTransform.offsetMin = Vector2.zero;
        sea.rectTransform.offsetMax = new Vector2(0f, WaterLine);
        Waves(world, WaterLine - 6f, Cosmetics.Hex("3AAEE8"), -18f);
        Waves(world, WaterLine + 6f, Cosmetics.Hex("7ED9FA"), 26f);

        // Things in and on the water.
        if (theme != null && theme.crate != null)
            Bob(SealyShapes.Picture(world, "Crate", theme.crate, new Vector2(-390f, WaterLine + 40f), new Vector2(120f, 120f), Color.white).rectTransform, 10f, 8f, 0f, 1.3f);
        var floe = SealyShapes.Picture(world, "IceFloe", SealyShapes.Circle, new Vector2(400f, WaterLine + 10f), new Vector2(280f, 80f), Cosmetics.Hex("EAF7FF"));
        floe.preserveAspect = false;
        Bob(floe.rectTransform, 6f, 2f, 0f, 1.1f);
        if (theme != null && theme.penguin2 != null)
            Patrol(SealyShapes.Picture(world, "Penguin", theme.penguin2, new Vector2(400f, WaterLine + 95f), new Vector2(150f, 150f), Color.white).rectTransform, 30f, 50f);
        var ball = SealyShapes.Picture(world, "Ball", Cosmetics.BallSprite(Cosmetics.Equipped(Cosmetics.Kind.Ball), 100f), new Vector2(-250f, 330f), new Vector2(110f, 110f), Color.white);
        Bob(ball.rectTransform, 50f, 20f, 0f, 2.4f);
        if (theme != null && theme.shrimp != null)
            Patrol(SealyShapes.Picture(world, "Shrimp", theme.shrimp, new Vector2(-300f, -820f), new Vector2(100f, 100f), Color.white).rectTransform, 50f, 140f);
        for (int i = 0; i < 16; i++)
        {
            float s = 14f + Random.value * 26f;
            var bubble = SealyShapes.Picture(world, "Bubble", SealyShapes.Circle, new Vector2(-500f + Random.value * 1000f, -1000f + Random.value * 1000f), new Vector2(s, s), new Color(1f, 1f, 1f, 0.45f));
            var m = bubble.gameObject.AddComponent<UIMotion>();
            m.kind = UIMotion.Kind.Rise; m.speed = 50f + Random.value * 80f; m.top = WaterLine - 10f; m.bottom = -1050f;
        }

        // In front of Sealy (but behind the buttons): see-through water so Sealy floats half under it.
        var sealy = home.transform.Find("Sealy");
        if (sealy != null)
        {
            // A little smaller and lower, so a hat has room under the logo.
            var body = (RectTransform)sealy;
            float shorter = body.rect.height * 0.15f;
            body.sizeDelta -= body.rect.size * 0.15f;
            body.anchoredPosition -= new Vector2(0f, shorter * 0.5f);
            Bob(body, 12f, 3f, 0f, 1.4f);
            sealy.gameObject.AddComponent<WornLook>();
            var front = Stretch(new GameObject("FrontWater", typeof(RectTransform)).GetComponent<RectTransform>(), home.transform);
            front.SetSiblingIndex(sealy.GetSiblingIndex() + 1);
            var water = SealyShapes.Picture(front, "Water", SealyShapes.Fade(new Color(0.3f, 0.78f, 0.98f, 0.55f), new Color(0.12f, 0.45f, 0.85f, 0.2f)), Vector2.zero, Vector2.zero, Color.white);
            water.preserveAspect = false;
            water.rectTransform.anchorMin = Vector2.zero;
            water.rectTransform.anchorMax = new Vector2(1f, 0.5f);
            water.rectTransform.offsetMin = Vector2.zero;
            water.rectTransform.offsetMax = new Vector2(0f, WaterLine - 20f);
            Waves(front, WaterLine - 14f, new Color(0.85f, 0.97f, 1f, 0.85f), 34f, 0.45f);
        }

        var logo = home.transform.Find("Logo");
        if (logo != null) Bob((RectTransform)logo, 8f, 1.5f, 0.02f, 1f);

        // Rings from PLAY so the eye goes there first.
        var play = home.transform.Find("Play") as RectTransform;
        if (play != null)
        {
            var ring = SealyShapes.Picture(home.transform, "PlayRing", SealyShapes.Circle, play.anchoredPosition, play.sizeDelta * 1.05f, new Color(1f, 1f, 1f, 0.35f));
            ring.preserveAspect = false;
            ring.rectTransform.anchorMin = play.anchorMin; ring.rectTransform.anchorMax = play.anchorMax;
            ring.rectTransform.anchoredPosition = play.anchoredPosition;
            ring.transform.SetSiblingIndex(play.GetSiblingIndex());
            var m = ring.gameObject.AddComponent<UIMotion>();
            m.kind = UIMotion.Kind.Ripple; m.duration = 1.6f;
        }

        SeasonEvent.DecorateMenu(world, home.transform);
        SurvivalButton(home.transform);
        SeasonEvent.AddSettingsRow();
        SettingsRows.AddJoystick();
        AddSlowAimRow();
        VersionLabel(home.transform);

        // ARMOURY opens the power-up shop (replaces the old empty panel).
        var armouryButton = home.transform.Find("Armoury");
        var ab = armouryButton != null ? armouryButton.GetComponent<UnityEngine.UI.Button>() : null;
        if (ab != null)
        {
            ab.onClick = new UnityEngine.UI.Button.ButtonClickedEvent();
            ab.onClick.AddListener(ArmouryScreen.Open);
        }
    }

    /// <summary>The version, small in the bottom right corner, so everybody knows which APK they are testing.</summary>
    private static void VersionLabel(Transform home)
    {
        var label = SealyUI.Label(home, "v" + Application.version, Vector2.zero, 34f, new Color(1f, 1f, 1f, 0.9f), 260f);
        label.name = "Version";
        label.alignment = TMPro.TextAlignmentOptions.BottomRight;
        var rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(1f, 0f);
        rt.anchoredPosition = new Vector2(-28f, 20f);
    }

    /// <summary>A SLOW AIM row (AIR, ALWAYS, OFF) in the free space above MUSIC, copied from the VIBRATE row.</summary>
    private static void AddSlowAimRow()
    {
        AudioToggle vib = null, sound = null, music = null;
        foreach (var t in Object.FindObjectsByType<AudioToggle>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.kind == AudioToggle.Kind.SlowAim) return;
            if (t.kind == AudioToggle.Kind.Vibration && t.transform.parent.Find("VibrateRowLabel") != null) vib = t;
        }
        if (vib == null) return;
        var card = vib.transform.parent;
        foreach (var t in card.GetComponentsInChildren<AudioToggle>(true))
        {
            if (t.kind == AudioToggle.Kind.Sound) sound = t;
            if (t.kind == AudioToggle.Kind.Music) music = t;
        }
        if (sound == null || music == null) return;
        // One row above MUSIC.
        var move = new Vector3(0f, 2f * music.transform.position.y - sound.transform.position.y - vib.transform.position.y, 0f);
        foreach (var from in new[] { vib.transform, card.Find("VibrateRowLabel"), card.Find("VibrateRowIcon") })
        {
            if (from == null) continue;
            var copy = Object.Instantiate(from.gameObject, card);
            copy.transform.position = from.position + move;
            var toggle = copy.GetComponent<AudioToggle>();
            if (toggle != null) { toggle.kind = AudioToggle.Kind.SlowAim; copy.name = "SlowAimToggle"; copy.SetActive(false); copy.SetActive(true); continue; }
            var text = copy.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (text != null) { text.text = "SLOW AIM"; copy.name = "SlowAimRowLabel"; continue; }
            copy.name = "SlowAimRowIcon";
            var img = copy.GetComponentInChildren<UnityEngine.UI.Image>(true);
            if (img != null) { img.sprite = PowerUps.Icon(PowerUps.Kind.AimBall); img.color = Color.white; img.preserveAspect = true; }
        }
    }

    private static RectTransform Stretch(RectTransform rt, Transform parent)
    {
        rt.SetParent(parent, false);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        return rt;
    }

    /// <summary>A SURVIVAL button right under PLAY (same size and font as SHOP); SHOP and ARMOURY move
    /// one step down. Opens after level 4.</summary>
    private static void SurvivalButton(Transform home)
    {
        var shop = home.Find("Shop") as RectTransform;
        var armoury = home.Find("Armoury") as RectTransform;
        if (shop == null || armoury == null || home.Find("Survival") != null) return;
        Vector2 step = armoury.anchoredPosition - shop.anchoredPosition;
        Vector2 at = shop.anchoredPosition;                       // PLAY, SURVIVAL, SHOP, ARMOURY
        shop.anchoredPosition += step;
        armoury.anchoredPosition += step;
        var shopLabel = shop.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        float fontSize = shopLabel != null ? shopLabel.fontSize : 44f;
        UnityEngine.UI.Button button = null;
        button = SealyUI.Button(home, "SURVIVAL", at, armoury.sizeDelta, new Color(0.6f, 0.4f, 0.9f), () =>
        {
            if (SurvivalMode.IsUnlocked) { SealScreen.Open(SurvivalMode.SceneName, "SURVIVAL"); return; }
            var label = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
            if (label != null) label.text = "FINISH LEVEL " + SurvivalMode.UnlockAfterLevel;
            GameAudio.Play("ui_back", 0.9f, 0f);
        }, fontSize);
        button.name = "Survival";
        var survivalLabel = button.GetComponentInChildren<TMPro.TextMeshProUGUI>();
        if (survivalLabel != null && shopLabel != null)
        {
            survivalLabel.enableAutoSizing = shopLabel.enableAutoSizing;
            survivalLabel.fontSizeMin = shopLabel.fontSizeMin;
            survivalLabel.fontSizeMax = shopLabel.fontSizeMax;
            survivalLabel.fontSize = shopLabel.fontSize;
            survivalLabel.font = shopLabel.font;
            survivalLabel.fontSharedMaterial = shopLabel.fontSharedMaterial;
            survivalLabel.characterSpacing = shopLabel.characterSpacing;
        }
        var rt = (RectTransform)button.transform;
        rt.anchorMin = armoury.anchorMin; rt.anchorMax = armoury.anchorMax; rt.pivot = armoury.pivot;
        rt.anchoredPosition = at;
        float best = SurvivalMode.BestSeconds;
        if (best > 0f)
        {
            int s = Mathf.FloorToInt(best);
            var tag = SealyUI.Label(rt, "BEST " + (s / 60) + ":" + (s % 60).ToString("00"), new Vector2(armoury.sizeDelta.x * 0.5f + 90f, 0f), 30f, Color.white, 200f);
            tag.raycastTarget = false;
        }
    }

    private static void Bob(RectTransform rt, float height, float tilt, float pulse, float speed)
    {
        var b = rt.gameObject.AddComponent<UIBob>();
        b.height = height; b.tilt = tilt; b.pulse = pulse; b.speed = speed;
    }

    private static void Patrol(RectTransform rt, float speed, float range)
    {
        var m = rt.gameObject.AddComponent<UIMotion>();
        m.kind = UIMotion.Kind.Patrol; m.speed = speed; m.range = range;
    }

    // A fluffy cloud of three circles that drifts across and wraps around off screen.
    private static void Cloud(RectTransform parent, Vector2 at, float scale)
    {
        var cloud = new GameObject("Cloud", typeof(RectTransform)).GetComponent<RectTransform>();
        cloud.SetParent(parent, false);
        cloud.anchoredPosition = at;
        cloud.localScale = Vector3.one * scale;
        var white = new Color(1f, 1f, 1f, 0.9f);
        SealyShapes.Picture(cloud, "Puff", SealyShapes.Circle, new Vector2(-70f, 0f), new Vector2(150f, 110f), white).preserveAspect = false;
        SealyShapes.Picture(cloud, "Puff", SealyShapes.Circle, new Vector2(20f, 30f), new Vector2(170f, 150f), white).preserveAspect = false;
        SealyShapes.Picture(cloud, "Puff", SealyShapes.Circle, new Vector2(100f, -5f), new Vector2(150f, 100f), white).preserveAspect = false;
        var m = cloud.gameObject.AddComponent<UIMotion>();
        m.kind = UIMotion.Kind.Drift; m.speed = 14f + 8f * scale; m.range = 2200f;
    }

    // A row of round wave tops that scrolls sideways forever.
    private static void Waves(Transform parent, float y, Color colour, float speed, float height = 1f)
    {
        var row = new GameObject("Waves", typeof(RectTransform)).GetComponent<RectTransform>();
        row.SetParent(parent, false);
        row.anchoredPosition = new Vector2(0f, y);
        for (float x = -980f; x <= 980f; x += 140f)
        {
            var w = SealyShapes.Picture(row, "Wave", SealyShapes.Circle, new Vector2(x, 0f), new Vector2(180f, 70f * height), colour);
            w.preserveAspect = false;
        }
        var m = row.gameObject.AddComponent<UIMotion>();
        m.kind = UIMotion.Kind.Drift; m.speed = speed; m.range = 140f;
    }
}
