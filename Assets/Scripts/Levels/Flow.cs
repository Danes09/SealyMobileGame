using UnityEngine;

/// <summary>
/// Water that pushes Sealy to one side and wind that pushes the ball, for some seconds; then a pause, then the other way.
/// With both, they always push opposite ways. Arrows in the water and gusts in the air show it, faintly one second early.
/// The ball's path lines and the landing ring count the wind in.
/// </summary>
public class Flow : MonoBehaviour
{
    public const float Rest = 2.2f, Warn = 1f, Blow = 5.5f, Ramp = 0.5f;
    private const int Marks = 7;

    /// <summary>Speed of the water now (Sealy drifts this fast), negative to the left.</summary>
    public static float Current { get; private set; }
    /// <summary>Push of the wind on the ball now, negative to the left.</summary>
    public static float Wind { get; private set; }

    private float current, wind, clock;
    private float side = 1f;
    private bool heard;
    private Transform[] arrows, gusts;

    public void Set(float water, float air)
    {
        current = water; wind = air;
        clock = -2.5f;                       // the level's name first
        if (water > 0f) arrows = MakeMarks("chevron", 0.42f, 47);
        if (air > 0f) gusts = MakeMarks("gust", 1.3f, 3);
    }

    private Transform[] MakeMarks(string picture, float width, int order)
    {
        var marks = new Transform[Marks];
        for (int i = 0; i < Marks; i++)
        {
            var r = LevelPlans.Picture(transform, picture, Vector2.zero, width, order);
            r.color = Color.clear;
            marks[i] = r.transform;
        }
        return marks;
    }

    private void OnDisable() { Current = Wind = 0f; }

    private void Update()
    {
        clock += Time.deltaTime;
        if (clock >= Rest + Warn + Blow) { clock = 0f; side = -side; heard = false; }
        float since = clock - Rest - Warn;
        float power = TapReceiver.gameInputBlocked ? 0f : Mathf.Clamp01(Mathf.Min(since / Ramp, (Blow - since) / Ramp));
        Current = current * side * power;
        Wind = wind * (current > 0f ? -side : side) * power;
        if (since > 0f && !heard) { heard = true; GameAudio.Play(wind > 0f ? "splash" : "bubbles", 0.5f, 0f, 0.6f); }

        float show = Mathf.Max(power * 0.7f, clock > Rest && since < 0f && !TapReceiver.gameInputBlocked ? 0.28f + 0.12f * Mathf.Sin(Time.time * 14f) : 0f);
        float water; Rect area;
        if (!PlayArea.TryWaterTop(out water) || !PlayArea.TryGet(out area)) return;
        Draw(arrows, side, show, area, water - 3.1f, water - 0.5f, 2.2f);
        Draw(gusts, current > 0f ? -side : side, show, area, water + 1f, water + 5f, 4.5f);
    }

    // Marks drift across between the walls and fade in and out at the ends.
    private static void Draw(Transform[] marks, float side, float show, Rect area, float low, float high, float speed)
    {
        if (marks == null) return;
        for (int i = 0; i < marks.Length; i++)
        {
            var r = marks[i].GetComponent<SpriteRenderer>();
            float along = Mathf.Repeat(Time.time * speed / area.width + i * 0.381f, 1f);
            float half = r.bounds.extents.x;
            float x = Mathf.Lerp(area.xMin + half, area.xMax - half, side > 0f ? along : 1f - along);
            marks[i].position = new Vector3(x, Mathf.Lerp(low, high, (i + 0.5f) / marks.Length), 0f);
            r.flipX = side < 0f;
            r.color = new Color(1f, 1f, 1f, show * Mathf.Clamp01(Mathf.Min(along, 1f - along) * 5f));
        }
    }
}
