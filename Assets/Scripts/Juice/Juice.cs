using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Game feel in one place: screen shake, particle bursts, floating numbers, hit flashes and the sounds that go with them.
/// Gameplay code calls the event methods (Juice.CrateBroken, Juice.PlayerHurt, ...) and never touches effects directly.
/// Creates itself when the game starts and survives scene changes.
/// </summary>
public class Juice : MonoBehaviour
{
    private static Juice instance;
    private static JuiceConfig config;

    /// <summary>The game's outlined text font, for UI made in code.</summary>
    public static TMPro.TMP_FontAsset Font
    {
        get
        {
            if (config == null) config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
            return config != null ? config.font : null;
        }
    }

    /// <summary>That font's material with the dark outline.</summary>
    public static Material TextMaterial { get { return Font != null ? config.textMaterial : null; } }

    private static readonly Color Gold = new Color(1f, 0.84f, 0.25f);
    private static readonly Color HurtRed = new Color(1f, 0.36f, 0.33f);
    private static readonly Color HealGreen = new Color(0.52f, 0.95f, 0.45f);
    private static readonly Color Ice = new Color(0.75f, 0.92f, 1f);

    private readonly Dictionary<Sprite, Material> materials = new Dictionary<Sprite, Material>();
    private readonly HashSet<Transform> flashing = new HashSet<Transform>();

    private float shakeStrength;
    private float shakeTime;
    private float shakeDuration;
    private Camera shakenCamera;
    private Vector3 shakeOffset;

    private Image fadeImage;
    private float fadeAlpha;
    private float lastBounceTime;
    private float lastWaterTime = -10f;
    private bool hitStopRunning;

    /// <summary>How many effect events have fired since launch. Used by tests.</summary>
    public static int EventCount { get; private set; }

    // ------------------------------------------------------------------ setup

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        if (instance != null) return;
        var go = new GameObject("SealyJuice");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Juice>();
    }

    private void Awake()
    {
        config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
        BuildFadeOverlay();
        SceneManager.sceneLoaded += OnSceneLoaded;
        Camera.onPreCull += ApplyShake;
        Camera.onPostRender += RemoveShake;
    }

    private void Start()
    {
        PrepareScene();
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        Camera.onPreCull -= ApplyShake;
        Camera.onPostRender -= RemoveShake;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        shakeTime = 0f;
        flashing.Clear();
        hitStopRunning = false;
        PrepareScene();
    }

    // Gives every button its press feel and the ball its trail, without wiring anything in the scene.
    private void PrepareScene()
    {
        foreach (Button button in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (button.GetComponent<UIButtonJuice>() == null) button.gameObject.AddComponent<UIButtonJuice>();
        }

        foreach (BouncingBall ball in FindObjectsByType<BouncingBall>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (ball.GetComponent<BallJuice>() == null) ball.gameObject.AddComponent<BallJuice>();
        }

        fadeAlpha = 1f;
        StartCoroutine(LevelBanner());
    }

    private void BuildFadeOverlay()
    {
        var canvasObject = new GameObject("SealyFade");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var imageObject = new GameObject("Black");
        imageObject.transform.SetParent(canvasObject.transform, false);
        fadeImage = imageObject.AddComponent<Image>();
        fadeImage.color = new Color(0.04f, 0.08f, 0.14f, 0f);
        fadeImage.raycastTarget = false;
        var rect = fadeImage.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);

        if (shakeTime > 0f) shakeTime -= dt;

        if (fadeAlpha > 0f)
        {
            fadeAlpha = Mathf.Max(0f, fadeAlpha - dt / 0.35f);
            Color c = fadeImage.color;
            c.a = fadeAlpha * fadeAlpha;
            fadeImage.color = c;
        }
    }

    // ------------------------------------------------------------------ screen shake

    /// <summary>Shakes the camera. Strength is in world units (0.1 is a light tap, 0.35 is an explosion).</summary>
    public static void Shake(float strength, float seconds)
    {
        if (instance == null) return;
        if (instance.shakeTime > 0f && strength < instance.shakeStrength * (instance.shakeTime / instance.shakeDuration)) return;
        instance.shakeStrength = strength;
        instance.shakeDuration = seconds;
        instance.shakeTime = seconds;
    }

    // The offset only exists while the camera draws, so it never fights the code that moves the camera.
    private void ApplyShake(Camera cam)
    {
        if (shakeTime <= 0f || cam != Camera.main) return;
        float falloff = shakeTime / shakeDuration;
        shakeOffset = (Vector3)(Random.insideUnitCircle * shakeStrength * falloff);
        shakenCamera = cam;
        cam.transform.position += shakeOffset;
    }

    private void RemoveShake(Camera cam)
    {
        if (shakenCamera == null || cam != shakenCamera) return;
        cam.transform.position -= shakeOffset;
        shakenCamera = null;
    }

    // ------------------------------------------------------------------ hit stop

    /// <summary>Freezes the action for a few frames to sell a heavy hit.</summary>
    public static void HitStop(float seconds)
    {
        if (instance == null || instance.hitStopRunning || !Mathf.Approximately(Time.timeScale, 1f)) return;
        instance.StartCoroutine(instance.HitStopRoutine(seconds));
    }

    private IEnumerator HitStopRoutine(float seconds)
    {
        const float slow = 0.05f;
        hitStopRunning = true;
        Time.timeScale = slow;
        yield return new WaitForSecondsRealtime(seconds);
        // Only undo our own change: a pause or win may have taken over the time scale meanwhile.
        if (Mathf.Approximately(Time.timeScale, slow)) Time.timeScale = 1f;
        hitStopRunning = false;
    }

    // ------------------------------------------------------------------ floating text

    public static void Text(Vector3 position, string text, Color colour, float size = 1f)
    {
        MakeText(position, text, colour, size);
    }

    /// <summary>A hint that stays in place for `seconds`, e.g. "SWIM UP FAST TO LEAP!".</summary>
    public static FloatingText Hint(Vector3 position, string text, Color colour, float size, float seconds)
    {
        FloatingText t = MakeText(position, text, colour, size);
        if (t != null)
        {
            t.life = seconds;
            t.rise = 0.12f;
            t.drift = 0f;
        }
        return t;
    }

    /// <summary>Shows "LEVEL 7" and the level's name for two seconds when a numbered level starts.</summary>
    private IEnumerator LevelBanner()
    {
        int level = LevelProgress.CurrentLevelNumber();
        if (level <= 0) yield break;

        yield return new WaitForSecondsRealtime(0.45f);
        Camera cam = Camera.main;
        if (cam == null || LevelProgress.CurrentLevelNumber() != level) yield break;

        Vector3 centre = cam.transform.position;
        Hold(MakeText(centre + Vector3.up * 1.7f, "LEVEL " + level, Gold, 2.1f));
        string title = LevelInfo.TitleOf(level);
        if (title.Length > 0) Hold(MakeText(centre + Vector3.up * 0.75f, title, Color.white, 1.05f));
    }

    // Banner text stays put for a moment instead of drifting off like a "+10".
    private static void Hold(FloatingText text)
    {
        if (text == null) return;
        text.life = 2.2f;
        text.rise = 0.25f;
        text.drift = 0f;
    }

    private static FloatingText MakeText(Vector3 position, string text, Color colour, float size)
    {
        if (instance == null || config == null || config.font == null) return null;

        var go = new GameObject("FloatingText");
        go.transform.position = new Vector3(position.x, position.y, 0f);
        var tmp = go.AddComponent<TextMeshPro>();
        tmp.font = config.font;
        if (config.textMaterial != null) tmp.fontSharedMaterial = config.textMaterial;
        tmp.fontSize = 5f * size;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.textWrappingMode = TextWrappingModes.NoWrap;
        tmp.rectTransform.sizeDelta = new Vector2(6f, 2f);
        tmp.color = colour;
        tmp.text = text;
        tmp.sortingOrder = 600;
        return go.AddComponent<FloatingText>();
    }

    // ------------------------------------------------------------------ particles

    private Material MaterialFor(Sprite sprite)
    {
        Material material;
        if (materials.TryGetValue(sprite, out material) && material != null) return material;
        material = new Material(Shader.Find("Sprites/Default"));
        material.mainTexture = sprite.texture;
        materials[sprite] = material;
        return material;
    }

    private struct BurstSettings
    {
        public Sprite sprite;
        public int count;
        public Color colourA, colourB;
        public float speedMin, speedMax;
        public float sizeMin, sizeMax;
        public float life;
        public float gravity;
        public float radius;
        public bool upward;      // spray up in a cone instead of all around
        public bool spin;
    }

    private static void Burst(Vector3 position, BurstSettings s)
    {
        if (instance == null || s.sprite == null) return;

        var go = new GameObject("Burst");
        go.SetActive(false);
        go.transform.position = new Vector3(position.x, position.y, 0f);
        var ps = go.AddComponent<ParticleSystem>();

        var main = ps.main;
        main.duration = 0.1f;
        main.loop = false;
        main.playOnAwake = true;
        main.startLifetime = new ParticleSystem.MinMaxCurve(s.life * 0.7f, s.life);
        main.startSpeed = new ParticleSystem.MinMaxCurve(s.speedMin, s.speedMax);
        main.startSize = new ParticleSystem.MinMaxCurve(s.sizeMin, s.sizeMax);
        main.startColor = new ParticleSystem.MinMaxGradient(s.colourA, s.colourB);
        main.gravityModifier = s.gravity;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = Mathf.Max(8, s.count);
        main.stopAction = ParticleSystemStopAction.Destroy;
        if (s.spin) main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);

        var emission = ps.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)s.count) });

        var shape = ps.shape;
        if (s.upward)
        {
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 32f;
            shape.radius = Mathf.Max(0.05f, s.radius);
            shape.rotation = new Vector3(-90f, 0f, 0f);
        }
        else
        {
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = Mathf.Max(0.02f, s.radius);
        }

        var size = ps.sizeOverLifetime;
        size.enabled = true;
        size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.85f), new Keyframe(1f, 0f)));

        if (s.spin)
        {
            var rotation = ps.rotationOverLifetime;
            rotation.enabled = true;
            rotation.z = new ParticleSystem.MinMaxCurve(-6f, 6f);
        }

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.material = instance.MaterialFor(s.sprite);
        renderer.sortingOrder = 400;

        go.SetActive(true);
    }

    // ------------------------------------------------------------------ sprite flash

    /// <summary>Tints every sprite under the root for a moment, then puts the colours back.</summary>
    public static void Flash(Transform root, Color colour, float seconds = 0.18f)
    {
        if (instance == null || root == null || instance.flashing.Contains(root)) return;
        instance.StartCoroutine(instance.FlashRoutine(root, colour, seconds));
    }

    private IEnumerator FlashRoutine(Transform root, Color colour, float seconds)
    {
        flashing.Add(root);
        SpriteRenderer[] sprites = root.GetComponentsInChildren<SpriteRenderer>();
        var original = new Color[sprites.Length];
        for (int i = 0; i < sprites.Length; i++)
        {
            original[i] = sprites[i].color;
            sprites[i].color = new Color(colour.r, colour.g, colour.b, original[i].a);
        }

        yield return new WaitForSecondsRealtime(seconds);

        for (int i = 0; i < sprites.Length; i++)
        {
            if (sprites[i] != null) sprites[i].color = original[i];
        }
        flashing.Remove(root);
    }

    // ------------------------------------------------------------------ game events

    private static bool Ready
    {
        get
        {
            EventCount++;
            return instance != null && config != null;
        }
    }

    // Hits in a row: each Sealy hit within ComboWindow seconds of the last one adds to the combo.
    private const float ComboWindow = 2.5f;
    private static FloatingText comboText;     // one on screen at a time
    private float lastHitTime = -10f;
    public static int Combo { get; private set; }

    public static void BallHitBySealy(BouncingBall ball)
    {
        SealyHaptics.Tap(0.45f);
        SquishySealy.Poke(-0.18f);
        if (instance != null)
        {
            Combo = Time.time - instance.lastHitTime < ComboWindow ? Combo + 1 : 1;
            instance.lastHitTime = Time.time;
        }
        int combo = Mathf.Max(1, Combo);

        // The hit sound climbs a little with every hit in a row.
        GameAudio.Play("ball_hit", 1f, 0.03f, 1f + 0.07f * Mathf.Min(combo - 1, 8));
        if (combo >= 2) GameAudio.Play("ball_bounce", 0.7f, 0.02f, 1.3f + 0.08f * Mathf.Min(combo, 8));
        if (!Ready) return;

        Vector3 p = ball.transform.position;
        float power = Mathf.Min(1f + 0.15f * (combo - 1), 1.75f);
        Burst(p, new BurstSettings { sprite = config.star, count = 9 + Mathf.Min(combo, 5), colourA = Color.white, colourB = Gold, speedMin = 2.5f, speedMax = 6f * power, sizeMin = 0.14f, sizeMax = 0.32f, life = 0.38f, spin = true });
        Burst(p, new BurstSettings { sprite = config.soft, count = 6, colourA = Color.white, colourB = new Color(1f, 0.95f, 0.7f), speedMin = 0.3f, speedMax = 1.2f, sizeMin = 0.5f, sizeMax = 0.9f * power, life = 0.18f });
        Ring(p, 1.6f * power, 0.28f, Color.white);
        if (combo >= 3) Ring(p, 2.4f * power, 0.4f, Gold);
        Shake(0.1f + 0.03f * Mathf.Min(combo, 5), 0.16f);
        HitStop(0.045f + 0.01f * Mathf.Min(combo, 4));
        Flash(ball.transform, Color.white, 0.08f);

        PlayerManagerScript player = PlayerManagerScript.Instance;
        if (player != null) Flash(player.transform, new Color(1f, 0.95f, 0.6f), 0.08f);

        if (combo >= 2)
        {
            // Hits in a row before the ball goes quiet. The new number takes the old one's place: they used to pile up.
            if (comboText != null) Destroy(comboText.gameObject);
            Vector3 at = p + Vector3.up * 0.55f;
            Rect area;
            if (PlayArea.TryGet(out area)) at.x = Mathf.Clamp(at.x, area.xMin + 1.1f, area.xMax - 1.1f);   // never cut off at the side
            comboText = MakeText(at, "COMBO x" + combo, Gold, 0.72f + 0.05f * Mathf.Min(combo, 6));
            if (comboText != null) comboText.drift = 0f;
        }

        Fx(config.fxBallHit, p, 0.8f * power);

        var juice = ball.GetComponent<BallJuice>();
        if (juice != null) juice.Hit(power);
    }

    // ------------------------------------------------------------------ impact ring

    private static Sprite ringSprite;

    /// <summary>A white circle that grows and fades where something was hit.</summary>
    public static void Ring(Vector3 position, float size, float seconds, Color colour)
    {
        if (instance == null) return;
        if (ringSprite == null) ringSprite = MakeRingSprite();
        var go = new GameObject("ImpactRing");
        go.transform.position = new Vector3(position.x, position.y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = ringSprite;
        sr.color = colour;
        sr.sortingOrder = 590;
        instance.StartCoroutine(instance.RingRoutine(go.transform, sr, size, seconds, colour));
    }

    private IEnumerator RingRoutine(Transform ring, SpriteRenderer sr, float size, float seconds, Color colour)
    {
        float age = 0f;
        while (age < seconds && ring != null)
        {
            age += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(age / seconds);
            float eased = 1f - (1f - t) * (1f - t);
            ring.localScale = Vector3.one * Mathf.Lerp(0.2f, size, eased);
            sr.color = new Color(colour.r, colour.g, colour.b, colour.a * (1f - t));
            yield return null;
        }
        if (ring != null) Destroy(ring.gameObject);
    }

    private static Sprite MakeRingSprite()
    {
        const int size = 128;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        float centre = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - centre) * (x - centre) + (y - centre) * (y - centre)) / centre;
                float a = Mathf.Clamp01(1f - Mathf.Abs(d - 0.86f) / 0.1f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a * a));
            }
        }
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
    }

    // ------------------------------------------------------------------ asset pack effects

    /// <summary>Plays one of the asset pack particle effects in front of the game, then removes it.</summary>
    public static GameObject Fx(GameObject prefab, Vector3 position, float scale = 1f)
    {
        if (prefab == null || !Ready) return null;
        var go = Instantiate(prefab, new Vector3(position.x, position.y, -1f), prefab.transform.rotation);
        go.transform.localScale = prefab.transform.localScale * config.fxScale * scale;
        foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
        {
            var main = ps.main;
            main.scalingMode = ParticleSystemScalingMode.Hierarchy;
            var r = ps.GetComponent<ParticleSystemRenderer>();
            if (r != null) r.sortingOrder = 585 + r.sortingOrder;
        }
        // The packs' own camera shake and lights fight the game's shake and look odd in 2D.
        foreach (var light in go.GetComponentsInChildren<Light>(true)) light.enabled = false;
        foreach (var b in go.GetComponentsInChildren<MonoBehaviour>(true))
            if (b.GetType().Name.Contains("CameraShake")) b.enabled = false;
        // Real time, so a paused or slowed game (level intro, hit-stop) still clears them.
        instance.StartCoroutine(RemoveAfter(go, 3f));
        return go;
    }

    private static IEnumerator RemoveAfter(GameObject go, float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        if (go != null) Destroy(go);
    }

    public static void BallBounced(BouncingBall ball)
    {
        if (!Ready) return;
        if (Time.unscaledTime - instance.lastBounceTime < 0.08f) return;
        instance.lastBounceTime = Time.unscaledTime;
        GameAudio.Play("ball_bounce", 0.8f, 0.12f);
        Burst(ball.transform.position, new BurstSettings { sprite = config.soft, count = 4, colourA = Color.white, colourB = Ice, speedMin = 0.5f, speedMax = 1.4f, sizeMin = 0.12f, sizeMax = 0.22f, life = 0.25f });
        var juice = ball.GetComponent<BallJuice>();
        if (juice != null) juice.Pop(0.6f);
    }

    public static void CrateBroken(Vector3 position, float points)
    {
        SealyHaptics.Tap(0.6f);
        GameAudio.Play("crate_break");
        if (!Ready) return;
        Burst(position, new BurstSettings { sprite = config.chip, count = 12, colourA = new Color(0.72f, 0.46f, 0.22f), colourB = new Color(0.93f, 0.72f, 0.42f), speedMin = 1.5f, speedMax = 4.5f, sizeMin = 0.10f, sizeMax = 0.22f, life = 0.6f, gravity = 1.4f, radius = 0.2f, spin = true });
        Burst(position, new BurstSettings { sprite = config.soft, count = 5, colourA = Color.white, colourB = new Color(1f, 0.95f, 0.8f), speedMin = 0.4f, speedMax = 1.2f, sizeMin = 0.3f, sizeMax = 0.55f, life = 0.3f });
        Shake(0.08f, 0.14f);
        Fx(config.fxCrateBreak, position);
        GameAudio.Play("impact_crate", 0.7f);
        if (points > 0f) Text(position + Vector3.up * 0.3f, "+" + (int)points, Gold);
    }

    /// <summary>The ball hit an enemy. `damage` shows as a number (0 = this hit did nothing).</summary>
    public static void EnemyHit(EnemyManagerScript enemy, bool armour, float damage = 0f)
    {
        SealyHaptics.Tap(enemy != null && enemy.IsBoss ? 0.9f : 0.7f, armour ? 0.9f : 0.6f);
        GameAudio.Play("enemy_hit");
        if (!Ready || enemy == null) return;
        Transform root = enemy.mainObject != null ? enemy.mainObject.transform : enemy.transform;
        Flash(root, armour ? new Color(0.55f, 0.8f, 1f) : HurtRed);
        Burst(enemy.transform.position, new BurstSettings { sprite = config.star, count = 7, colourA = Color.white, colourB = armour ? Ice : Gold, speedMin = 2f, speedMax = 4f, sizeMin = 0.12f, sizeMax = 0.24f, life = 0.3f, spin = true });
        Fx(armour ? config.fxArmourHit : config.fxEnemyHit, enemy.transform.position, enemy.IsBoss ? 1.4f : 0.8f);
        if (damage > 0f) Text(enemy.transform.position + Vector3.up * (enemy.IsBoss ? 0.9f : 0.5f), "-" + Mathf.CeilToInt(damage), armour ? Ice : HurtRed, enemy.IsBoss ? 1.2f : 0.9f);
        GameAudio.Play(armour ? "impact_armour" : "impact_enemy", 0.6f);
        Shake(0.07f, 0.12f);
    }

    public static void EnemyDefeated(Vector3 position, float points)
    {
        SealyHaptics.Buzz(0.12f, 0.8f);
        GameAudio.Play("enemy_die");
        if (!Ready) return;
        Burst(position, new BurstSettings { sprite = config.star, count = 16, colourA = Gold, colourB = Color.white, speedMin = 2.5f, speedMax = 6f, sizeMin = 0.16f, sizeMax = 0.34f, life = 0.65f, gravity = 0.6f, radius = 0.2f, spin = true });
        Burst(position, new BurstSettings { sprite = config.soft, count = 8, colourA = Color.white, colourB = Ice, speedMin = 0.6f, speedMax = 1.8f, sizeMin = 0.4f, sizeMax = 0.8f, life = 0.4f });
        Shake(0.16f, 0.22f);
        HitStop(0.07f);
        Fx(config.fxEnemyDefeated, position);
        GameAudio.Play("impact_big", 0.7f);
        if (points > 0f) Text(position + Vector3.up * 0.4f, "+" + (int)points, Gold, 1.3f);
    }

    public static void PlayerHurt(Transform player, float amount)
    {
        SealyHaptics.Buzz(0.2f, 1f);
        if (amount <= 0f) return;
        SquishySealy.Poke(-0.3f);
        GameAudio.Play("hurt");
        if (!Ready || player == null) return;
        Flash(player, HurtRed, 0.22f);
        Shake(0.18f, 0.25f);
        if (GameHud.Instance != null) GameHud.Instance.DamageFlash();
        if (amount < 1000f) Text(player.position + Vector3.up * 0.7f, "-" + (int)amount, HurtRed, 1.1f);
    }

    private static GameObject stunStars;

    public static void PlayerStunned()
    {
        SealyHaptics.Buzz(0.15f, 0.7f);
        SquishySealy.Poke(-0.25f);
        GameAudio.Play("stun", 0.8f);
        EventCount++;
        PlayerManagerScript player = PlayerManagerScript.Instance;
        if (player == null || !Ready) return;
        // The stars circle over Sealy's head and go wherever Sealy goes until the dizziness is over.
        if (stunStars != null) Destroy(stunStars);
        stunStars = Fx(config.fxStun, player.transform.position + Vector3.up * 0.6f, 0.8f);
        if (stunStars != null) stunStars.AddComponent<StunStars>().player = player.GetComponent<PlayerMovement>();
    }

    /// <summary>A sea mine blew up: the same bang as a bomb.</summary>
    public static void MineExploded(Vector3 position)
    {
        ItemCollected(ItemDrop.ITEM_BOMB, position);
    }

    public static void ItemCollected(ItemDrop type, Vector3 position)
    {
        if (!Ready) return;
        switch (type)
        {
            case ItemDrop.ITEM_BOMB:
                GameAudio.Play("bomb");
                Burst(position, new BurstSettings { sprite = config.soft, count = 18, colourA = new Color(1f, 0.62f, 0.2f), colourB = new Color(1f, 0.9f, 0.4f), speedMin = 1f, speedMax = 4f, sizeMin = 0.4f, sizeMax = 0.9f, life = 0.45f, radius = 0.2f });
                Burst(position, new BurstSettings { sprite = config.chip, count = 10, colourA = new Color(0.25f, 0.25f, 0.28f), colourB = new Color(0.5f, 0.5f, 0.55f), speedMin = 2f, speedMax = 6f, sizeMin = 0.08f, sizeMax = 0.16f, life = 0.6f, gravity = 1.2f, spin = true });
                Shake(0.32f, 0.35f);
                HitStop(0.06f);
                Fx(config.fxBomb, position); SealyHaptics.Buzz(0.25f, 1f);
                GameAudio.Play("impact_big", 0.8f);
                break;
            case ItemDrop.ITEM_HEAL:
                GameAudio.Play("heal");
                Burst(position, new BurstSettings { sprite = config.star, count = 10, colourA = HealGreen, colourB = Color.white, speedMin = 0.8f, speedMax = 2.2f, sizeMin = 0.12f, sizeMax = 0.26f, life = 0.6f, gravity = -0.4f, upward = true, spin = true });
                Text(position + Vector3.up * 0.4f, "+HP", HealGreen);
                Fx(config.fxHeal, position);
                break;
            case ItemDrop.ITEM_ENERGY:
                GameAudio.Play("pickup");
                Burst(position, new BurstSettings { sprite = config.star, count = 8, colourA = Gold, colourB = Color.white, speedMin = 1f, speedMax = 2.5f, sizeMin = 0.12f, sizeMax = 0.24f, life = 0.45f, spin = true });
                Text(position + Vector3.up * 0.4f, "+ENERGY", Gold, 0.85f);
                Fx(config.fxEnergy, position);
                break;
            case ItemDrop.ITEM_FOOD:
                GameAudio.Play("pickup");
                Burst(position, new BurstSettings { sprite = config.star, count = 8, colourA = new Color(1f, 0.6f, 0.3f), colourB = Color.white, speedMin = 1f, speedMax = 2.5f, sizeMin = 0.12f, sizeMax = 0.24f, life = 0.45f, spin = true });
                Text(position + Vector3.up * 0.4f, "+FOOD", new Color(1f, 0.7f, 0.4f), 0.85f);
                Fx(config.fxFood, position);
                break;
            case ItemDrop.ITEM_POINTS:
                GameAudio.Play("coin");
                Burst(position, new BurstSettings { sprite = config.star, count = 10, colourA = Gold, colourB = Color.white, speedMin = 1.5f, speedMax = 3.5f, sizeMin = 0.12f, sizeMax = 0.26f, life = 0.5f, spin = true });
                Fx(config.fxPoints, position);
                break;
            case ItemDrop.OBJECT_BUTTON:
                GameAudio.Play("button_hit");
                Burst(position, new BurstSettings { sprite = config.star, count = 14, colourA = Ice, colourB = Color.white, speedMin = 2f, speedMax = 5f, sizeMin = 0.14f, sizeMax = 0.3f, life = 0.6f, spin = true });
                Shake(0.14f, 0.3f);
                break;
        }
    }

    // Sealy has several colliders, so one dive can report itself more than once.
    private static bool WaterEventTooSoon()
    {
        if (instance == null) return true;
        if (Time.unscaledTime - instance.lastWaterTime < 0.3f) return true;
        instance.lastWaterTime = Time.unscaledTime;
        return false;
    }

    public static void WaterExit(Vector3 position)
    {
        if (WaterEventTooSoon()) return;
        GameAudio.Play("jump", 0.8f);
        if (!Ready) return;
        Burst(position, new BurstSettings { sprite = config.dot, count = 14, colourA = Color.white, colourB = Ice, speedMin = 2f, speedMax = 5f, sizeMin = 0.08f, sizeMax = 0.18f, life = 0.6f, gravity = 1.6f, radius = 0.3f, upward = true });
        Fx(config.fxSplash, position, 0.9f);
    }

    public static void WaterEnter(Vector3 position)
    {
        if (WaterEventTooSoon()) return;
        GameAudio.Play("splash", 0.7f);
        if (!Ready) return;
        Burst(position, new BurstSettings { sprite = config.dot, count = 10, colourA = Color.white, colourB = Ice, speedMin = 1.5f, speedMax = 3.5f, sizeMin = 0.08f, sizeMax = 0.16f, life = 0.5f, gravity = 1.6f, radius = 0.3f, upward = true });
        Burst(position + Vector3.down * 0.3f, new BurstSettings { sprite = config.bubble, count = 8, colourA = Color.white, colourB = Ice, speedMin = 0.3f, speedMax = 1f, sizeMin = 0.1f, sizeMax = 0.24f, life = 1.1f, gravity = -0.25f, radius = 0.35f });
        Fx(config.fxSplash, position);
        Fx(config.fxRipple, position, 0.8f);
    }

    public static void LevelWon()
    {
        SealyHaptics.Buzz(0.3f, 0.7f);
        SquishySealy.Poke(0.3f);
        GameAudio.DuckMusic(2.2f);
        GameAudio.Play("win", 1f, 0f);
        EventCount++;
        // The confetti is part of the win panel (UIConfetti), so it shows in front of the dimmed screen.
    }

    public static void LevelLost()
    {
        SealyHaptics.Buzz(0.4f, 1f);
        GameAudio.DuckMusic(2.0f);
        GameAudio.Play("lose", 1f, 0f);
        EventCount++;
    }
}
