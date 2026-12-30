using UnityEngine;

/// <summary>
/// A soft bumper: the ball always leaves it fast. A round one sends it away from its middle, a square one mirrors it.
/// Sealy bounces off too. The glassy ones break at the third hit.
/// </summary>
public class Bumper : MonoBehaviour
{
    private const float Push = 0.95f;            // of a normal Sealy hit
    private const int Life = 3;
    private bool round, breakable;
    private float size, squash, nextSealy;
    private Transform look;
    private SpriteRenderer crack;
    private BouncingBall flung;
    private Vector2 flungAt;

    private static int row;                      // hits in a short time
    private static float rowSince;

    public int Hits { get; private set; }
    public bool Breaks { get { return breakable; } }

    public void Set(float width, bool isRound, bool canBreak)
    {
        size = width; round = isRound; breakable = canBreak;
        var solid = LevelPlans.Solid(transform, "Bumper", Vector2.zero);
        if (round) solid.AddComponent<CircleCollider2D>().radius = width * 0.46f;
        else { var b = solid.AddComponent<BoxCollider2D>(); b.size = Vector2.one * (width * 0.8f); b.edgeRadius = width * 0.06f; }
        solid.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
        solid.AddComponent<TouchReport>().hit = BallTouched;
        solid.AddComponent<BumperRule>().owner = this;
        look = new GameObject("Look").transform;
        look.SetParent(transform, false);
        LevelPlans.Picture(look, (canBreak ? "glass_" : "bumper_") + (round ? "round" : "square"), Vector2.zero, width, 4);
        crack = LevelPlans.Picture(look, "crack_ball", Vector2.zero, width, 5);
        crack.enabled = false;
    }

    private void Start() { LevelPlans.PassSealy(gameObject); }

    /// <summary>Where the ball goes after this bumper. The landing ring uses the same rule.</summary>
    public Vector2 After(Vector2 ball, Vector2 velocity, Vector2 normal, float hitSpeed)
    {
        Vector2 way = round ? ball - (Vector2)transform.position : Vector2.Reflect(velocity, normal);
        if (way.sqrMagnitude < 0.0001f) way = normal;
        // Never flat or straight up and down on one spot: it would hang between two bumpers.
        way.Normalize();
        if (Mathf.Abs(way.y) < 0.2f) way.y = way.y < 0f ? -0.2f : 0.2f;
        if (Mathf.Abs(way.x) < 0.12f) way.x = way.x < 0f ? -0.12f : 0.12f;
        return way.normalized * hitSpeed * Push;
    }

    private void BallTouched(BouncingBall ball, Collision2D touch)
    {
        if (flung != null) return;
        // The normal of a contact points at us or away from us, depending on who reports it: make it point to the ball.
        Vector2 n = touch.GetContact(0).normal, to = (Vector2)ball.transform.position - (Vector2)transform.position;
        if (Vector2.Dot(n, to) < 0f) n = -n;
        flungAt = After(ball.transform.position, ball.HitWith, n, ball.HitSpeed);

        if (Time.time - rowSince > 2.5f) { row = 0; rowSince = Time.time; }
        if (++row >= 6)
        {
            // Long enough up there: back down to Sealy.
            row = 0;
            var sealy = PlayerManagerScript.Instance;
            Vector2 down = sealy != null ? (Vector2)(sealy.transform.position - ball.transform.position) : Vector2.down;
            if (to.y <= 0f || Mathf.Abs(to.x) > size * 0.4f) flungAt = new Vector2(Mathf.Clamp(down.x, -1f, 1f), -1.5f).normalized * ball.HitSpeed * 0.7f;
        }
        flung = ball;                            // the ball's own bounce comes in the same step: ours is set right after it
        Wobble();
        GameAudio.Play("ball_hit", 0.9f, 0.05f, round ? 1.35f : 1.1f);
        Juice.Ring(transform.position, size * 1.5f, 0.25f, new Color(1f, 1f, 1f, 0.8f));
        if (breakable) Crack();
    }

    private void FixedUpdate()
    {
        if (flung == null) return;
        if (flung.IsLoose) flung.Fling(flungAt);
        flung = null;
        if (breakable && Hits >= Life)
        {
            LevelPlans.Shatter(transform.position, size, round ? new Color(0.7f, 0.9f, 1f) : new Color(0.75f, 1f, 0.87f), 10);
            GameAudio.Play("crate_break", 0.8f, 0.05f, 1.6f);
            Destroy(gameObject);
        }
    }

    private void Crack()
    {
        Hits++;
        crack.enabled = true;
        crack.color = new Color(1f, 1f, 1f, Hits / (float)Life);
    }

    private void Wobble() { squash = 1f; }

    private void Update()
    {
        squash = Mathf.MoveTowards(squash, 0f, Time.deltaTime * 3f);
        float s = 1f + 0.22f * squash * Mathf.Sin(squash * 14f);
        look.localScale = new Vector3(s, 2f - s, 1f);

        if (Time.time < nextSealy) return;
        var sealy = PlayerManagerScript.Instance != null ? PlayerManagerScript.Instance.GetComponent<PlayerMovement>() : null;
        if (sealy == null || !sealy.InAir || sealy.Dashing) return;
        Vector2 away = sealy.transform.position - transform.position;
        if (away.magnitude > size * 0.46f + 0.32f) return;
        nextSealy = Time.time + 0.4f;
        sealy.Knock(away.normalized * 5f);
        SquishySealy.Poke(0.35f);
        Wobble();
        GameAudio.Play("ball_bounce", 0.8f, 0.05f, 0.8f);
    }
}

/// <summary>On the bumper's collider, so the landing ring finds the bumper it is about to hit.</summary>
public class BumperRule : MonoBehaviour { public Bumper owner; }
