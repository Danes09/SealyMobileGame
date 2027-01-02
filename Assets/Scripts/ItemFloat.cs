using UnityEngine;

/// <summary>
/// Same rule for every item, whatever its size. Good things (heal, energy, points, food) float up to just under the
/// surface where Sealy can grab them. Bad things (bombs) sink to the sand, so they are easy to tell apart and to avoid.
/// Food also sinks while Tuf is hungry, to the bottom for Tuf to eat.
/// Added to items automatically by ItemDataScript.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class ItemFloat : MonoBehaviour
{
    private const float FloatDepth = 0.35f;     // how far under the surface floating items rest
    private const float RiseSpeed = 2.5f;
    private const float SinkSpeed = 1.3f;

    private Rigidbody2D rb;
    private bool inWater;
    private bool sinks;
    private float phase;
    private float restTime;

    /// <summary>True for bombs, and for food in a level where Tuf still needs feeding.</summary>
    public bool Sinks { get { return sinks; } }
    [HideInInspector] public ItemDrop type = ItemDrop.ITEM_POINTS;
    public bool InWater { get { return inWater; } }

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        sinks = type == ItemDrop.ITEM_BOMB || (type == ItemDrop.ITEM_FOOD && TufCharacterScript.AnyHungry());
        phase = Random.Range(0f, 6.28f);
    }

    private void FixedUpdate()
    {
        if (rb == null || rb.bodyType == RigidbodyType2D.Static) return;   // stopped by Tuf's food tray

        float surface;
        if (!PlayArea.TryWaterTop(out surface)) return;

        if (!inWater)
        {
            // Never fall out of the level while still in the air.
            bool outside;
            Vector2 kept = PlayArea.Clamp(rb.position, 0.2f, out outside);
            if (outside) { rb.position = kept; rb.linearVelocity = Vector2.zero; }

            // The water line is solid in some levels, so items can rest on top of it: that counts as in the water too.
            // Stuck on something above the water (the ball, a crate, a cage) for a moment: drop in anyway.
            restTime = rb.linearVelocity.sqrMagnitude < 0.04f ? restTime + Time.fixedDeltaTime : 0f;
            if (rb.position.y > surface + 0.4f && restTime < 0.6f) return;
            inWater = true;
            rb.bodyType = RigidbodyType2D.Kinematic;
            rb.useFullKinematicContacts = true;   // still touches Sealy, Tuf and the food tray
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
            // Only now: in the air a bigger box would leave the item hovering over a ledge.
            if (!sinks) ItemSize.EasyToGrab(gameObject, 1.35f);
        }

        Vector2 p = rb.position;
        float dt = Time.fixedDeltaTime;
        if (sinks)
            p.y -= SinkSpeed * dt;
        else
            p.y = Mathf.MoveTowards(p.y, surface - FloatDepth + Mathf.Sin(Time.time * 2f + phase) * 0.06f, RiseSpeed * dt);

        bool moved;
        p = PlayArea.Clamp(p, 0.2f, out moved);
        rb.MovePosition(p);
    }
}
