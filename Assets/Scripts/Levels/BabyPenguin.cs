using UnityEngine;

/// <summary>
/// "Guard the baby": a hurt baby penguin on an ice floe gets better by itself, but crates fall on it from the sky.
/// Every crate that lands throws it back a few seconds. Break them with the ball or catch them with Sealy.
/// The level is won when it is well again.
/// </summary>
public class BabyPenguin : Lid
{
    public const float Needed = 35f, LostPerHit = 4f;
    private const float Size = 0.95f;

    /// <summary>Seconds of recovery so far.</summary>
    public float Health { get; private set; }
    public int HitCount { get; private set; }
    public bool Well { get; private set; }
    /// <summary>Tests: no crates from the sky.</summary>
    public static bool NoCrates;

    private Transform body, fill;
    private SpriteRenderer face;
    private Transform warning;
    private float nextCrate = 5.5f, crateX, shake;
    private bool warned;
    private float clock, wonAt;

    private void Awake()
    {
        halfWidth = 0.72f; Height = 0.2f; Depth = 0.3f;
        LevelPlans.Picture(transform, "floe", new Vector2(0f, -0.03f), 1.5f, 44);
        body = new GameObject("Body").transform;
        body.SetParent(transform, false);
        face = LevelPlans.Picture(body, "baby_sad", new Vector2(0f, 0.1f + Size * 0.5f), Size, 45);
        var solid = LevelPlans.Solid(transform, "Baby", new Vector2(0f, 0.5f));
        solid.AddComponent<CapsuleCollider2D>().size = new Vector2(0.8f, 0.95f);
        solid.AddComponent<TouchReport>().hit = (ball, touch) => shake = 0.4f;     // a ball does not hurt it

        // How well it is, over its head.
        var bar = Block("Bar", new Vector2(0f, 1.35f), new Vector2(1.3f, 0.2f), new Color(0.05f, 0.1f, 0.25f, 0.85f), 460);
        fill = Block("Fill", new Vector2(0f, 1.35f), new Vector2(1.22f, 0.12f), new Color(0.35f, 0.95f, 0.45f), 461);
        bar.name = "Bar";
        warning = LevelPlans.Picture(null, "chevron", Vector2.zero, 0.5f, 462).transform;
        warning.rotation = Quaternion.Euler(0f, 0f, -90f);
        warning.GetComponent<SpriteRenderer>().color = new Color(1f, 0.35f, 0.3f);
        warning.gameObject.SetActive(false);
    }

    private Transform Block(string name, Vector2 at, Vector2 size, Color c, int order)
    {
        var r = new GameObject(name).AddComponent<SpriteRenderer>();
        r.transform.SetParent(transform, false);
        r.transform.localPosition = at;
        if (white == null) { var t = new Texture2D(1, 1); t.SetPixel(0, 0, Color.white); t.Apply(); white = Sprite.Create(t, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f); }
        r.sprite = white;
        r.transform.localScale = new Vector3(size.x, size.y, 1f);
        r.color = c;
        r.sortingOrder = order;
        return r.transform;
    }
    private static Sprite white;

    private void Start() { LevelPlans.PassSealy(transform.Find("Baby").gameObject); }

    private void Update()
    {
        if (Time.timeScale <= 0f) return;
        clock += Time.deltaTime;
        shake = Mathf.MoveTowards(shake, 0f, Time.deltaTime);
        body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 2f) * (Well ? 9f : 2f) + Mathf.Sin(Time.time * 60f) * 14f * shake);
        body.localPosition = new Vector3(0f, Well ? Mathf.Abs(Mathf.Sin(Time.time * 7f)) * 0.25f : 0f, 0f);

        float part = Mathf.Clamp01(Health / Needed);
        fill.localScale = new Vector3(1.22f * part, 0.12f, 1f);
        fill.localPosition = new Vector3(-0.61f * (1f - part), 1.35f, 0f);

        if (Well)
        {
            if (wonAt > 0f && Time.time > wonAt) { wonAt = 0f; GameManagerScript.Instance.AddGameEndPoints(1); }
            return;
        }
        Health += Time.deltaTime;
        if (Health >= Needed) { GetWell(); return; }
        if (!NoCrates) Crates();
        Look();
    }

    private void GetWell()
    {
        Well = true;
        wonAt = Time.time + 1.6f;
        face.sprite = Resources.Load<Sprite>("LevelParts/baby_happy");
        warning.gameObject.SetActive(false);
        Juice.Text(transform.position + Vector3.up * 1.8f, "ALL BETTER!", new Color(0.45f, 1f, 0.55f), 1.4f);
        Juice.Ring(transform.position + Vector3.up * 0.5f, 2.2f, 0.5f, new Color(0.6f, 1f, 0.7f));
        GameAudio.Play("unlock", 1f, 0f);
        PlayerManagerScript.Instance.GainPoints(50);
        foreach (var c in FindObjectsByType<FallingCrate>(FindObjectsSortMode.None)) Destroy(c.gameObject);
    }

    // Every few seconds, faster toward the end, a crate comes down slowly. A red arrow shows where.
    private void Crates()
    {
        float water; Rect area;
        if (!PlayArea.TryWaterTop(out water) || !PlayArea.TryGet(out area)) return;
        var cam = Camera.main;
        float top = Mathf.Min(area.yMax - 0.5f, cam != null ? cam.transform.position.y + 5f - 0.9f : area.yMax);
        if (!warned && clock > nextCrate - 0.9f) { warned = true; crateX = transform.position.x + Random.Range(-0.4f, 0.4f); }
        warning.gameObject.SetActive(warned && Mathf.Repeat(Time.time * 6f, 1f) < 0.65f);
        warning.position = new Vector3(crateX, top - 0.2f, 0f);
        if (clock < nextCrate) return;
        warned = false;
        nextCrate = clock + Mathf.Lerp(4.2f, 3f, Health / Needed);
        var thrower = FindFirstObjectByType<ObjectSpawner>(FindObjectsInactive.Include);
        if (thrower == null) return;
        var crate = thrower.DropAt(new Vector3(crateX, top, 0f));
        var rb = crate.GetComponent<Rigidbody2D>();
        if (rb != null) { rb.gravityScale = 0.09f; rb.linearVelocity = Vector2.down * 0.7f; }
    }

    private void Look()
    {
        Vector2 middle = transform.position + Vector3.up * 0.55f;
        foreach (var c in FindObjectsByType<FallingCrate>(FindObjectsSortMode.None))
        {
            if (Vector2.Distance(c.transform.position, middle) > 0.95f) continue;
            HitCount++;
            Health = Mathf.Max(0f, Health - LostPerHit);
            shake = 0.6f;
            Juice.Text(middle + Vector2.up * 1.1f, "OUCH!", new Color(1f, 0.45f, 0.4f), 1.2f);
            GameAudio.Play("hurt", 0.8f, 0.05f, 1.4f);
            LevelArt.CrateBreak(c.transform.position, 0.5f);
            GameAudio.Play("crate_break", 0.7f);
            Destroy(c.gameObject);
            return;
        }
    }

    protected override void OnDisable() { base.OnDisable(); if (warning != null) warning.gameObject.SetActive(false); }
}
