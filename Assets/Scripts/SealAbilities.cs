using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Secelia's abilities during a level. They cost nothing to use and get ready again by themselves.
///   AIR LEAP      in the air, tap above the water: she shoots straight there. Once per leap, no slow motion.
///                 (While the ball is held in slow motion the tap aims the ball instead: KickAim takes it first.)
///   QUICK ESCAPE  tap its button; for a few seconds a crate, spear, bomb or mine that hits her does no damage. Time slows
///                 and a tap picks where she jumps. One button for the air, one for the water.
/// The buttons, rings and first-use guide are in SealHud. Added to every level by PowerUps; does nothing for Sealy.
/// </summary>
public class SealAbilities : MonoBehaviour
{
    public const float SlowTime = 0.04f;
    public const float ChooseSeconds = 1.5f;       // real seconds to tap; after that she jumps away from what hit her
    public const float LeapSpeed = 11f, EscapeSpeed = 12f, EscapeReach = 3f;
    private const float SafeAfter = 0.6f;          // seconds nothing hurts her after an escape

    public static SealAbilities Instance { get; private set; }

    /// <summary>True while time is slow and a tap picks where she jumps.</summary>
    public static bool IsChoosing { get { return Instance != null && Instance.Choosing; } }
    /// <summary>True when something hitting her right now would do no harm (for the hit effects).</summary>
    public static bool Covers
    {
        get
        {
            if (Instance == null) return false;
            return Instance.Choosing || Time.time < Instance.safeUntil || (Instance.sealy != null && Instance.dodges[(int)Instance.EscapeHere] > 0);
        }
    }

    public bool Choosing { get; private set; }
    public int Leaps { get; private set; }
    public int Escapes { get; private set; }

    private PlayerMovement sealy;
    private bool wasInAir, leapt;
    private readonly float[] onUntil = new float[3], readyAt = new float[3];
    private readonly int[] dodges = new int[3];
    private float safeUntil, chooseEnds, before = 1f, normalStep;
    private Vector2 threat;
    private bool slowed;

    private SpriteRenderer sheet, bubble;
    private LineRenderer clock;
    private TrailRenderer trail;

    // ------------------------------------------------------------------ used by other scripts

    public static bool Press(PointerEventData data)
    {
        var cam = Camera.main;
        return Instance != null && cam != null && Instance.PressAt(cam.ScreenToWorldPoint(data.position));
    }

    /// <summary>
    /// Something is about to hurt the seal. True: she is escaping, so it does no harm (the caller still removes it).
    /// </summary>
    public static bool Dodge(Vector2 from) { return Instance != null && Instance.TryDodge(from); }

    /// <summary>The power-up list opens while she is choosing: hand back normal time, she is safe for a moment.</summary>
    public static void Cancel() { if (Instance != null && Instance.Choosing) Instance.Stop(); }

    /// <summary>Seconds an escape stays on (0 when it is off).</summary>
    public float Left(Seals.Ability a) { return dodges[(int)a] > 0 ? Mathf.Max(0f, onUntil[(int)a] - Time.time) : 0f; }
    public int EscapesLeft(Seals.Ability a) { return dodges[(int)a]; }
    /// <summary>Seconds until an ability can be used again.</summary>
    public float Wait(Seals.Ability a) { return Mathf.Max(0f, readyAt[(int)a] - Time.time); }
    public bool CanLeap { get { return sealy != null && sealy.InAir && !leapt && !sealy.Stunned && !sealy.Dashing && Wait(Seals.Ability.AirLeap) <= 0f && Running; } }

    private Seals.Ability EscapeHere { get { return sealy.InAir ? Seals.Ability.EscapeAir : Seals.Ability.EscapeWater; } }
    private static bool Running { get { return Time.timeScale > 0.5f && !TapReceiver.gameInputBlocked && PlayerManagerScript.Instance != null; } }

    // ------------------------------------------------------------------ the tap

    public bool PressAt(Vector2 world)
    {
        if (Choosing) { Escape(world); return true; }
        float water;
        if (!CanLeap || !PlayArea.TryWaterTop(out water) || world.y < water + 0.1f) return false;   // that press steers
        return AirLeap(world);
    }

    private bool AirLeap(Vector2 to)
    {
        if (!sealy.Dash(Inside(to), LeapSpeed, Seals.Value(Seals.Ability.AirLeap, Seals.Track.Stronger))) return false;
        leapt = true;
        Leaps++;
        readyAt[(int)Seals.Ability.AirLeap] = Time.time + Seals.Value(Seals.Ability.AirLeap, Seals.Track.Faster);
        Seals.SetLearned(Seals.Ability.AirLeap, true);
        Whoosh(Seals.Ability.AirLeap);
        return true;
    }

    private static Vector2 Inside(Vector2 at) { bool moved; return PlayArea.Clamp(at, 0.4f, out moved); }

    private void Whoosh(Seals.Ability a)
    {
        Color c = Seals.Find(a).colour;
        Juice.Ring(sealy.transform.position, 1.1f, 0.3f, new Color(c.r, c.g, c.b, 0.9f));
        SquishySealy.Poke(0.3f);
        GameAudio.Play("splash_out", 0.8f, 0f);
        SealyHaptics.Tap(0.6f);
    }

    // ------------------------------------------------------------------ quick escape

    /// <summary>Switches an escape on. False while it is on, not ready, or time is stopped.</summary>
    public bool Activate(Seals.Ability a)
    {
        if (a == Seals.Ability.AirLeap || !Running || dodges[(int)a] > 0 || Wait(a) > 0f) return false;
        dodges[(int)a] = Mathf.RoundToInt(Seals.Value(a, Seals.Track.Stronger));
        onUntil[(int)a] = Time.time + Seals.Value(a, Seals.Track.Longer);
        GameAudio.Play("unlock", 0.8f, 0f);
        SealyHaptics.Tap(0.5f);
        return true;
    }

    private void End(Seals.Ability a)
    {
        dodges[(int)a] = 0;
        readyAt[(int)a] = Time.time + Seals.Value(a, Seals.Track.Faster);
    }

    private bool TryDodge(Vector2 from)
    {
        if (sealy == null || PlayerManagerScript.Instance == null || PlayerManagerScript.Instance.isInvulnerable) return false;
        if (Choosing || Time.time < safeUntil) return true;
        if (dodges[(int)EscapeHere] <= 0) return false;

        // The ball aim and the power-up list slow time too: hand back normal speed first.
        KickAim.Cancel();
        if (PowerMenu.Instance != null) PowerMenu.Instance.Close();
        threat = from;
        Choosing = true;
        before = Time.timeScale >= 0.4f ? Time.timeScale : 1f;
        normalStep = Time.fixedDeltaTime;
        slowed = true;
        SetSlow();
        chooseEnds = Time.unscaledTime + ChooseSeconds;
        Juice.Ring(from, 0.9f, 0.35f, new Color(1f, 1f, 1f, 0.9f));
        GameAudio.Play("bubbles", 0.7f, 0f, 0.6f);
        SealyHaptics.Tap(0.7f);
        return true;
    }

    private void Escape(Vector2 to)
    {
        var a = EscapeHere;
        Stop();
        dodges[(int)a]--;
        if (dodges[(int)a] <= 0) End(a);
        Escapes++;
        Seals.SetLearned(a, true);
        // A tap right on her is no direction: jump away from what hit her.
        if (Vector2.Distance(to, sealy.transform.position) < 0.35f) to = Away();
        if (sealy.Dash(Inside(to), EscapeSpeed, EscapeReach)) Whoosh(a);
    }

    private Vector2 Away()
    {
        Vector2 me = sealy.transform.position, d = me - threat;
        d = d.sqrMagnitude < 0.01f ? Vector2.up : d.normalized;
        Rect area;
        // Not into the wall or the sand she is already next to.
        if (PlayArea.TryGet(out area))
        {
            if ((d.x > 0f && area.xMax - me.x < 1f) || (d.x < 0f && me.x - area.xMin < 1f)) d.x = -d.x;
            if (d.y < 0f && me.y - area.yMin < 1f) d.y = -d.y;
        }
        return me + d * 2f;
    }

    // ------------------------------------------------------------------ time

    private void SetSlow()
    {
        // Smaller physics steps while time is slow, so everything still moves smoothly.
        Time.timeScale = SlowTime;
        Time.fixedDeltaTime = normalStep * SlowTime;
    }

    private void RestoreStep()
    {
        if (!slowed) return;
        slowed = false;
        Time.fixedDeltaTime = normalStep;
    }

    private void Stop()
    {
        Choosing = false;
        // Pause or a win may have stopped time meanwhile: then it is theirs to restart.
        if (Mathf.Approximately(Time.timeScale, SlowTime)) Time.timeScale = before;
        RestoreStep();
        safeUntil = Time.time + SafeAfter;
        if (sheet != null) sheet.enabled = clock.enabled = false;
    }

    // ------------------------------------------------------------------ every frame

    private void Awake() { Instance = this; }

    private void OnDestroy()
    {
        // Level changed while choosing: never leave the next one in slow motion.
        if (Choosing && Mathf.Approximately(Time.timeScale, SlowTime)) Time.timeScale = 1f;
        RestoreStep();
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (sealy == null) { sealy = PlayerMovement.FindMain(); if (sealy == null) return; }

        if (sealy.InAir && !wasInAir) leapt = false;
        wasInAir = sealy.InAir;

        if (Choosing)
        {
            if (Time.timeScale <= 0f || PlayerManagerScript.Instance == null) Stop();
            else if (Time.unscaledTime >= chooseEnds) Escape(Away());
            else if (!Mathf.Approximately(Time.timeScale, SlowTime)) SetSlow();   // a hit's short freeze ended: stay slow
        }
        else
        {
            foreach (var a in new[] { Seals.Ability.EscapeAir, Seals.Ability.EscapeWater })
                if (dodges[(int)a] > 0 && Time.time >= onUntil[(int)a]) End(a);
        }
        Draw();
    }

    // ------------------------------------------------------------------ what the player sees

    private void Draw()
    {
        if (sheet == null) Build();
        Vector3 at = sealy.transform.position;

        // A light bubble round her while an escape is on; bright where it works right now, faint where it does not.
        Color c = Color.clear;
        var here = EscapeHere;
        var other = here == Seals.Ability.EscapeAir ? Seals.Ability.EscapeWater : Seals.Ability.EscapeAir;
        if (dodges[(int)here] > 0) { c = Seals.Find(here).colour; c.a = 0.34f; }
        else if (dodges[(int)other] > 0) { c = Seals.Find(other).colour; c.a = 0.13f; }
        bubble.enabled = c.a > 0f;
        bubble.color = c;
        bubble.transform.position = at;
        bubble.transform.localScale = Vector3.one * 1.3f * (1f + 0.05f * Mathf.Sin(Time.time * 7f));

        trail.transform.position = at;
        trail.emitting = sealy.Dashing;

        if (!Choosing) return;
        var cam = Camera.main;
        if (cam != null)
        {
            float tall = cam.orthographicSize * 2.4f;
            sheet.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            sheet.transform.localScale = new Vector3(tall * Mathf.Max(1f, cam.aspect), tall, 1f);
        }
        sheet.enabled = clock.enabled = true;
        float left = Mathf.Clamp01((chooseEnds - Time.unscaledTime) / ChooseSeconds);
        int points = Mathf.Max(2, Mathf.RoundToInt(56 * left) + 1);
        clock.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            float a = Mathf.PI * 0.5f - Mathf.PI * 2f * left * i / (points - 1);
            clock.SetPosition(i, at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.85f);
        }
        clock.startColor = clock.endColor = Color.Lerp(new Color(1f, 0.35f, 0.25f), new Color(1f, 0.84f, 0.25f), left * 2f);
    }

    private void Build()
    {
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        sheet = Part("Escape Sheet", Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f), 460);
        sheet.color = new Color(0.03f, 0.08f, 0.25f, 0.3f);
        sheet.enabled = false;
        bubble = Part("Escape Bubble", SealyShapes.Circle, 38);
        bubble.enabled = false;

        clock = new GameObject("Escape Clock").AddComponent<LineRenderer>();
        clock.transform.SetParent(transform, false);
        clock.sharedMaterial = bubble.sharedMaterial;
        clock.useWorldSpace = true;
        clock.startWidth = clock.endWidth = 0.1f;
        clock.numCapVertices = 4;
        clock.sortingOrder = 475;
        clock.enabled = false;

        trail = new GameObject("Leap Trail").AddComponent<TrailRenderer>();
        trail.transform.SetParent(transform, false);
        trail.sharedMaterial = BallSkin.TrailMaterial();
        trail.time = 0.3f;
        trail.minVertexDistance = 0.05f;
        trail.numCapVertices = 6;
        trail.startWidth = 0.5f;
        trail.endWidth = 0f;
        trail.startColor = new Color(1f, 0.72f, 0.82f, 0.75f);
        trail.endColor = new Color(1f, 1f, 1f, 0f);
        trail.sortingOrder = -1;
        trail.emitting = false;
    }

    private SpriteRenderer Part(string name, Sprite sprite, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.sprite = sprite;
        r.sortingOrder = order;
        return r;
    }
}
