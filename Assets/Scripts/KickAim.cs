using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Slow-motion aiming. When the ball comes close to Sealy (or touches Sealy), time almost stops for a moment: tap
/// anywhere above the water and Sealy strikes the ball to that spot. Hold and drag first to see the path, let go to strike.
/// Tapping on or near an enemy aims at that enemy. Not tapping changes nothing: time runs on and the ball bounces
/// off Sealy the normal way. Presses below the water line still steer Sealy.
/// Settings, SLOW AIM: AIR (only while Sealy is out of the water, the default), ALWAYS (in the water too) or OFF.
/// How close the ball must come starts small and grows with the LONGER AIM upgrade in the shop, up to a maximum.
/// Added to every level by PowerUps.
/// </summary>
public class KickAim : MonoBehaviour
{
    public enum Mode { Off, Air, Always }

    public const float SlowTime = 0.03f;
    public static float AimSeconds { get { return Seals.AimSeconds; } }   // real seconds to choose (longer for Sealy)
    // Distance between Sealy's and the ball's middles that starts it. They touch at about 0.75.
    public const float FirstReach = 1f;
    public const float ReachPerUpgrade = 0.15f;
    public static readonly int[] UpgradePrices = { 150, 300, 500, 800 };   // one per upgrade; the last one is the maximum
    public static float Reach { get { return FirstReach + ReachPerUpgrade * Mathf.Min(PlayerSave.AimUpgrade, UpgradePrices.Length) + Lesson.MoreReach; } }
    private const float Rest = 1.2f;               // real seconds before it can happen again
    private const float SnapToEnemy = 0.8f;
    private const float StrongestKick = 1.6f;      // a far target may take this many times the normal hit speed
    private const int HintTimes = 6;               // "TAP TO AIM!" is shown the first few times only
    private const int Dots = 16;

    public static KickAim Instance { get; private set; }
    /// <summary>How many aimed strikes were made since the game started.</summary>
    public static int Kicks { get; private set; }

    public static Mode Setting
    {
        get
        {
            if (setting < 0) setting = Mathf.Clamp(PlayerPrefs.GetInt("sealy.kickaim", (int)Mode.Air), 0, 2);
            return (Mode)setting;
        }
        set { setting = (int)value; PlayerPrefs.SetInt("sealy.kickaim", setting); PlayerPrefs.Save(); }
    }
    private static int setting = -1;   // read once: it is asked for every frame

    public bool Aiming { get; private set; }
    public bool HasTarget { get; private set; }
    public Vector2 Target { get; private set; }

    private BouncingBall ball;
    private PlayerMovement sealy;
    private Vector2 velocity;                      // what the ball will leave with
    private float flight;                          // seconds it takes to the target
    private bool lofted;                           // over something in the way, not the flattest way
    private float endsAt, readyAt, before = 1f, normalStep;
    private bool slowed, held, touched;
    private int pointerId;

    private Transform look;
    private SpriteRenderer sheet, reticle, reticleDot;
    private SpriteRenderer[] dots;
    private LineRenderer clock;
    private FloatingText hint;

    // ------------------------------------------------------------------ used by other scripts

    /// <summary>True while this ball is held in slow motion, waiting for a tap.</summary>
    public static bool Holds(BouncingBall b) { return Instance != null && Instance.Aiming && Instance.ball == b; }
    public static bool ShowsPathFor(BouncingBall b) { return Holds(b) && Instance.HasTarget; }

    /// <summary>
    /// The ball touched Sealy before the slow motion could start (the reach is short and the ball is fast): start it now
    /// instead of bouncing. False when it can't start (Sealy is swimming, it is off, or it was used a moment ago): bounce.
    /// </summary>
    public static bool StartOnTouch(BouncingBall b)
    {
        if (Instance == null || Instance.Aiming || !b.IsLoose || !Instance.MayStart()) return false;
        Instance.Begin(b);
        Instance.touched = true;
        return true;
    }

    /// <summary>The ball touched Sealy while it was held: if no tap comes, the normal bounce happens afterwards.</summary>
    public static void TouchedWhileHeld() { if (Instance != null) Instance.touched = true; }

    /// <summary>Stop aiming and give time back (the power-up list is about to slow time itself).</summary>
    public static void Cancel() { if (Instance != null && Instance.Aiming) Instance.Stop(); }

    public static bool Press(PointerEventData data) { return Instance != null && Instance.PressAt(data.pointerId, ToWorld(data.position)); }
    public static bool Drag(PointerEventData data) { return Instance != null && Instance.DragTo(data.pointerId, ToWorld(data.position)); }
    public static bool Lift(PointerEventData data) { return Instance != null && Instance.LiftUp(data.pointerId); }

    private static Vector2 ToWorld(Vector2 screen)
    {
        var cam = Camera.main;
        return cam != null ? (Vector2)cam.ScreenToWorldPoint(screen) : Vector2.zero;
    }

    // ------------------------------------------------------------------ finger

    public bool PressAt(int id, Vector2 world)
    {
        if (!Aiming || held) return false;
        float water;
        if (PlayArea.TryWaterTop(out water) && world.y < water) return false;   // that press steers Sealy
        held = true;
        pointerId = id;
        Choose(world);
        return true;
    }

    public bool DragTo(int id, Vector2 world)
    {
        if (!Aiming || !held || id != pointerId) return false;
        Choose(world);
        return true;
    }

    public bool LiftUp(int id)
    {
        if (!Aiming || !held || id != pointerId) return false;
        Strike();
        return true;
    }

    private void Choose(Vector2 at)
    {
        // Near an enemy: aim at its middle, so a thumb does not have to be exact.
        var enemy = PowerUps.Runner.NearestEnemy(at);
        if (enemy != null)
        {
            var body = enemy.GetComponent<Collider2D>();
            Vector2 middle = body != null ? (Vector2)body.bounds.center : (Vector2)enemy.transform.position;
            bool on = body != null && body.bounds.Contains(new Vector3(at.x, at.y, body.bounds.center.z));
            if (on || Vector2.Distance(middle, at) < SnapToEnemy) at = middle;
        }

        bool moved;
        at = PlayArea.Clamp(at, 0.3f, out moved);
        float water;
        if (PlayArea.TryWaterTop(out water)) at.y = Mathf.Max(at.y, water + 0.3f);

        if (!HasTarget) GameAudio.Play("ui_click", 0.6f, 0f);
        HasTarget = true;
        if (hint != null) Destroy(hint.gameObject);   // read and understood: don't cover the target
        Target = at;
        velocity = Way(ball.transform.position, at, ball.HitSpeed, ball.Gravity, normalStep, Flow.Wind, out flight, out lofted);
    }

    /// <summary>
    /// VelocityTo, but when a ledge (or anything else solid) is in the way of the flattest arc, the first arc that gets
    /// past it: softer or harder, low or high and down from above. Nothing gets past: the flattest one.
    /// </summary>
    public static Vector2 Way(Vector2 from, Vector2 to, float speed, float gravity, float step, float wind, out float time, out bool over)
    {
        over = false;
        Vector2 flat = VelocityTo(from, to, speed, gravity, step, wind, out time);
        Vector2 pull = new Vector2(wind, gravity), d = to - from;
        float a = pull.sqrMagnitude * 0.25f;
        if (a < 0.0001f || d.sqrMagnitude < 0.01f || IsClear(from, to, flat, pull, time)) return flat;

        // Better a ball the player can see all the way; only if there is no such arc, one that leaves the screen at the top.
        var cam = Camera.main;
        float roof = cam != null ? cam.transform.position.y + cam.orthographicSize - 0.3f : float.MaxValue;
        for (int n = 0; n < OtherStrengths.Length * 2; n++)
        {
            float s = speed * OtherStrengths[n % OtherStrengths.Length];
            float b = -Vector2.Dot(d, pull) - s * s, inside = b * b - 4f * a * d.sqrMagnitude;
            if (b >= 0f || inside < 0f) continue;
            for (int high = 0; high < 2; high++)
            {
                float t = Mathf.Sqrt((-b + (high == 0 ? -1f : 1f) * Mathf.Sqrt(inside)) / (2f * a));
                Vector2 v = d / t - 0.5f * (t + step) * pull;
                bool seen = v.y <= 0f || from.y + v.y * v.y / (-2f * gravity) < roof;
                if (seen != n < OtherStrengths.Length || !IsClear(from, to, v, pull, t)) continue;
                time = t;
                over = true;
                return v;
            }
        }
        return flat;
    }

    // Closest to a normal hit first. Soft ones matter: a hard lob hits the ceiling.
    private static readonly float[] OtherStrengths = { 1f, 0.95f, 0.9f, 1.1f, 0.85f, 0.8f, 1.2f, 0.75f, 0.7f, 1.3f, 0.65f, 0.6f, 1.45f, StrongestKick };

    /// <summary>True when a ball with this speed reaches the target without touching a wall, a ledge or a bumper first.</summary>
    public static bool IsClear(Vector2 from, Vector2 to, Vector2 velocity, Vector2 pull, float time)
    {
        const float step = 0.03f, radius = 0.26f, close = 0.12f;
        int enemies = LayerMask.NameToLayer("EnemyDamageable"), solid = 1 << LayerMask.NameToLayer("Wall") | 1 << enemies;
        Vector2 p = from;
        for (float t = step; t < time + step; t += step)
        {
            if ((p - to).sqrMagnitude < close * close) return true;
            Vector2 next = from + velocity * t + 0.5f * t * t * pull, move = next - p;
            var hit = Physics2D.CircleCast(p, radius, move, move.magnitude, solid);
            if (hit.collider != null && hit.collider.gameObject.layer == enemies) return true;
            if (hit.collider != null && Vector2.Dot(move, hit.normal) < 0f) return false;
            p = next;
        }
        return true;
    }

    /// <summary>
    /// The speed and direction that carry the ball from one point through another under gravity, by the flatter of the
    /// two possible arcs. A target too far for a normal hit is struck harder, up to StrongestKick.
    /// </summary>
    public static Vector2 VelocityTo(Vector2 from, Vector2 to, float speed, float gravity, float step)
    {
        float time;
        return VelocityTo(from, to, speed, gravity, step, 0f, out time);
    }

    /// <summary>The same with wind: a steady push to the side while the ball flies.</summary>
    public static Vector2 VelocityTo(Vector2 from, Vector2 to, float speed, float gravity, float step, float wind, out float time)
    {
        time = 0f;
        Vector2 d = to - from;
        if (d.sqrMagnitude < 0.0001f) return Vector2.up * speed;
        float g = -gravity;
        if (g < 0.01f) return d.normalized * speed;

        Vector2 pull = new Vector2(wind, gravity);
        float a = pull.sqrMagnitude * 0.25f, c = d.sqrMagnitude;
        // Physics moves in steps, which drops the ball a touch more than the exact curve: aim that much higher.
        Vector2 correction = -0.5f * step * pull;
        for (float s = speed; s <= speed * StrongestKick + 0.001f; s += speed * 0.05f)
        {
            float b = -Vector2.Dot(d, pull) - s * s;
            float inside = b * b - 4f * a * c;
            if (b >= 0f || inside < 0f) continue;
            float t = Mathf.Sqrt((-b - Mathf.Sqrt(inside)) / (2f * a));
            time = t;
            return d / t - 0.5f * t * pull + correction;
        }
        // Out of reach even so: the strongest strike along the best arc.
        float best = Mathf.Sqrt(Mathf.Sqrt(c / a));
        time = best;
        return (d / best - 0.5f * best * pull).normalized * speed * StrongestKick;
    }

    // ------------------------------------------------------------------ start and stop

    private void Awake() { Instance = this; }

    private void OnDestroy()
    {
        // Level changed while aiming: never leave the next one in slow motion.
        if (Aiming && Mathf.Approximately(Time.timeScale, SlowTime)) Time.timeScale = 1f;
        RestoreStep();
        if (hint != null) Destroy(hint.gameObject);
        if (look != null) Destroy(look.gameObject);
        if (Instance == this) Instance = null;
    }

    private void Update()
    {
        if (sealy == null) sealy = PlayerMovement.FindMain();

        if (Aiming)
        {
            // Pause, a win or the boss intro stopped time meanwhile: it is theirs to restart.
            if (Time.timeScale <= 0f || !CanAim() || ball == null || !ball.isActiveAndEnabled) { Stop(); return; }
            // A hit's short freeze ended while aiming: stay slow.
            if (!Mathf.Approximately(Time.timeScale, SlowTime)) SetSlow();
            if (Time.unscaledTime >= endsAt) { if (HasTarget) Strike(); else LetGo(); return; }
            Draw();
            return;
        }

        if (!MayStart()) return;
        var near = ComingBall();
        if (near != null) Begin(near);
    }

    private bool MayStart()
    {
        var mode = Lesson.Aim ?? Setting;
        if (mode == Mode.Off || Time.unscaledTime < readyAt || Time.timeScale < 0.9f || !CanAim()) return false;
        return mode != Mode.Air || sealy.InAir;
    }

    private bool CanAim()
    {
        return sealy != null && sealy.isActiveAndEnabled && !sealy.Stunned && !SealAbilities.IsBusy && !TapReceiver.gameInputBlocked
            && PlayerManagerScript.Instance != null;
    }

    // The nearest ball in reach that is getting closer to Sealy. One flying away (just hit) does not count.
    private BouncingBall ComingBall()
    {
        BouncingBall best = null;
        float bestDistance = Reach;
        Vector2 me = sealy.transform.position;
        foreach (var b in BouncingBall.All)
        {
            if (b == null || !b.isActiveAndEnabled || !b.IsLoose) continue;
            Vector2 to = (Vector2)b.transform.position - me;
            if (to.magnitude >= bestDistance) continue;
            if (Vector2.Dot(to, b.Velocity - sealy.MoveVelocity) > -0.5f) continue;
            best = b;
            bestDistance = to.magnitude;
        }
        return best;
    }

    private void Begin(BouncingBall near)
    {
        ball = near;
        Aiming = true;
        HasTarget = held = touched = false;
        before = Time.timeScale;
        normalStep = Time.fixedDeltaTime;
        slowed = true;
        SetSlow();
        endsAt = Time.unscaledTime + AimSeconds;
        GameAudio.Play("bubbles", 0.7f, 0f, 0.6f);
        SealyHaptics.Tap(0.4f);

        int seen = PlayerPrefs.GetInt("sealy.kickaim.seen", 0);
        if (seen < HintTimes && Lesson.Aim == null)      // the lesson has its own words
        {
            PlayerPrefs.SetInt("sealy.kickaim.seen", seen + 1);
            Vector3 at = ball.transform.position + Vector3.up * 1.1f;
            Rect area;
            if (PlayArea.TryGet(out area)) at.x = Mathf.Clamp(at.x, area.xMin + 1.7f, area.xMax - 1.7f);
            hint = Juice.Hint(at, "TAP TO AIM!", new Color(1f, 0.84f, 0.25f), 1f, AimSeconds);
        }
        Draw();
    }

    private void SetSlow()
    {
        // Smaller physics steps while time is slow, so the ball still moves smoothly.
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
        Aiming = HasTarget = held = false;
        if (Mathf.Approximately(Time.timeScale, SlowTime)) Time.timeScale = before;
        RestoreStep();
        readyAt = Time.unscaledTime + Rest;
        if (look != null) look.gameObject.SetActive(false);
        if (hint != null) Destroy(hint.gameObject);
    }

    /// <summary>The lesson: the time to choose does not run out.</summary>
    public void HoldTime() { if (Aiming) endsAt = Time.unscaledTime + AimSeconds; }

    // No tap in time: the ball goes on by itself, and bounces off Sealy if it had already reached Sealy.
    private void LetGo()
    {
        bool bounce = touched;
        Stop();
        if (bounce) ball.HitBySeal(sealy.transform.position, sealy.MoveVelocity);
    }

    private void Strike()
    {
        Vector2 v = velocity;
        Stop();
        Kicks++;
        SquishySealy.Strike((Vector2)(ball.transform.position - sealy.transform.position), v);
        ball.Kick(v, sealy);
        SealyHaptics.Buzz(0.08f, 0.8f);
    }

    // ------------------------------------------------------------------ what the player sees

    private void Draw()
    {
        if (look == null) Build();
        look.gameObject.SetActive(true);
        Vector3 at = ball.transform.position;
        float left = Mathf.Clamp01((endsAt - Time.unscaledTime) / AimSeconds);
        Color gold = new Color(1f, 0.84f, 0.25f);

        var cam = Camera.main;
        if (cam != null)
        {
            float tall = cam.orthographicSize * 2.4f;
            sheet.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            sheet.transform.localScale = new Vector3(tall * Mathf.Max(1f, cam.aspect), tall, 1f);
        }
        sheet.color = new Color(0.03f, 0.08f, 0.25f, 0.3f * Mathf.Clamp01((1f - left) * 12f));

        // A ring round the ball that runs out like a clock.
        int points = Mathf.Max(2, Mathf.RoundToInt(48 * left) + 1);
        clock.positionCount = points;
        for (int i = 0; i < points; i++)
        {
            float a = Mathf.PI * 0.5f - Mathf.PI * 2f * left * i / (points - 1);
            clock.SetPosition(i, at + new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0f) * 0.5f);
        }
        clock.startColor = clock.endColor = Color.Lerp(new Color(1f, 0.35f, 0.25f), gold, left * 2f);

        reticle.enabled = reticleDot.enabled = HasTarget;
        float fly = 0f;
        if (HasTarget)
        {
            float beat = 1f + 0.1f * Mathf.Sin(Time.unscaledTime * 10f);
            reticle.transform.position = reticleDot.transform.position = Target;
            reticle.transform.localScale = Vector3.one * 0.6f * beat;
            reticleDot.transform.localScale = Vector3.one * 0.14f;
            fly = Flow.Wind != 0f || lofted ? flight : Mathf.Abs(velocity.x) > 0.5f ? (Target.x - at.x) / velocity.x : FlightTime(at.y);
        }
        // One dot every quarter unit, so a short path is still dotted.
        int used = HasTarget && lofted ? dots.Length : HasTarget ? Mathf.Clamp(Mathf.RoundToInt(Vector2.Distance(at, Target) / 0.26f), 1, dots.Length) : 0;
        for (int i = 0; i < dots.Length; i++)
        {
            dots[i].enabled = i < used;
            if (i >= used) continue;
            float t = fly * (i + 1) / (used + 1);
            dots[i].transform.position = (Vector2)at + velocity * t + new Vector2(Flow.Wind, ball.Gravity) * (0.5f * t * t);
            dots[i].transform.localScale = Vector3.one * 0.12f;
        }
    }

    // Straight up or down: when the ball first reaches the target's height.
    private float FlightTime(float fromY)
    {
        float g = -ball.Gravity, up = Target.y - fromY;
        if (g < 0.01f) return Mathf.Abs(up) / Mathf.Max(0.1f, Mathf.Abs(velocity.y));
        float inside = Mathf.Max(0f, velocity.y * velocity.y - 2f * g * up);
        return velocity.y > 0f ? (velocity.y - Mathf.Sqrt(inside)) / g : (velocity.y + Mathf.Sqrt(inside)) / g;
    }

    private void Build()
    {
        look = new GameObject("Kick Aim Look").transform;
        var tex = new Texture2D(1, 1);
        tex.SetPixel(0, 0, Color.white);
        tex.Apply();
        sheet = Part("Sheet", Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f), 460);
        Color gold = new Color(1f, 0.84f, 0.25f);
        dots = new SpriteRenderer[Dots];
        for (int i = 0; i < Dots; i++) { dots[i] = Part("Dot", SealyShapes.Circle, 473); dots[i].color = gold; }
        reticle = Part("Target", SealyShapes.Ring, 474);
        reticle.color = gold;
        reticleDot = Part("Target Middle", SealyShapes.Circle, 474);
        reticleDot.color = Color.white;

        clock = new GameObject("Clock").AddComponent<LineRenderer>();
        clock.transform.SetParent(look, false);
        clock.sharedMaterial = reticle.sharedMaterial;
        clock.useWorldSpace = true;
        clock.startWidth = clock.endWidth = 0.09f;
        clock.numCapVertices = 4;
        clock.sortingOrder = 475;
    }

    private SpriteRenderer Part(string name, Sprite sprite, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(look, false);
        r.sprite = sprite;
        r.sortingOrder = order;
        return r;
    }
}
