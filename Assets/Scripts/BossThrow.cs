using System.Collections;
using UnityEngine;

/// <summary>
/// Makes items and boss attacks fair:
/// TimedItem: dropped items (bombs, food, hearts) blink and vanish after a while so they never pile up.
/// BossThrow: a red warning line shows where the boss will throw before it throws, projectiles are smaller,
/// and the grey placeholder cannonball gets a proper cannonball picture.
/// HealPickup: a heart the boss drops when the ball hits it, to help the player survive.
/// </summary>
public class TimedItem : MonoBehaviour
{
    public float lifetime = 10f;
    public float blinkFor = 2f;

    private float age;
    private SpriteRenderer[] sprites;
    private Vector3 baseScale;

    public static void Add(GameObject go, float lifetime)
    {
        if (go == null) return;
        var t = go.GetComponent<TimedItem>();
        if (t == null) t = go.AddComponent<TimedItem>();
        t.lifetime = lifetime;
        t.blinkFor = Mathf.Min(2f, lifetime * 0.4f);
    }

    private void Start()
    {
        sprites = GetComponentsInChildren<SpriteRenderer>(true);
        baseScale = transform.localScale;
    }

    private void Update()
    {
        age += Time.deltaTime;
        float left = lifetime - age;
        if (left <= 0f) { Destroy(gameObject); return; }
        if (left > blinkFor) return;
        // Blink faster as time runs out, then shrink away.
        bool show = Mathf.Repeat(left * (left < 0.8f ? 12f : 6f), 1f) > 0.3f;
        foreach (var s in sprites) if (s != null) s.enabled = show;
        if (left < 0.3f) transform.localScale = baseScale * (left / 0.3f);
    }
}

public static class BossThrow
{
    /// <summary>How long the warning line shows before the throw.</summary>
    public const float WarnTime = 0.9f;
    /// <summary>Projectiles are drawn and hit at this size compared with their prefab.</summary>
    public const float Scale = 0.7f;

    private static Sprite cannonball;
    private static Material lineMaterial;

    /// <summary>Aim at the player now, show the warning line, then call throwIt with that fixed direction.</summary>
    public static IEnumerator WarnThenThrow(Transform boss, System.Action<Vector2> throwIt)
    {
        if (boss == null || PlayerManagerScript.Instance == null) yield break;
        Vector2 dir = ((Vector2)(PlayerManagerScript.Instance.transform.position - boss.position)).normalized;
        if (dir == Vector2.zero) dir = Vector2.down;

        BossLife.WindUp(boss, WarnTime);
        var go = new GameObject("ThrowWarning");
        var line = go.AddComponent<LineRenderer>();
        if (lineMaterial == null)
        {
            var baseMat = Resources.Load<Material>("SealyTrail");
            lineMaterial = baseMat != null ? new Material(baseMat) : new Material(Shader.Find("Sprites/Default"));
        }
        line.sharedMaterial = lineMaterial;
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.sortingOrder = 40;
        line.numCapVertices = 4;
        float t = 0f;
        while (t < WarnTime && boss != null)
        {
            t += Time.deltaTime;
            Vector3 from = boss.position;
            line.SetPosition(0, from);
            line.SetPosition(1, from + (Vector3)(dir * 16f));
            float pulse = 0.5f + 0.5f * Mathf.Sin(t * 30f);
            var c = new Color(1f, 0.2f, 0.15f, 0.35f + 0.5f * pulse);
            line.startColor = c;
            line.endColor = new Color(c.r, c.g, c.b, 0f);
            line.startWidth = Mathf.Lerp(0.35f, 0.12f, t / WarnTime);
            line.endWidth = 0.05f;
            yield return null;
        }
        Object.Destroy(go);
        if (boss != null) { BossLife.Lunge(boss); throwIt(dir); }
    }

    /// <summary>Spawns a projectile flying along dir, smaller than before, and fixes the grey cannonball look.</summary>
    public static GameObject Launch(GameObject prefab, Vector3 at, Vector2 dir, float life, float speed, float damage)
    {
        if (prefab == null) return null;
        float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
        var p = Object.Instantiate(prefab, at, Quaternion.AngleAxis(angle - 90f, Vector3.forward));
        p.transform.localScale *= Scale;
        foreach (var sr in p.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null || sr.sprite.name != "Circle") continue;
            sr.sprite = CannonballFor(sr.sprite);
            sr.color = Color.white;
        }
        ItemSize.Fit(p, 0.65f);
        if (prefab.name.Contains("Bomb")) TimedItem.Add(p, 3f);
        var proj = p.GetComponent<ProjectileScript>();
        if (proj != null) proj.SetupProjectile(life, speed, damage);
        return p;
    }

    // A dark iron ball with a shine, the same size as the placeholder circle it replaces.
    private static Sprite CannonballFor(Sprite placeholder)
    {
        if (cannonball != null) return cannonball;
        const int n = 96;
        var tex = new Texture2D(n, n, TextureFormat.RGBA32, false);
        float r = n * 0.5f - 1f;
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float dx = x - r, dy = y - r, d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d + 0.5f);
                float shade = Mathf.Lerp(0.42f, 0.12f, Mathf.Clamp01((d + dy * 0.6f) / (r * 1.4f) + 0.3f));
                var c = new Color(shade * 0.9f, shade * 0.95f, shade * 1.1f, a);
                float sd = Vector2.Distance(new Vector2(x, y), new Vector2(r * 0.65f, r * 1.4f));
                if (sd < r * 0.22f) c = Color.Lerp(c, new Color(1f, 1f, 1f, a), 0.7f * (1f - sd / (r * 0.22f)));
                if (d > r - 4f) c = new Color(0.05f, 0.05f, 0.08f, a); // outline
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        float ppu = n / Mathf.Max(0.01f, placeholder.bounds.size.x);
        cannonball = Sprite.Create(tex, new Rect(0, 0, n, n), new Vector2(0.5f, 0.5f), ppu);
        return cannonball;
    }
}

/// <summary>A heart that drifts down from a boss when the ball hits it. Swim into it to heal.</summary>
public class HealPickup : MonoBehaviour
{
    private static int alive;
    private float time;
    private Vector3 start;

    public static void Drop(Vector3 at)
    {
        var theme = SealyUITheme.Current;
        if (alive >= 3 || theme == null || theme.heart == null) return;
        var go = new GameObject("HealPickup");
        go.transform.position = at + new Vector3(Random.Range(-0.6f, 0.6f), -0.6f, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = theme.heart;
        sr.sortingOrder = 30;
        float size = Mathf.Max(0.01f, sr.sprite.bounds.size.x);
        go.transform.localScale = Vector3.one * (ItemSize.Heart / size);
        var col = go.AddComponent<CircleCollider2D>();
        col.isTrigger = true;
        col.radius = size * 0.8f;      // wider than the picture: easy to grab
        var rb = go.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Kinematic;
        go.AddComponent<HealPickup>();
        TimedItem.Add(go, 9f);
        GameAudio.Play("pickup", 0.6f);
    }

    private void Awake() { alive++; start = transform.position; }
    private void OnDestroy() { alive--; }

    private bool magnet;

    private void Update()
    {
        time += Time.deltaTime;
        var player = PlayerManagerScript.Instance;
        // Glide to Sealy once close, so it is easy to grab.
        if (player != null && Vector2.Distance(player.transform.position, transform.position) < 2.2f) magnet = true;
        if (magnet && player != null)
        {
            transform.position = Vector3.MoveTowards(transform.position, player.transform.position, 6f * Time.deltaTime);
            return;
        }
        // Otherwise drift down slowly with a sway.
        transform.position = new Vector3(start.x + Mathf.Sin(time * 2.5f) * 0.35f, Mathf.Max(start.y - time * 1.1f, start.y - 6f), start.z);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other.GetComponentInParent<PlayerMovement>() == null || PlayerManagerScript.Instance == null) return;
        PlayerManagerScript.Instance.HealFromItem();
        Juice.ItemCollected(ItemDrop.ITEM_HEAL, transform.position);
        Destroy(gameObject);
    }
}

/// <summary>Keeps pickups, crates and thrown things at a sensible size next to Sealy.</summary>
public static class ItemSize
{
    // The penguins are small, so what they throw is too: a box is a little lower than the penguin that throws it.
    public const float Crate = 0.42f, Item = 0.36f, Heart = 0.45f;
    // Bosses are big, and so is what they throw.
    public const float BossCrate = 0.62f, BossBomb = 0.5f;

    /// <summary>Shrinks the object (never grows it) so its picture is at most `max` world units across.</summary>
    public static void Fit(GameObject go, float max)
    {
        if (go == null) return;
        bool any = false;
        var b = new Bounds(go.transform.position, Vector3.zero);
        foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (sr.sprite == null) continue;
            if (!any) { b = sr.bounds; any = true; } else b.Encapsulate(sr.bounds);
        }
        if (!any) return;
        float size = Mathf.Max(b.size.x, b.size.y);
        if (size > max) go.transform.localScale *= max / size;
    }

    /// <summary>Makes the part that Sealy touches bigger than the picture, so something small is still easy to pick up.</summary>
    public static void EasyToGrab(GameObject go, float times)
    {
        foreach (var box in go.GetComponentsInChildren<BoxCollider2D>(true)) if (!box.isTrigger) box.size *= times;
    }

    /// <summary>A soft light behind a small object, so it stands out from the background.</summary>
    public static void Glow(GameObject go, Color colour)
    {
        var config = Resources.Load<JuiceConfig>("SealyJuiceConfig");
        var picture = go != null ? go.GetComponentInChildren<SpriteRenderer>() : null;
        if (picture == null || config == null || config.soft == null) return;
        var glow = new GameObject("Glow").AddComponent<SpriteRenderer>();
        glow.sprite = config.soft;
        glow.color = colour;
        glow.sortingLayerID = picture.sortingLayerID;
        glow.sortingOrder = picture.sortingOrder - 1;
        glow.transform.SetParent(go.transform, true);
        glow.transform.position = picture.bounds.center;
        float want = Mathf.Max(picture.bounds.size.x, picture.bounds.size.y) * 2f;
        float parent = Mathf.Max(0.01f, Mathf.Abs(go.transform.lossyScale.x));
        glow.transform.localScale = Vector3.one * (want / Mathf.Max(0.01f, config.soft.bounds.size.x) / parent);
    }
}
