using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Something that lies on the water: ice, a boat, a raft, the baby's floe. Sealy cannot leap out where a lid is;
/// PlayerMovement asks it what happens when Sealy comes from below or from above.
/// </summary>
public abstract class Lid : MonoBehaviour
{
    private static readonly List<Lid> all = new List<Lid>();

    protected float halfWidth;
    /// <summary>How deep it reaches into the water, and how high it stands out of it.</summary>
    public float Depth { get; protected set; }
    public float Height { get; protected set; }

    protected virtual bool Closed { get { return true; } }
    protected virtual void OnEnable() { all.Add(this); }
    protected virtual void OnDisable() { all.Remove(this); }

    /// <summary>The lid over this place, or null: open water.</summary>
    public static Lid Over(float x)
    {
        foreach (var l in all)
            if (l.Closed && Mathf.Abs(x - l.transform.position.x) < l.halfWidth) return l;
        return null;
    }

    /// <summary>Sealy swims against it from below. True: Sealy stays under it.</summary>
    public virtual bool Stops(PlayerMovement sealy, float speed) { return true; }

    /// <summary>Sealy comes down on it. True: Sealy is sent somewhere else, false: straight into the water.</summary>
    public virtual bool Lands(PlayerMovement sealy)
    {
        // Hop off, on the side with room.
        Rect area;
        float side = sealy.transform.position.x >= transform.position.x ? 1f : -1f;
        if (PlayArea.TryGet(out area))
        {
            float gap = side > 0f ? area.xMax - (transform.position.x + halfWidth) : transform.position.x - halfWidth - area.xMin;
            if (gap < 0.8f) side = -side;
        }
        sealy.HopOff(side);
        return true;
    }
}

/// <summary>
/// Ice. Thin ice breaks at the first hit of the ball or of a fast Sealy, thick ice at the third.
/// On the water it freezes again after a while; as a ledge it does not, and the penguins on it fall with it.
/// </summary>
public class Ice : Lid
{
    public const float RamSpeed = 3.4f;             // Sealy has to come this fast from below
    private const float BallSpeed = 2.2f, ThinBack = 9f, ThickBack = 16f;
    private static readonly Color Blue = new Color(0.8f, 0.94f, 1f);

    private bool thick, sheet;
    private int hits;
    private float width, lastHit = -9f, backAt;
    private Collider2D solid;
    private Transform look;
    private SpriteRenderer[] pictures;
    private SpriteRenderer crack;

    public bool Broken { get; private set; }
    public bool IsThick { get { return thick; } }
    public bool IsSheet { get { return sheet; } }
    public int Hits { get { return hits; } }
    private int Needed { get { return thick ? 3 : 1; } }

    protected override bool Closed { get { return sheet && !Broken; } }

    /// <summary>One piece, one wide, of the ice that covers the water.</summary>
    public static Ice Tile(Transform parent, float x, bool isThick)
    {
        var go = new GameObject("Ice " + x);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(x, 0f, 0f);
        var ice = go.AddComponent<Ice>();
        ice.sheet = true;
        ice.Build(1f, isThick, 0.12f);
        return ice;
    }

    /// <summary>A ledge of ice; its top is at the part's place.</summary>
    public void Ledge(float w, bool isThick) { Build(w, isThick, 0f); }

    private void Build(float w, bool isThick, float top)
    {
        width = w; thick = isThick;
        halfWidth = w * 0.5f;
        float tall = thick ? 0.46f : 0.24f;
        Height = top; Depth = tall - top;
        var box = LevelPlans.Solid(transform, "Block", new Vector2(0f, top - tall * 0.5f));
        box.AddComponent<BoxCollider2D>().size = new Vector2(w, tall);
        box.AddComponent<TouchReport>().hit = BallTouched;
        solid = box.GetComponent<Collider2D>();

        look = new GameObject("Look").transform;
        look.SetParent(transform, false);
        int n = Mathf.Max(1, Mathf.RoundToInt(w));
        int order = sheet ? 46 : 2;
        pictures = new SpriteRenderer[n];
        for (int i = 0; i < n; i++)
        {
            var r = LevelPlans.Picture(look, thick ? "ice_thick" : "ice_thin", new Vector2((i + 0.5f) * w / n - w * 0.5f, 0f), w / n + 0.03f, order);
            r.transform.localPosition += Vector3.up * (top + 0.02f - r.sprite.bounds.extents.y * r.transform.localScale.y);
            pictures[i] = r;
        }
        crack = LevelPlans.Picture(look, "crack_1", new Vector2(0f, top - 0.3f), Mathf.Min(1f, w), order + 1);
        crack.enabled = false;
    }

    private void Start() { LevelPlans.PassSealy(gameObject); }

    private void BallTouched(BouncingBall ball, Collision2D touch)
    {
        if (touch.relativeVelocity.magnitude >= BallSpeed) Hit();
    }

    public override bool Stops(PlayerMovement sealy, float speed)
    {
        if (speed < RamSpeed) return true;
        // A ball lying on this piece is thrown up by the knock.
        foreach (var b in BouncingBall.All)
            if (b.IsLoose && Mathf.Abs(b.transform.position.x - transform.position.x) < halfWidth && b.transform.position.y < transform.position.y + 0.8f && Needed - hits > 1)
                b.Fling(new Vector2(0f, b.HitSpeed * 0.7f));
        Hit();
        SquishySealy.Poke(0.3f);
        return !Broken;
    }

    public override bool Lands(PlayerMovement sealy) { Break(); return false; }

    public void Hit()
    {
        if (Broken || Time.time - lastHit < 0.2f) return;
        lastHit = Time.time;
        hits++;
        if (hits >= Needed) { Break(); return; }
        crack.enabled = true;
        crack.sprite = Resources.Load<Sprite>("LevelParts/crack_" + hits);
        LevelPlans.Shatter(transform.position, width * 0.6f, Blue, 3);
        GameAudio.Play("impact_armour", 0.7f, 0.05f, 1.3f);
        Juice.Shake(0.05f, 0.12f);
        StartCoroutine(Tremble());
    }

    public void Break()
    {
        if (Broken) return;
        Broken = true;
        solid.enabled = false;
        look.gameObject.SetActive(false);
        backAt = Time.time + (thick ? ThickBack : ThinBack);
        LevelPlans.Shatter(transform.position, width, Blue, thick ? 12 : 8);
        GameAudio.Play("crate_break", 0.8f, 0.05f, 1.5f);
        Juice.Ring(transform.position, 0.9f, 0.3f, new Color(1f, 1f, 1f, 0.8f));
        if (sheet) return;
        // Whoever stood on it goes down with it.
        foreach (var e in GetComponentsInChildren<EnemyManagerScript>())
        {
            if (e.enemyHealth <= 0f) continue;
            Juice.Text(e.transform.position + Vector3.up * 0.6f, "SPLASH!", new Color(0.5f, 0.9f, 1f), 1.1f);
            e.EnemyIsHit(99999f);                    // first the armour
            if (e.enemyHealth > 0f) e.EnemyIsHit(99999f);
        }
    }

    private void Update()
    {
        if (!Broken || !sheet || Time.time < backAt) return;
        // Never on top of Sealy or into the ball.
        var sealy = PlayerManagerScript.Instance;
        if (sealy != null && Near(sealy.transform.position, 0.9f, 1.3f)) return;
        foreach (var b in BouncingBall.All) if (Near(b.transform.position, 0.8f, 0.8f)) return;
        Broken = false;
        hits = 0;
        crack.enabled = false;
        solid.enabled = true;
        look.gameObject.SetActive(true);
        StartCoroutine(Freeze());
    }

    private bool Near(Vector3 p, float dx, float dy) { return Mathf.Abs(p.x - transform.position.x) < dx && Mathf.Abs(p.y - transform.position.y) < dy; }

    private IEnumerator Freeze()
    {
        for (float t = 0f; t < 1f; t += Time.deltaTime * 2.5f)
        {
            look.localScale = new Vector3(Mathf.SmoothStep(0.2f, 1f, t), Mathf.SmoothStep(0f, 1f, t), 1f);
            yield return null;
        }
        look.localScale = Vector3.one;
    }

    private IEnumerator Tremble()
    {
        for (float t = 0f; t < 0.25f; t += Time.deltaTime)
        {
            look.localPosition = new Vector3(Mathf.Sin(t * 90f) * 0.04f * (1f - t * 4f), 0f, 0f);
            yield return null;
        }
        look.localPosition = Vector3.zero;
    }
}

/// <summary>Tells its owner when the ball touches it.</summary>
public class TouchReport : MonoBehaviour
{
    public System.Action<BouncingBall, Collision2D> hit;

    private void OnCollisionEnter2D(Collision2D touch)
    {
        var ball = touch.collider.GetComponentInParent<BouncingBall>();
        if (ball != null && hit != null) hit(ball, touch);
    }
}
