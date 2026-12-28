using UnityEngine;

/// <summary>
/// A mine that drifts from side to side under the water. Touching it hurts and stuns Sealy;
/// the mine blows up and a new one drifts in from the far wall a few seconds later.
/// It keeps its depth below the water surface, so it follows the water when the level moves up.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SeaMine : MonoBehaviour
{
    [Header("Path")]
    [Tooltip("How far below the water surface the mine floats.")]
    public float depth = 1.6f;
    public float leftX = -2.1f;
    public float rightX = 2.1f;
    public float speed = 0.7f;
    public float bobHeight = 0.12f;
    public bool startMovingRight = true;

    [Header("Hit")]
    [Tooltip("Sealy is hit when closer than this to the middle of the mine.")]
    public float hitRadius = 0.55f;
    public float damage = 15f;
    public float stunSeconds = 0.8f;
    [Tooltip("Seconds before a new mine drifts in after one blows up.")]
    public float respawnSeconds = 7f;
    [Tooltip("Seconds after the level starts before the mine drifts in, so the player is ready.")]
    public float startDelay = 3.5f;
    [Tooltip("The mine pulses red when Sealy is closer than this.")]
    public float warnRadius = 1.6f;
    [Tooltip("Seconds a mine drifts before it fizzles out (blinking for the last second), so mines never pile up.")]
    public float aliveSeconds = 6f;

    /// <summary>True while the mine is blown up and waiting to come back.</summary>
    public bool Hidden { get { return hiddenFor > 0f; } }
    /// <summary>True when touching the mine would hurt.</summary>
    public bool Armed { get { return !Hidden && fadeIn >= 1f; } }
    public int HitCount { get; private set; }

    private static readonly Color WarnRed = new Color(1f, 0.35f, 0.3f);

    private SpriteRenderer sprite;
    private Collider2D surface;
    private Color baseColour;
    private Vector3 baseScale;
    private float x;
    private float direction;
    private float phase;
    private float hiddenFor;
    private float fadeIn = 1f;
    private float alive;

    private void Awake()
    {
        sprite = GetComponent<SpriteRenderer>();
        baseColour = sprite.color;
        baseScale = transform.localScale;
        x = transform.position.x;
        direction = startMovingRight ? 1f : -1f;
        phase = Random.Range(0f, 6.28f);

        if (startDelay > 0f)
        {
            hiddenFor = startDelay + Random.Range(0f, 4f);   // mines in one level come in one at a time
            sprite.enabled = false;
        }
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        PlayerManagerScript player = PlayerManagerScript.Instance;

        if (Hidden)
        {
            hiddenFor -= dt;
            if (!Hidden) ComeBack(player);
            return;
        }

        fadeIn = Mathf.Min(1f, fadeIn + dt);
        alive += dt;
        if (alive >= aliveSeconds)
        {
            // Time is up: the mine fizzles out harmlessly and comes back later somewhere else.
            Juice.Ring(transform.position, 0.8f, 0.35f, new Color(1f, 1f, 1f, 0.8f));
            hiddenFor = Mathf.Max(0.1f, respawnSeconds);
            sprite.enabled = false;
            return;
        }

        // A new mine holds still at the wall while it fades in, so the player sees it coming.
        if (fadeIn >= 1f) x += direction * speed * dt;
        if (x > rightX) { x = rightX; direction = -1f; }
        if (x < leftX) { x = leftX; direction = 1f; }
        transform.position = new Vector3(x, SurfaceY() - depth + Mathf.Sin(Time.time * 1.7f + phase) * bobHeight, transform.position.z);
        transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 1.1f + phase) * 12f);

        float distance = player != null && player.gameObject.activeInHierarchy
            ? Vector2.Distance(player.transform.position, transform.position)
            : float.MaxValue;

        // Pulse red when Sealy is close, so the player gets a warning.
        float warn = distance < warnRadius ? 0.5f + 0.5f * Mathf.Sin(Time.time * 16f) : 0f;
        Color colour = Color.Lerp(baseColour, WarnRed, warn);
        colour.a = baseColour.a * fadeIn;
        if (aliveSeconds - alive < 1f && Mathf.Repeat(alive * 10f, 1f) < 0.45f) colour.a *= 0.2f;   // blink before it goes
        sprite.color = colour;
        transform.localScale = baseScale * (1f + 0.12f * warn);

        bool levelRunning = Time.timeScale > 0f && !TapReceiver.gameInputBlocked;
        if (Armed && levelRunning && distance < hitRadius) Explode(player);
    }

    private void Explode(PlayerManagerScript player)
    {
        HitCount++;
        Juice.MineExploded(transform.position);

        // The shield power-up protects from the mine, the same as from bombs and spears.
        if (!player.isInvulnerable && !SealAbilities.Dodge(transform.position))
        {
            player.EditPlayerHealth(false, damage);
            PlayerMovement movement = player.GetComponent<PlayerMovement>();
            if (movement != null && movement.isActiveAndEnabled) movement.ApplyStun(stunSeconds);
        }

        hiddenFor = Mathf.Max(0.1f, respawnSeconds);
        sprite.enabled = false;
    }

    // The new mine starts at the wall farthest from Sealy and fades in before it can hurt.
    private void ComeBack(PlayerManagerScript player)
    {
        float playerX = player != null ? player.transform.position.x : 0f;
        bool fromRight = Mathf.Abs(rightX - playerX) > Mathf.Abs(leftX - playerX);
        x = fromRight ? rightX : leftX;
        direction = fromRight ? -1f : 1f;
        transform.position = new Vector3(x, SurfaceY() - depth, transform.position.z);
        fadeIn = 0f;
        alive = 0f;
        Color colour = baseColour;
        colour.a = 0f;
        sprite.color = colour;
        sprite.enabled = true;
    }

    private float SurfaceY()
    {
        if (surface == null || !surface.gameObject.activeInHierarchy)
        {
            surface = null;
            foreach (GameObject water in GameObject.FindGameObjectsWithTag("Water"))
            {
                Collider2D candidate = water.GetComponent<Collider2D>();
                if (candidate != null && !candidate.isTrigger) { surface = candidate; break; }
            }
        }

        return surface != null ? surface.bounds.max.y : transform.position.y + depth;
    }
}
