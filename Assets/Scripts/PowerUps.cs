using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Power-ups. The player takes 3 of the 7 into a level (chosen on the seal screen, SealScreen). The POWER button in the
/// corner opens them and slows time while choosing (see PowerMenu). Each works once per level and is back in the next one.
/// Coins buy more uses per level for good, up to 3 (in the ARMOURY, or while choosing).
///   SHIELD      6 s: nothing hurts Sealy (a bubble shows it)
///   MULTI-BALL  10 s: two extra balls
///   FRIEND      12 s: a friend seal swims to the ball and knocks it at the enemies
///   DASH        Sealy rockets into the nearest enemy and hits it himself (2 damage)
///   AIM BALL    10 s: the ball curves towards the nearest enemy
///   POWER BALL  10 s: the ball glows red and does double damage
///   HEAL        +60 health at once
/// </summary>
public static class PowerUps
{
    public enum Kind { Shield, MultiBall, Friend, Dash, AimBall, PowerBall, Heal }

    public class Info
    {
        public Kind kind;
        public string name, about, icon;
        public int price;
        public Color colour;
    }

    public static readonly List<Info> All = new List<Info>
    {
        new Info { kind = Kind.Shield,    name = "SHIELD",     about = "6s: no damage",           icon = "shield",    price = 150, colour = new Color(0.3f, 0.8f, 0.8f) },
        new Info { kind = Kind.MultiBall, name = "MULTI-BALL", about = "10s: 3 balls",            icon = "multiball", price = 200, colour = new Color(0.25f, 0.62f, 0.95f) },
        new Info { kind = Kind.Friend,    name = "FRIEND",     about = "12s: a seal helps",       icon = "friend",    price = 250, colour = new Color(0.33f, 0.78f, 0.36f) },
        new Info { kind = Kind.Dash,      name = "DASH",       about = "Sealy hits an enemy",     icon = "dash",      price = 100, colour = new Color(1f, 0.6f, 0.2f) },
        new Info { kind = Kind.AimBall,   name = "AIM BALL",   about = "10s: ball finds enemies", icon = "aim",       price = 150, colour = new Color(0.6f, 0.4f, 0.9f) },
        new Info { kind = Kind.PowerBall, name = "POWER BALL", about = "10s: double damage",      icon = "powerball", price = 200, colour = new Color(0.95f, 0.35f, 0.35f) },
        new Info { kind = Kind.Heal,      name = "HEAL",       about = "+60 health",              icon = "heal",      price = 100, colour = new Color(1f, 0.82f, 0.2f) },
    };

    public static Info Find(Kind k) { return All.Find(i => i.kind == k); }

    // ------------------------------------------------------------------ the three to take along

    public const int Slots = 3, MostUses = 3;
    private const string SlotKey = "sealy.power.slot", UsesKey = "sealy.power.uses.";
    private static readonly Kind[] FirstPick = { Kind.Shield, Kind.MultiBall, Kind.Heal };
    /// <summary>Self-test: these instead of the saved choice.</summary>
    public static Kind[] TestPick;

    public static Kind Slot(int i)
    {
        if (TestPick != null) return TestPick[i];
        if (Lesson.Powers != null) return Lesson.Powers[i];      // lent for the lesson, the saved choice stays
        return (Kind)Mathf.Clamp(PlayerPrefs.GetInt(SlotKey + i, (int)FirstPick[i]), 0, All.Count - 1);
    }

    /// <summary>The slot this power-up is in, or -1.</summary>
    public static int SlotOf(Kind k)
    {
        for (int i = 0; i < Slots; i++) if (Slot(i) == k) return i;
        return -1;
    }

    /// <summary>Puts a power-up in a slot. If it was in another slot, the two change places.</summary>
    public static void Choose(int slot, Kind k)
    {
        var now = new Kind[Slots];
        for (int i = 0; i < Slots; i++) now[i] = Slot(i);
        int other = SlotOf(k);
        if (other >= 0) now[other] = now[slot];
        now[slot] = k;
        for (int i = 0; i < Slots; i++) PlayerPrefs.SetInt(SlotKey + i, (int)now[i]);
        PlayerPrefs.Save();
    }

    // ------------------------------------------------------------------ uses per level

    public static int Uses(Kind k) { return 1 + Mathf.Clamp(PlayerPrefs.GetInt(UsesKey + k, 0), 0, MostUses - 1); }

    /// <summary>Coins for one more use per level, 0 when it has the most.</summary>
    public static int Price(Kind k)
    {
        int have = Uses(k);
        return have >= MostUses ? 0 : Find(k).price * (have == 1 ? 3 : 6);
    }

    public static bool BuyUse(Kind k)
    {
        int price = Price(k);
        if (price <= 0 || !PlayerSave.TrySpend(price)) return false;
        PlayerPrefs.SetInt(UsesKey + k, Uses(k));      // stored as the extra uses
        PlayerPrefs.Save();
        return true;
    }

    /// <summary>Uses in a level of the power-up in this slot, with the bonus of a worn set for the first one.</summary>
    public static int LevelUses(int slot) { return Uses(Slot(slot)) + (slot == 0 ? CosmeticSets.PowerUses : 0); }

    private static readonly List<Kind> taken = new List<Kind>();
    private static readonly Dictionary<Kind, int> usesLeft = new Dictionary<Kind, int>();

    /// <summary>The power-ups in play in this level.</summary>
    public static IList<Kind> Taken { get { return taken; } }
    public static int UsesLeft(Kind k) { int n; return usesLeft.TryGetValue(k, out n) ? n : 0; }

    /// <summary>All uses back: at the start of a level, and every few waves in survival.</summary>
    public static void Refill()
    {
        taken.Clear();
        usesLeft.Clear();
        for (int i = 0; i < Slots; i++)
        {
            Kind k = Slot(i);
            if (taken.Contains(k)) continue;
            taken.Add(k);
            usesLeft[k] = LevelUses(i);
        }
    }

    /// <summary>Extra uses for this level only.</summary>
    public static void Give(Kind k, int n) { usesLeft[k] = UsesLeft(k) + n; }

    private static Sprite[] icons;
    public static Sprite Icon(Kind k)
    {
        if (icons == null) icons = new Sprite[All.Count];
        int i = (int)k;
        if (icons[i] == null)
        {
            icons[i] = Resources.Load<Sprite>("PowerUps/" + Find(k).icon);
            if (icons[i] == null)
            {
                var tex = Resources.Load<Texture2D>("PowerUps/" + Find(k).icon);
                if (tex != null) icons[i] = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            }
        }
        return icons[i];
    }

    // ------------------------------------------------------------------ effects in a level

    private static readonly Dictionary<Kind, float> until = new Dictionary<Kind, float>();

    public static bool IsOn(Kind k) { float t; return until.TryGetValue(k, out t) && Time.time < t; }
    /// <summary>Seconds left of a running power-up (0 when it is off).</summary>
    public static float Left(Kind k) { float t; return until.TryGetValue(k, out t) ? Mathf.Max(0f, t - Time.time) : 0f; }
    /// <summary>How long each power-up lasts. Dash and Heal happen at once.</summary>
    public static float Duration(Kind k)
    {
        switch (k)
        {
            case Kind.Shield: return 6f;
            case Kind.Friend: return 12f;
            case Kind.Dash: return 1f;
            case Kind.Heal: return 0.5f;
            default: return 10f;
        }
    }
    public static float BallDamage { get { return (IsOn(Kind.PowerBall) ? 2f : 1f) + SealAbilities.ExtraBallDamage; } }

    /// <summary>Uses a power-up now. False if it has no use left in this level or is already running.</summary>
    public static bool Use(Kind k)
    {
        if (UsesLeft(k) <= 0 || IsOn(k) || Runner.Instance == null) return false;
        var player = PlayerManagerScript.Instance;
        if (player == null) return false;
        var info = Find(k);
        float seconds = Duration(k);
        if (k == Kind.Dash && Runner.NearestEnemy(player.transform.position) == null) return false;
        until[k] = Time.time + seconds;
        switch (k)
        {
            case Kind.Shield: Runner.Instance.StartCoroutine(Runner.Instance.Shield(seconds)); break;
            case Kind.MultiBall: Runner.Instance.MultiBall(seconds); break;
            case Kind.Friend: Runner.Instance.StartCoroutine(Runner.Instance.Friend(seconds)); break;
            case Kind.Dash: Runner.Instance.StartCoroutine(Runner.Instance.Dash()); break;
            case Kind.PowerBall: Runner.Instance.StartCoroutine(Runner.Instance.Glow(seconds)); break;
            case Kind.Heal:
                player.EditPlayerHealth(true, 60f);
                Juice.ItemCollected(ItemDrop.ITEM_HEAL, player.transform.position);
                break;
        }
        usesLeft[k] = UsesLeft(k) - 1;
        Juice.Text(player.transform.position + Vector3.up * 1.1f, info.name + "!", info.colour, 1f);
        GameAudio.Play("unlock", 0.9f, 0f);
        SealyHaptics.Tap(0.6f);
        return true;
    }

    /// <summary>A shield that costs no use (after CONTINUE, so Sealy is not hit again at once).</summary>
    public static void FreeShield()
    {
        if (Runner.Instance == null || IsOn(Kind.Shield)) return;
        until[Kind.Shield] = Time.time + Duration(Kind.Shield);
        Runner.Instance.StartCoroutine(Runner.Instance.Shield(Duration(Kind.Shield)));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Begin(scene);
        Begin(SceneManager.GetActiveScene());
    }

    private static void Begin(Scene scene)
    {
        until.Clear();
        Refill();
        if (!scene.name.StartsWith("GameLevel") || Object.FindFirstObjectByType<Runner>() != null) return;
        new GameObject("PowerUps").AddComponent<Runner>();
    }

    /// <summary>Runs power-up effects during a level (the button and list are in PowerMenu).</summary>
    public class Runner : MonoBehaviour
    {
        public static Runner Instance;
        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            new GameObject("PowerMenu").AddComponent<PowerMenu>();
            new GameObject("KickAim").AddComponent<KickAim>();
            if (Seals.Find(Seals.Current).abilities.Length == 0) return;
            new GameObject("SealAbilities").AddComponent<SealAbilities>();
            new GameObject("SealHud").AddComponent<SealHud>();
        }

        private void FixedUpdate()
        {
            // AIM BALL: every ball curves gently towards the nearest enemy.
            if (!IsOn(Kind.AimBall)) return;
            foreach (var ball in FindObjectsByType<BouncingBall>(FindObjectsSortMode.None))
            {
                var rb = ball.GetComponent<Rigidbody2D>();
                var enemy = NearestEnemy(ball.transform.position);
                if (rb == null || enemy == null || rb.linearVelocity.sqrMagnitude < 1f) continue;
                Vector2 to = ((Vector2)enemy.transform.position - rb.position).normalized;
                Vector2 v = rb.linearVelocity;
                rb.linearVelocity = Vector3.RotateTowards(v, to * v.magnitude, 3.5f * Time.fixedDeltaTime, 0f);
            }
        }

        public static EnemyManagerScript NearestEnemy(Vector3 from)
        {
            EnemyManagerScript best = null;
            float bestD = float.MaxValue;
            var cam = Camera.main;
            foreach (var e in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
            {
                if (e.enemyHealth <= 0f || e.GetComponentInParent<EnemyFall>() != null) continue;
                if (cam != null)
                {
                    var vp = cam.WorldToViewportPoint(e.transform.position);
                    if (vp.x < 0f || vp.x > 1f || vp.y < 0f || vp.y > 1f) continue;
                }
                float d = (e.transform.position - from).sqrMagnitude;
                if (d < bestD) { bestD = d; best = e; }
            }
            return best;
        }

        private static BouncingBall MainBall()
        {
            foreach (var b in FindObjectsByType<BouncingBall>(FindObjectsSortMode.None))
                if (!b.name.Contains("(extra)")) return b;
            return null;
        }

        public IEnumerator Shield(float seconds)
        {
            var player = PlayerManagerScript.Instance;
            if (player == null) yield break;
            bool wasSafe = player.isInvulnerable;
            player.isInvulnerable = true;
            var bubble = new GameObject("ShieldBubble").AddComponent<SpriteRenderer>();
            bubble.sprite = SealyShapes.Circle;
            bubble.sortingOrder = 38;
            float end = Time.time + seconds;
            while (Time.time < end && player != null)
            {
                bubble.transform.position = player.transform.position;
                float left = end - Time.time;
                float pulse = 1f + 0.06f * Mathf.Sin(Time.time * 6f);
                bubble.transform.localScale = Vector3.one * 1.5f * pulse;
                float a = left < 1.5f && Mathf.Repeat(left * 6f, 1f) < 0.4f ? 0.1f : 0.35f;
                bubble.color = new Color(0.45f, 0.9f, 1f, a);
                yield return null;
            }
            Destroy(bubble.gameObject);
            if (player != null && !wasSafe) player.isInvulnerable = false;
        }

        public void MultiBall(float seconds)
        {
            var ball = MainBall();
            if (ball == null) return;
            var rb = ball.GetComponent<Rigidbody2D>();
            Vector2 v = rb != null && rb.linearVelocity.sqrMagnitude > 1f ? rb.linearVelocity : Vector2.up * ball.HitSpeed;
            foreach (float turn in new[] { -30f, 30f })
            {
                var copy = Instantiate(ball.gameObject, ball.transform.position, ball.transform.rotation);
                copy.name = ball.name + " (extra)";
                var crb = copy.GetComponent<Rigidbody2D>();
                if (crb != null) crb.linearVelocity = Quaternion.Euler(0f, 0f, turn) * v;
                TimedItem.Add(copy, seconds);
            }
            Juice.Ring(ball.transform.position, 1.2f, 0.4f, new Color(0.6f, 0.85f, 1f));
        }

        public IEnumerator Glow(float seconds)
        {
            float end = Time.time + seconds;
            var tinted = new Dictionary<SpriteRenderer, Color>();
            while (Time.time < end)
            {
                foreach (var b in FindObjectsByType<BouncingBall>(FindObjectsSortMode.None))
                    foreach (var sr in b.GetComponentsInChildren<SpriteRenderer>())
                    {
                        if (!tinted.ContainsKey(sr)) tinted[sr] = sr.color;
                        sr.color = Color.Lerp(tinted[sr], new Color(1f, 0.3f, 0.2f), 0.55f + 0.25f * Mathf.Sin(Time.time * 12f));
                    }
                yield return null;
            }
            foreach (var kv in tinted) if (kv.Key != null) kv.Key.color = kv.Value;
        }

        public IEnumerator Dash()
        {
            var player = PlayerManagerScript.Instance;
            var enemy = player != null ? NearestEnemy(player.transform.position) : null;
            if (enemy == null) yield break;
            var move = player.GetComponent<PlayerMovement>() ?? FindFirstObjectByType<PlayerMovement>();
            var rb = move != null ? move.GetComponent<Rigidbody2D>() : null;
            if (rb == null) yield break;
            bool wasSafe = player.isInvulnerable;
            player.isInvulnerable = true;
            move.enabled = false;
            Vector2 start = rb.position;
            float t = 0f;
            while (t < 0.35f && enemy != null && enemy.enemyHealth > 0f)
            {
                t += Time.fixedDeltaTime;
                Vector2 target = enemy.transform.position;
                Vector2 next = Vector2.MoveTowards(rb.position, target, 22f * Time.fixedDeltaTime);
                rb.MovePosition(next);
                Juice.Ring(rb.position, 0.4f, 0.2f, new Color(1f, 0.85f, 0.3f, 0.7f));
                if (Vector2.Distance(next, target) < 0.7f) break;
                yield return new WaitForFixedUpdate();
            }
            if (enemy != null && enemy.enemyHealth > 0f)
            {
                enemy.EnemyIsHit(2f);
                Juice.Text(enemy.transform.position + Vector3.up * 0.6f, "POW!", new Color(1f, 0.85f, 0.3f), 1.2f);
            }
            move.enabled = true;
            rb.linearVelocity = (start - rb.position).normalized * 5f;
            yield return new WaitForSeconds(0.5f);
            if (player != null && !wasSafe) player.isInvulnerable = false;
        }

        public IEnumerator Friend(float seconds)
        {
            var config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
            var friend = new GameObject("FriendSeal").AddComponent<SpriteRenderer>();
            friend.sprite = config != null ? config.sealy : SealyShapes.Circle;
            friend.color = new Color(0.75f, 0.9f, 1f);
            friend.sortingOrder = 36;
            var me = PlayerManagerScript.Instance;
            float size = 1f;
            if (friend.sprite != null) size = 1.0f / Mathf.Max(0.01f, friend.sprite.bounds.size.y);
            friend.transform.localScale = Vector3.one * size;
            friend.transform.position = me != null ? me.transform.position + Vector3.left : Vector3.zero;
            Rect area; bool hasArea = PlayArea.TryGet(out area);
            float end = Time.time + seconds, nextHit = 0f;
            Juice.Text(friend.transform.position + Vector3.up, "FRIEND!", new Color(0.4f, 1f, 0.5f), 1f);
            while (Time.time < end)
            {
                var ball = MainBall();
                if (ball != null)
                {
                    Vector3 to = ball.transform.position + Vector3.down * 0.4f;
                    var p = Vector3.MoveTowards(friend.transform.position, to, 7f * Time.deltaTime);
                    if (hasArea) { p.x = Mathf.Clamp(p.x, area.xMin + 0.3f, area.xMax - 0.3f); p.y = Mathf.Clamp(p.y, area.yMin + 0.3f, area.yMax - 0.3f); }
                    friend.flipX = to.x < friend.transform.position.x;
                    friend.transform.position = p;
                    friend.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 8f) * 8f);
                    if (Time.time > nextHit && Vector2.Distance(p, ball.transform.position) < 0.8f)
                    {
                        nextHit = Time.time + 0.6f;
                        var enemy = NearestEnemy(ball.transform.position);
                        Vector2 dir = enemy != null ? ((Vector2)(enemy.transform.position - ball.transform.position)).normalized : Vector2.up;
                        if (dir.y < 0.2f) dir = new Vector2(dir.x, 0.2f).normalized;
                        var rb = ball.GetComponent<Rigidbody2D>();
                        if (rb != null) rb.linearVelocity = dir * ball.HitSpeed;
                        GameAudio.Play("ball_hit", 0.8f, 0.1f);
                        Juice.Ring(ball.transform.position, 0.7f, 0.25f, new Color(0.5f, 1f, 0.6f));
                    }
                }
                float left = end - Time.time;
                friend.color = new Color(0.75f, 0.9f, 1f, left < 1f ? left : 1f);
                yield return null;
            }
            Destroy(friend.gameObject);
        }
    }
}
