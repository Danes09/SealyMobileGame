using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// The abilities of Secelia and Tuf during a level. They cost nothing to use and get ready again by themselves.
///   AIR LEAP      in the air, tap above the water: she shoots straight there. Once per leap, no slow motion.
///                 (While the ball is held in slow motion the tap aims the ball instead: KickAim takes it first.)
///   QUICK ESCAPE  tap its button; for a few seconds a crate, spear, bomb or mine that hits her does no damage. Time slows
///                 and a tap picks where she jumps. One button for the air, one for the water.
///   BODY SLAM     (Tuf) tap its button: Tuf jumps, crashes down on the water and a wave hits every enemy it reaches.
///   HEAVY HIT     (Tuf) tap its button: for a few seconds the ball does more damage, and swimming costs much more energy.
///                 It ends early when the energy is gone.
///   CRATE THROW   (Tuf) no button: when it is ready and a crate hits Tuf, it does no damage. Time slows and a tap throws it.
/// The buttons, rings and first-use guide are in SealHud. Added to every level by PowerUps; does nothing for Sealy.
/// </summary>
public class SealAbilities : MonoBehaviour
{
    public const float SlowTime = 0.04f;
    public const float ChooseSeconds = 1.5f;       // real seconds to tap; after that she jumps away from what hit her
    public const float LeapSpeed = 11f, EscapeSpeed = 12f, EscapeReach = 3f;
    private const float SafeAfter = 0.6f;          // seconds nothing hurts her after an escape
    public const float SlamHeight = 1.7f;          // how far above the water Tuf turns round
    private const float SlamSpeed = 17f, WaveSeconds = 0.35f;
    public const float HeavyMinimum = 10f;         // energy needed to start a heavy hit

    public static SealAbilities Instance { get; private set; }

    /// <summary>True while time is slow and a tap picks where she jumps.</summary>
    public static bool IsChoosing { get { return Instance != null && Instance.Choosing; } }
    /// <summary>True when something hitting her right now would do no harm (for the hit effects).</summary>
    public static bool Covers
    {
        get
        {
            if (Instance == null) return false;
            return IsBusy || Time.time < Instance.safeUntil || (Instance.sealy != null && Instance.dodges[(int)Instance.EscapeHere] > 0);
        }
    }

    /// <summary>True while time is slow for a choice, or Tuf is slamming: the ball aim waits.</summary>
    public static bool IsBusy { get { return Instance != null && (Instance.Choosing || Instance.Slamming); } }
    /// <summary>Extra damage of the ball while a heavy hit is on.</summary>
    public static float ExtraBallDamage { get { return Instance != null && Instance.heavy ? Seals.Value(Seals.Ability.HeavyHit, Seals.Track.Stronger) : 0f; } }
    /// <summary>Swimming costs this many times the energy.</summary>
    public static float SwimEnergy { get { return Instance != null && Instance.heavy ? 6f : 1f; } }

    public bool Choosing { get; private set; }
    /// <summary>The choice is where to throw a crate, not where to jump.</summary>
    public bool Throwing { get; private set; }
    public bool Slamming { get { return slam != Slam.Off; } }
    /// <summary>Slamming, or just landed: texts wait until the wave is seen.</summary>
    public bool SlamShowing { get { return Slamming || Time.time - waveStart < 1.2f; } }
    public int Slams { get; private set; }
    public int SlamHits { get; private set; }
    public int Throws { get; private set; }
    public int ThrowHits { get; private set; }
    public int Leaps { get; private set; }
    public int Escapes { get; private set; }

    private PlayerMovement sealy;
    private bool wasInAir, leapt;
    private static readonly int Count = System.Enum.GetValues(typeof(Seals.Ability)).Length;
    private readonly float[] onUntil = new float[Count], readyAt = new float[Count];
    private readonly int[] dodges = new int[Count];
    private float safeUntil, chooseEnds, before = 1f, normalStep;
    private Vector2 threat;
    private bool slowed;

    private enum Slam { Off, Rise, Hang, Fall }
    private Slam slam;
    private float slamSince, slamX;
    private Vector2 waveAt;
    private float waveStart = -10f;
    private bool waveOver = true;
    private readonly HashSet<EnemyManagerScript> waveHit = new HashSet<EnemyManagerScript>();
    private bool heavy;
    private SpriteRenderer held;
    private readonly List<SpriteRenderer> glows = new List<SpriteRenderer>();

    private SpriteRenderer sheet, bubble;
    private LineRenderer clock, wave;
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
    public float Left(Seals.Ability a) { return a == Seals.Ability.HeavyHit ? (heavy ? Mathf.Max(0f, onUntil[(int)a] - Time.time) : 0f) : dodges[(int)a] > 0 ? Mathf.Max(0f, onUntil[(int)a] - Time.time) : 0f; }
    // For the lesson in level 4: no waiting, an escape stays on until it is used, and the time to tap does not run out.
    public void Refresh(Seals.Ability a) { readyAt[(int)a] = 0f; }
    public void Keep(Seals.Ability a) { if (dodges[(int)a] > 0) onUntil[(int)a] = Time.time + Seals.Value(a, Seals.Track.Longer); }
    public void HoldChoice() { if (Choosing) chooseEnds = Time.unscaledTime + ChooseSeconds; }

    public int EscapesLeft(Seals.Ability a) { return dodges[(int)a]; }
    /// <summary>Seconds until an ability can be used again.</summary>
    public float Wait(Seals.Ability a) { return Mathf.Max(0f, readyAt[(int)a] - Time.time); }
    public bool CanLeap { get { return sealy != null && Seals.Has(Seals.Ability.AirLeap) && sealy.InAir && !leapt && !sealy.Stunned && !sealy.Dashing && Wait(Seals.Ability.AirLeap) <= 0f && Running; } }

    private Seals.Ability EscapeHere { get { return sealy.InAir ? Seals.Ability.EscapeAir : Seals.Ability.EscapeWater; } }
    private static bool Running { get { return Time.timeScale > 0.5f && !TapReceiver.gameInputBlocked && PlayerManagerScript.Instance != null; } }

    // ------------------------------------------------------------------ the tap

    public bool PressAt(Vector2 world)
    {
        if (Choosing) { if (Throwing) Throw(world); else Escape(world); return true; }
        float water;
        if (!CanLeap || !PlayArea.TryWaterTop(out water) || world.y < water + 0.1f) return false;   // that press steers
        return AirLeap(world);
    }

    private bool AirLeap(Vector2 to)
    {
        if (!sealy.Dash(Inside(to), LeapSpeed, Seals.Value(Seals.Ability.AirLeap, Seals.Track.Stronger))) return false;
        leapt = true;
        Leaps++;
        readyAt[(int)Seals.Ability.AirLeap] = Time.time + Seals.Recharge(Seals.Ability.AirLeap);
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
        GameAudio.Play("jump", 0.8f, 0f);
        SealyHaptics.Tap(0.6f);
    }

    // ------------------------------------------------------------------ quick escape

    /// <summary>The ability's button. False while it is on, not ready, or time is stopped.</summary>
    public bool Activate(Seals.Ability a)
    {
        if (!Seals.HasButton(a) || !Seals.Has(a) || !Running || dodges[(int)a] > 0 || Wait(a) > 0f) return false;
        if (a == Seals.Ability.BodySlam) return StartSlam();
        if (a == Seals.Ability.HeavyHit) return StartHeavy();
        dodges[(int)a] = Mathf.RoundToInt(Seals.Value(a, Seals.Track.Stronger));
        onUntil[(int)a] = Time.time + Seals.Value(a, Seals.Track.Longer);
        GameAudio.Play("unlock", 0.8f, 0f);
        SealyHaptics.Tap(0.5f);
        return true;
    }

    private void End(Seals.Ability a)
    {
        dodges[(int)a] = 0;
        readyAt[(int)a] = Time.time + Seals.Recharge(a);
    }

    private bool TryDodge(Vector2 from)
    {
        if (sealy == null || PlayerManagerScript.Instance == null || PlayerManagerScript.Instance.isInvulnerable) return false;
        if (Choosing || Slamming || Time.time < safeUntil) return true;
        if (dodges[(int)EscapeHere] <= 0) return false;

        BeginChoice(from, false);
        return true;
    }

    private void BeginChoice(Vector2 from, bool throwing)
    {
        // The ball aim and the power-up list slow time too: hand back normal speed first.
        KickAim.Cancel();
        if (PowerMenu.Instance != null) PowerMenu.Instance.Close();
        threat = from;
        Choosing = true;
        Throwing = throwing;
        before = Time.timeScale >= 0.4f ? Time.timeScale : 1f;
        normalStep = Time.fixedDeltaTime;
        slowed = true;
        SetSlow();
        chooseEnds = Time.unscaledTime + ChooseSeconds;
        Juice.Ring(from, 0.9f, 0.35f, new Color(1f, 1f, 1f, 0.9f));
        GameAudio.Play("bubbles", 0.7f, 0f, 0.6f);
        SealyHaptics.Tap(0.7f);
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

    // ------------------------------------------------------------------ body slam

    private bool StartSlam()
    {
        float water;
        if (sealy == null || sealy.Stunned || sealy.Dashing || Slamming || !PlayArea.TryWaterTop(out water)) return false;
        Vector2 at = Inside(sealy.transform.position);
        slamX = at.x;
        readyAt[(int)Seals.Ability.BodySlam] = Time.time + Seals.Recharge(Seals.Ability.BodySlam);
        float top = water + SlamHeight;
        if (at.y > top - 0.3f) Next(Slam.Hang);
        else { sealy.Dash(new Vector2(slamX, top), LeapSpeed, 99f); Next(Slam.Rise); }
        Whoosh(Seals.Ability.BodySlam);
        return true;
    }

    private void Next(Slam step) { slam = step; slamSince = Time.time; }

    private void MoveSlam()
    {
        float water;
        // The level moves up, or the game ended: forget it.
        if (TapReceiver.gameInputBlocked || PlayerManagerScript.Instance == null || !PlayArea.TryWaterTop(out water)) { slam = Slam.Off; return; }
        float since = Time.time - slamSince;
        if (slam == Slam.Rise && (!sealy.Dashing || since > 1f)) Next(Slam.Hang);
        else if (slam == Slam.Hang && since > 0.1f)
        {
            sealy.Dash(new Vector2(slamX, water - 0.7f), SlamSpeed, 99f, true);
            Next(Slam.Fall);
        }
        // Something in the way (a cage, a penguin): the wave comes from there.
        else if (slam == Slam.Fall && (!sealy.InAir || sealy.transform.position.y < water + 0.1f || since > 0.6f))
        {
            slam = Slam.Off;
            Splash(new Vector2(sealy.transform.position.x, Mathf.Max(water, sealy.transform.position.y - 0.4f)));
        }
    }

    private void Splash(Vector2 at)
    {
        Slams++;
        Seals.SetLearned(Seals.Ability.BodySlam, true);
        readyAt[(int)Seals.Ability.BodySlam] = Time.time + Seals.Recharge(Seals.Ability.BodySlam);
        safeUntil = Time.time + 0.4f;
        waveAt = at;
        waveStart = Time.time;
        waveHit.Clear();
        waveOver = false;
        SquishySealy.Poke(-0.45f);
        Juice.WaterEnter(at);
        Juice.Ring(at, 2.2f, 0.3f, Color.white);
        Juice.Shake(0.22f, 0.3f);
        GameAudio.Play("impact_big", 0.9f, 0f);
        SealyHaptics.Buzz(0.15f, 1f);
    }

    // The wave grows from where Tuf landed and hits each enemy when it gets there. It counts the distance to the enemy's
    // body, not its row, so enemies may stand or walk anywhere.
    private void MoveWave()
    {
        float t = (Time.time - waveStart) / WaveSeconds;
        if (waveOver) return;
        waveOver = t >= 1f || TapReceiver.gameInputBlocked;      // the last step always counts at full reach, also on a slow phone
        if (TapReceiver.gameInputBlocked) return;
        float reach = Seals.Value(Seals.Ability.BodySlam, Seals.Track.Longer), now = reach * Mathf.Clamp01(t);
        foreach (var e in Enemies())
        {
            if (waveHit.Contains(e) || Distance(e, waveAt) > now) continue;
            waveHit.Add(e);
            SlamHits++;
            e.EnemyIsHit(Seals.Value(Seals.Ability.BodySlam, Seals.Track.Stronger));
        }
    }

    // ------------------------------------------------------------------ enemies

    /// <summary>Every enemy that can be hit now: alive and on the screen.</summary>
    private static List<EnemyManagerScript> Enemies()
    {
        var list = new List<EnemyManagerScript>();
        var cam = Camera.main;
        foreach (var e in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
        {
            if (e.enemyHealth <= 0f || e.GetComponentInParent<EnemyFall>() != null) continue;
            if (cam != null)
            {
                Vector2 v = cam.WorldToViewportPoint(e.transform.position);
                if (v.x < 0f || v.x > 1f || v.y < 0f || v.y > 1f) continue;
            }
            list.Add(e);
        }
        return list;
    }

    private static Bounds Body(EnemyManagerScript e)
    {
        var c = e.GetComponent<Collider2D>();
        return c != null && c.enabled ? c.bounds : new Bounds(e.transform.position, Vector3.one * 0.6f);
    }

    public static float Distance(EnemyManagerScript e, Vector2 from)
    {
        var b = Body(e);
        return Vector2.Distance(from, b.ClosestPoint(new Vector3(from.x, from.y, b.center.z)));
    }

    // ------------------------------------------------------------------ heavy hit

    private bool StartHeavy()
    {
        var hero = PlayerManagerScript.Instance;
        if (heavy) return false;
        if (hero.playerEnergy < HeavyMinimum)
        {
            Juice.Text(sealy.transform.position + Vector3.up * 0.9f, "NO ENERGY", new Color(1f, 0.85f, 0.3f), 0.9f);
            return false;
        }
        heavy = true;
        onUntil[(int)Seals.Ability.HeavyHit] = Time.time + Seals.Value(Seals.Ability.HeavyHit, Seals.Track.Longer);
        GameAudio.Play("unlock", 0.8f, 0f);
        SealyHaptics.Tap(0.5f);
        return true;
    }

    private void EndHeavy()
    {
        heavy = false;
        Seals.SetLearned(Seals.Ability.HeavyHit, true);
        readyAt[(int)Seals.Ability.HeavyHit] = Time.time + Seals.Recharge(Seals.Ability.HeavyHit);
    }

    // ------------------------------------------------------------------ crate throw

    /// <summary>
    /// A crate is about to hurt the seal. True: Tuf caught it, and time slows to choose where to throw it (the caller removes the crate).
    /// </summary>
    public static bool Catch(GameObject crate) { return Instance != null && Instance.TryCatch(crate); }

    private bool TryCatch(GameObject crate)
    {
        if (sealy == null || !Seals.Has(Seals.Ability.CrateThrow) || Choosing || Slamming || Time.time < safeUntil
            || Wait(Seals.Ability.CrateThrow) > 0f || TapReceiver.gameInputBlocked || Time.timeScale <= 0f || PlayerManagerScript.Instance == null) return false;
        SpriteRenderer look = null;
        // The crate has a plain square under its picture: take the picture.
        foreach (var r in crate.GetComponentsInChildren<SpriteRenderer>()) if (r.name == "Crate Sprite" && r.sprite != null) look = r;
        if (look == null) return false;
        if (sheet == null) Build();
        held = Part("Caught Crate", look.sprite, 472);
        held.transform.localScale = look.transform.lossyScale;
        held.transform.position = crate.transform.position;
        BeginChoice(crate.transform.position, true);
        return true;
    }

    private void Throw(Vector2 to)
    {
        var crate = held;
        held = null;                    // from here on it flies by itself
        Stop();
        Throws++;
        safeUntil = Time.time + SafeAfter;
        readyAt[(int)Seals.Ability.CrateThrow] = Time.time + Seals.Recharge(Seals.Ability.CrateThrow);
        Seals.SetLearned(Seals.Ability.CrateThrow, true);
        if (crate == null) return;

        // Close to an enemy is good enough, so a thumb does not have to be exact.
        EnemyManagerScript goal = null;
        float best = 0.9f;
        foreach (var e in Enemies())
        {
            float d = Distance(e, to);
            if (d < best) { best = d; goal = e; }
        }
        var fly = crate.gameObject.AddComponent<ThrownCrate>();
        fly.owner = this;
        fly.goal = goal;
        Vector2 aim = goal != null ? (Vector2)Body(goal).center : to;
        Vector2 way = aim - (Vector2)crate.transform.position;
        fly.way = way.sqrMagnitude < 0.01f ? Vector2.up : way.normalized;
        fly.damage = Seals.Value(Seals.Ability.CrateThrow, Seals.Track.Stronger);
        SquishySealy.Poke(0.35f);
        GameAudio.Play("ball_hit", 0.8f, 0f);
        SealyHaptics.Tap(0.7f);
    }

    // No tap in time: at the nearest enemy, or straight up.
    private Vector2 NearestTarget()
    {
        var e = PowerUps.Runner.NearestEnemy(sealy.transform.position);
        return e != null ? (Vector2)Body(e).center : (Vector2)sealy.transform.position + Vector2.up * 3f;
    }

    private static void Break(SpriteRenderer crate)
    {
        if (crate == null) return;
        LevelArt.CrateBreak(crate.transform.position, crate.bounds.size.x * 1.1f);
        GameAudio.Play("crate_break", 0.8f);
        Destroy(crate.gameObject);
    }

    /// <summary>Flies straight, follows the enemy it was thrown at, and breaks on the first enemy or wall it reaches.</summary>
    private class ThrownCrate : MonoBehaviour
    {
        public SealAbilities owner;
        public EnemyManagerScript goal;
        public Vector2 way;
        public float damage;
        private float age;

        private void Update()
        {
            age += Time.deltaTime;
            var picture = GetComponent<SpriteRenderer>();
            Vector2 at = transform.position;
            if (goal != null && goal.enemyHealth > 0f)
            {
                Vector2 to = (Vector2)Body(goal).center - at;
                if (to.sqrMagnitude > 0.01f) way = to.normalized;
            }
            at += way * 13f * Time.deltaTime;
            transform.position = new Vector3(at.x, at.y, 0f);
            transform.Rotate(0f, 0f, -540f * Time.deltaTime);

            bool outside = false;
            Rect area;
            if (PlayArea.TryGet(out area)) outside = !area.Contains(at);
            if (age > 1.5f || outside || TapReceiver.gameInputBlocked) { Break(picture); return; }
            foreach (var e in Enemies())
            {
                if (Distance(e, at) > 0.25f) continue;
                if (owner != null) owner.ThrowHits++;
                e.EnemyIsHit(damage);
                Break(picture);
                return;
            }
        }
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
        Choosing = Throwing = false;
        if (held != null) { Break(held); held = null; }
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
            else if (Time.unscaledTime >= chooseEnds) { if (Throwing) Throw(NearestTarget()); else Escape(Away()); }
            else if (!Mathf.Approximately(Time.timeScale, SlowTime)) SetSlow();   // a hit's short freeze ended: stay slow
        }
        else
        {
            foreach (var a in new[] { Seals.Ability.EscapeAir, Seals.Ability.EscapeWater })
                if (dodges[(int)a] > 0 && Time.time >= onUntil[(int)a]) End(a);
        }
        if (Slamming) MoveSlam();
        MoveWave();
        if (heavy)
        {
            bool empty = PlayerManagerScript.Instance != null && PlayerManagerScript.Instance.playerEnergy <= 0f;
            if (empty) Juice.Text(sealy.transform.position + Vector3.up * 0.9f, "OUT OF ENERGY", new Color(1f, 0.85f, 0.3f), 0.9f);
            if (empty || Time.time >= onUntil[(int)Seals.Ability.HeavyHit]) EndHeavy();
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
        DrawWave();
        DrawGlow();

        if (!Choosing) return;
        var cam = Camera.main;
        if (cam != null)
        {
            float tall = cam.orthographicSize * 2.4f;
            sheet.transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            sheet.transform.localScale = new Vector3(tall * Mathf.Max(1f, cam.aspect), tall, 1f);
        }
        sheet.enabled = clock.enabled = true;
        if (held != null)
        {
            // Balanced over Tuf's head until it is thrown.
            Vector3 over = at + Vector3.up * 0.95f;
            held.transform.position = Vector3.MoveTowards(held.transform.position, over, 9f * Time.unscaledDeltaTime);
            held.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.unscaledTime * 9f) * 9f);
        }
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

    // While Tuf jumps: a thin circle shows what the wave will reach. After the landing: the wave itself.
    private void DrawWave()
    {
        float t = (Time.time - waveStart) / WaveSeconds, water;
        bool rolling = t < 1.3f;
        wave.enabled = (Slamming || rolling) && PlayArea.TryWaterTop(out water);
        if (!wave.enabled) return;
        PlayArea.TryWaterTop(out water);
        float reach = Seals.Value(Seals.Ability.BodySlam, Seals.Track.Longer);
        Color c = Seals.Find(Seals.Ability.BodySlam).colour;
        Vector2 middle = Slamming ? new Vector2(slamX, water) : waveAt;
        float radius = Slamming ? reach : reach * Mathf.Clamp01(t);
        wave.startWidth = wave.endWidth = Slamming ? 0.06f : 0.24f;
        c = Slamming ? new Color(1f, 1f, 1f, 0.45f) : new Color(Mathf.Lerp(1f, c.r, t), Mathf.Lerp(1f, c.g, t), Mathf.Lerp(1f, c.b, t), Mathf.Clamp01((1.3f - t) * 2f) * 0.9f);
        wave.startColor = wave.endColor = c;
        const int n = 64;
        wave.positionCount = n;
        for (int i = 0; i < n; i++)
        {
            float a = Mathf.PI * 2f * i / n;
            wave.SetPosition(i, new Vector3(middle.x + Mathf.Cos(a) * radius, middle.y + Mathf.Sin(a) * radius, 0f));
        }
    }

    private static Sprite SoftLight()
    {
        var config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
        return config != null && config.soft != null ? config.soft : SealyShapes.Circle;
    }

    // A hot glow behind every ball while it hits harder.
    private void DrawGlow()
    {
        int n = heavy ? BouncingBall.All.Count : 0;
        while (glows.Count < n) glows.Add(Part("Heavy Glow", SoftLight(), 0));
        for (int i = 0; i < glows.Count; i++)
        {
            var ball = i < n ? BouncingBall.All[i] : null;
            glows[i].enabled = ball != null;
            if (ball == null) continue;
            var picture = ball.GetComponentInChildren<SpriteRenderer>();
            if (picture != null) { glows[i].sortingLayerID = picture.sortingLayerID; glows[i].sortingOrder = picture.sortingOrder - 1; }
            float left = onUntil[(int)Seals.Ability.HeavyHit] - Time.time;
            float a = left < 1.5f && Mathf.Repeat(left * 6f, 1f) < 0.4f ? 0.25f : 1f;
            glows[i].color = new Color(1f, 0.33f, 0.1f, a);
            glows[i].transform.position = ball.transform.position;
            glows[i].transform.localScale = Vector3.one * (1.7f + 0.2f * Mathf.Sin(Time.time * 12f)) / Mathf.Max(0.01f, glows[i].sprite.bounds.size.x);
        }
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

        wave = new GameObject("Slam Wave").AddComponent<LineRenderer>();
        wave.transform.SetParent(transform, false);
        wave.sharedMaterial = bubble.sharedMaterial;
        wave.useWorldSpace = true;
        wave.loop = true;
        wave.sortingOrder = 40;
        wave.enabled = false;

        trail = new GameObject("Leap Trail").AddComponent<TrailRenderer>();
        trail.transform.SetParent(transform, false);
        trail.sharedMaterial = BallSkin.TrailMaterial();
        trail.time = 0.3f;
        trail.minVertexDistance = 0.05f;
        trail.numCapVertices = 6;
        trail.startWidth = 0.5f;
        trail.endWidth = 0f;
        trail.startColor = Seals.Is(Seals.Kind.Tuf) ? new Color(1f, 0.8f, 0.55f, 0.75f) : new Color(1f, 0.72f, 0.82f, 0.75f);
        if (Seals.Is(Seals.Kind.Tuf)) trail.startWidth = 0.75f;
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
