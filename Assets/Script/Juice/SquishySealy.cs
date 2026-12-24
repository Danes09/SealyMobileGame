using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Makes Sealy look soft and squishy: a spring squashes and stretches Sealy's pictures (never the colliders).
/// Sealy stretches when moving fast, squashes on sudden stops, landings and hits, then wobbles back.
/// Added to the player by SealySkin when a level loads. Call SquishySealy.Poke() from game events.
/// </summary>
public class SquishySealy : MonoBehaviour
{
    [Tooltip("How stiff the jelly is. Lower = slower, bigger wobble.")]
    public float stiffness = 240f;
    [Tooltip("How fast the wobble dies down.")]
    public float damping = 9f;
    [Tooltip("How much a sudden change of speed squashes Sealy.")]
    public float impactSquash = 0.03f;
    [Tooltip("How much speed stretches Sealy.")]
    public float speedStretch = 0.012f;

    private static SquishySealy instance;
    private readonly List<Transform> visuals = new List<Transform>();
    private readonly List<Vector3> baseScales = new List<Vector3>();
    private Rigidbody2D body;
    private Vector2 lastVelocity;
    private float squash, squashSpeed, stretch;

    /// <summary>Kick the jelly. Negative = squash flat, positive = stretch tall.</summary>
    public static void Poke(float amount)
    {
        if (instance != null) instance.squashSpeed += amount * 14f;
    }

    private void Awake()
    {
        instance = this;
        body = GetComponent<Rigidbody2D>();
        // Only the pictures: direct children that draw Sealy, so colliders and triggers keep their size.
        foreach (Transform child in transform)
        {
            if (child.GetComponentInChildren<SpriteRenderer>(true) == null) continue;
            if (child.GetComponent<Collider2D>() != null) continue;
            visuals.Add(child);
            baseScales.Add(child.localScale);
        }
        if (body != null) lastVelocity = body.linearVelocity;
    }

    private void OnDestroy()
    {
        if (instance == this) instance = null;
    }

    private void FixedUpdate()
    {
        if (body == null) return;
        Vector2 v = body.linearVelocity;
        float change = (v - lastVelocity).magnitude;
        // A hard change of speed in one step (landing, bouncing off a wall, launching out of the water).
        if (change > 2.5f) squashSpeed -= Mathf.Min(change * impactSquash, 0.35f) * 14f;
        lastVelocity = v;
    }

    private void LateUpdate()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        if (dt <= 0f) return;

        // Spring back to round, overshooting a little so it wobbles like jelly.
        squashSpeed += (-stiffness * squash - damping * squashSpeed) * dt;
        squash = Mathf.Clamp(squash + squashSpeed * dt, -0.3f, 0.3f);

        // Long and thin while flying or swimming fast; a slow breath when still.
        float speed = body != null ? body.linearVelocity.magnitude : 0f;
        float targetStretch = Mathf.Min(speed * speedStretch, 0.12f) + 0.015f * Mathf.Sin(Time.time * 3.2f);
        stretch = Mathf.Lerp(stretch, targetStretch, 1f - Mathf.Exp(-10f * dt));

        float s = squash + stretch;
        var factor = new Vector3(1f - s * 0.6f, 1f + s, 1f);
        for (int i = 0; i < visuals.Count; i++)
            if (visuals[i] != null) visuals[i].localScale = Vector3.Scale(baseScales[i], factor);
    }
}
