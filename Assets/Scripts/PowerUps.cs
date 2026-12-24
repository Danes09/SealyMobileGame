using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Power-ups the player buys in the ARMOURY (coins) and uses during a level from the buttons on the
/// right edge of the screen. Each use costs one charge. Everyone starts with one free charge of each.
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

    // ------------------------------------------------------------------ charges

    private const string Key = "sealy.power.";

    public static int Charges(Kind k)
    {
        if (!PlayerPrefs.HasKey(Key + k)) PlayerPrefs.SetInt(Key + k, 1);   // one free try of each
        return PlayerPrefs.GetInt(Key + k, 1);
    }

    public static void AddCharges(Kind k, int n)
    {
        PlayerPrefs.SetInt(Key + k, Mathf.Max(0, Charges(k) + n));
        PlayerPrefs.Save();
    }

    public static bool Buy(Kind k)
    {
        var info = Find(k);
        if (info == null || !PlayerSave.TrySpend(info.price)) return false;
        AddCharges(k, 1);
        return true;
    }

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
    public static float BallDamage { get { return IsOn(Kind.PowerBall) ? 2f : 1f; } }

    /// <summary>Uses one charge of a power-up now. False if there is none or it is already running.</summary>
    public static bool Use(Kind k)
    {
        if (Charges(k) <= 0 || IsOn(k) || Runner.Instance == null) return false;
        var player = PlayerManagerScript.Instance;
        if (player == null) return false;
        var info = Find(k);
        switch (k)
        {
            case Kind.Shield: until[k] = Time.time + 6f; Runner.Instance.StartCoroutine(Runner.Instance.Shield(6f)); break;
            case Kind.MultiBall: until[k] = Time.time + 10f; Runner.Instance.MultiBall(10f); break;
            case Kind.Friend: until[k] = Time.time + 12f; Runner.Instance.StartCoroutine(Runner.Instance.Friend(12f)); break;
            case Kind.Dash:
                if (Runner.NearestEnemy(player.transform.position) == null) return false;
                until[k] = Time.time + 1f; Runner.Instance.StartCoroutine(Runner.Instance.Dash()); break;
            case Kind.AimBall: until[k] = Time.time + 10f; break;
            case Kind.PowerBall: until[k] = Time.time + 10f; Runner.Instance.StartCoroutine(Runner.Instance.Glow(10f)); break;
            case Kind.Heal:
                until[k] = Time.time + 0.5f;
                player.EditPlayerHealth(true, 60f);
                Juice.ItemCollected(ItemDrop.ITEM_HEAL, player.transform.position);
                break;
        }
        AddCharges(k, -1);
        Juice.Text(player.transform.position + Vector3.up * 1.1f, info.name + "!", info.colour, 1f);
        GameAudio.Play("unlock", 0.9f, 0f);
        SealyHaptics.Tap(0.6f);
        return true;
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
        if (!scene.name.StartsWith("GameLevel") || Object.FindFirstObjectByType<Runner>() != null) return;
        new GameObject("PowerUps").AddComponent<Runner>();
    }

    /// <summary>Runs power-up effects and draws the power-up buttons during a level.</summary>
    public class Runner : MonoBehaviour
    {
        public static Runner Instance;
        private readonly Dictionary<Kind, (Image back, TextMeshProUGUI count)> buttons = new Dictionary<Kind, (Image, TextMeshProUGUI)>();
        private Canvas canvas;

        private void Awake() { Instance = this; }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        private void Start()
        {
            canvas = SealyUI.Screen("PowerBar", 30);
            int slot = 0;
            foreach (var info in All)
            {
                var i = info;
                var b = SealyUI.Button(canvas.transform, "", Vector2.zero, new Vector2(118f, 118f), info.colour, () => Use(i.kind), 30f, true);
                var rt = (RectTransform)b.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(1f, 0f);
                rt.anchoredPosition = new Vector2(-78f, 330f + slot * 132f);
                var icon = Icon(info.kind);
                if (icon != null) SealyUI.Icon(rt, icon, new Vector2(0f, 4f), 74f);
                var badge = SealyUI.Box(rt, "Count", new Vector2(40f, -40f), new Vector2(54f, 44f), new Color(0.05f, 0.1f, 0.25f, 0.9f));
                var count = SealyUI.Label(badge.transform, "", Vector2.zero, 28f, Color.white, 60f);
                buttons[info.kind] = (b.GetComponent<Image>(), count);
                slot++;
            }
        }

        private void Update()
        {
            if (canvas != null) canvas.enabled = Time.timeScale > 0f;
            foreach (var kv in buttons)
            {
                int n = Charges(kv.Key);
                kv.Value.count.text = n.ToString();
                bool ready = n > 0 && !IsOn(kv.Key);
                if (kv.Value.back != null) kv.Value.back.color = ready ? Color.white : new Color(0.5f, 0.5f, 0.55f, 0.75f);
            }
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
