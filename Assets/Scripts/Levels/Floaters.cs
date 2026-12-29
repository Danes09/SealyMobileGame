using UnityEngine;

/// <summary>
/// The penguins' boat: its hull is in the way from below and from the sides, so they can only be hit from above.
/// </summary>
public class Boat : Lid
{
    private Transform rock;

    /// <summary>Builds it and returns how high above the water its deck is.</summary>
    public float Set(float width)
    {
        halfWidth = width * 0.5f - 0.05f;
        Height = 0.35f; Depth = 0.45f;
        rock = new GameObject("Rock").transform;
        rock.SetParent(transform, false);
        // Behind the water, so the part under the surface looks wet. The hull is the lower half of the picture.
        var hull = LevelPlans.Picture(rock, "boat", Vector2.zero, width, 44);
        float tall = hull.sprite.bounds.size.y * hull.transform.localScale.y;
        const float deck = 0.42f;
        hull.transform.localPosition = new Vector3(0f, deck + tall * (0.5f - 0.58f) - 0.03f, 0f);
        var solid = LevelPlans.Solid(transform, "Hull", new Vector2(0f, 0.1f));
        solid.AddComponent<BoxCollider2D>().size = new Vector2(width * 0.96f, 0.6f);
        solid.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        var toss = solid.AddComponent<Toss>();
        solid.AddComponent<TouchReport>().hit = (ball, touch) =>
        {
            knock = 1f;
            // On the deck it would bounce about between the crew and beat them by itself: over their heads into the water with it,
            // on the side where there is more of it.
            if (ball.transform.position.y > transform.position.y + deck) toss.Clear(ball, WaterBeside());
        };
        return deck;
    }

    // The middle of the open water between the boat and the farther wall.
    private float WaterBeside()
    {
        Rect area;
        float x = transform.position.x, side = x > LevelPlans.Middle ? -1f : 1f;
        float wall = PlayArea.TryGet(out area) ? (side > 0f ? area.xMax : area.xMin) : LevelPlans.Middle + side * 2.5f;
        return (x + side * (halfWidth + 0.05f) + wall) * 0.5f;
    }

    /// <summary>Over the crew's heads into the open water beside the boat, without hurting anyone.</summary>
    public void ThrowClear(BouncingBall ball) { Toss.Over(ball, WaterBeside()); }

    private float knock;
    private void Start() { LevelPlans.PassSealy(transform.Find("Hull").gameObject); }

    private void Update()
    {
        knock = Mathf.MoveTowards(knock, 0f, Time.deltaTime * 1.5f);
        rock.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.6f) * 1.2f + Mathf.Sin(Time.time * 17f) * 2f * knock);
    }

    public override bool Stops(PlayerMovement sealy, float speed)
    {
        if (speed > 2f) { knock = 1f; SquishySealy.Poke(0.3f); GameAudio.Play("impact_crate", 0.6f, 0.05f); }
        return true;
    }
}

/// <summary>A burning or spiky raft that crosses the water. Touching it hurts Sealy; diving under it is safe.</summary>
public class Raft : Lid
{
    private const float Damage = 14f, Again = 1.4f;
    private bool fire;
    private float nextHurt;
    private Transform[] flames;

    public int HurtCount { get; private set; }

    public void Set(float width, bool burning)
    {
        fire = burning;
        halfWidth = width * 0.5f;
        Height = 0.3f; Depth = 0.25f;
        var logs = LevelPlans.Picture(transform, fire ? "raft" : "raft_spike", Vector2.zero, width, 44);
        float tall = logs.sprite.bounds.size.y * logs.transform.localScale.y;
        logs.transform.localPosition = new Vector3(0f, tall * 0.5f - tall * 0.24f, 0f);
        var solid = LevelPlans.Solid(transform, "Raft", new Vector2(0f, 0.02f));
        solid.AddComponent<BoxCollider2D>().size = new Vector2(width * 0.96f, 0.4f);
        solid.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        toss = solid.AddComponent<Toss>();
        solid.AddComponent<TouchReport>().hit = BallTouched;
        if (!fire) return;
        int n = Mathf.Max(3, Mathf.RoundToInt(width * 3f));
        flames = new Transform[n];
        for (int i = 0; i < n; i++)
            flames[i] = LevelPlans.Picture(transform, "flame", new Vector2((i + 0.5f) * width * 0.92f / n - width * 0.46f, 0f), 0.42f, 43 + (i % 2) * 2).transform;
    }

    private void Start() { LevelPlans.PassSealy(transform.Find("Raft").gameObject); }

    // The ball never stays on a raft, where Sealy could not reach it: it is tossed up and toward the middle.
    private void BallTouched(BouncingBall ball, Collision2D touch)
    {
        float off = LevelPlans.Middle - transform.position.x;
        toss.Ball(ball, Mathf.Abs(off) > 0.3f ? Mathf.Sign(off) : ball.transform.position.x >= transform.position.x ? 1f : -1f);
        GameAudio.Play("impact_crate", 0.6f, 0.05f);
    }
    private Toss toss;

    private void Update()
    {
        if (flames != null)
            for (int i = 0; i < flames.Length; i++)
            {
                float s = 0.42f / flames[i].GetComponent<SpriteRenderer>().sprite.bounds.size.x;
                float k = 1f + 0.22f * Mathf.Sin(Time.time * (9f + i) + i * 2f);
                flames[i].localScale = new Vector3(s * (2f - k) * 0.95f, s * k * 1.15f, 1f);
                flames[i].localPosition = new Vector3(flames[i].localPosition.x, 0.18f + 0.26f * k, 0f);
            }

        var hero = PlayerManagerScript.Instance;
        if (hero == null || Time.time < nextHurt || Time.timeScale <= 0f || TapReceiver.gameInputBlocked) return;
        Vector2 d = hero.transform.position - transform.position;
        if (Mathf.Abs(d.x) < halfWidth + 0.22f && d.y > -0.62f && d.y < 0.75f) Hurt(hero);
    }

    private void Hurt(PlayerManagerScript hero)
    {
        nextHurt = Time.time + Again;
        var sealy = hero.GetComponent<PlayerMovement>();
        if (hero.isInvulnerable || SealAbilities.Dodge(transform.position)) return;
        HurtCount++;
        hero.EditPlayerHealth(false, Damage);
        Juice.Text(hero.transform.position + Vector3.up * 0.7f, fire ? "HOT!" : "OUCH!", new Color(1f, 0.55f, 0.25f), 1.1f);
        GameAudio.Play("hurt", 0.9f, 0.05f);
        if (sealy != null && !sealy.InAir) sealy.ApplyStun(0.4f);        // sinks away from it
    }
}

/// <summary>Throws the ball up and to one side, one physics step after it touched (its own bounce comes in the same step).</summary>
public class Toss : MonoBehaviour
{
    private BouncingBall ball;
    private float side;
    private float? place;

    /// <summary>Up and to this side; it can hit penguins on its way.</summary>
    public void Ball(BouncingBall b, float toSide) { ball = b; side = toSide; place = null; }
    /// <summary>In an arc down to this place, through penguins without hurting them.</summary>
    public void Clear(BouncingBall b, float x) { ball = b; place = x; }

    private void FixedUpdate()
    {
        if (ball == null) return;
        if (ball.IsLoose && place.HasValue) Over(ball, place.Value);
        else if (ball.IsLoose) ball.Fling(new Vector2(side * 0.45f, 1f).normalized * ball.HitSpeed * 0.6f);
        ball = null;
    }

    public static void Over(BouncingBall ball, float x)
    {
        float up = ball.HitSpeed * 0.55f, time = 2f * up / Mathf.Max(1f, -ball.Gravity);
        ball.ThrowClear(new Vector2((x - ball.transform.position.x) / time, up), time + 0.1f);
    }
}
