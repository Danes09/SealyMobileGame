using TMPro;
using UnityEngine;

/// <summary>
/// A number or word that pops up, drifts upward, fades and removes itself. Created by Juice.Text.
/// </summary>
public class FloatingText : MonoBehaviour
{
    private const float Life = 0.9f;

    private TextMeshPro text;
    private float age;
    private float drift;

    private void Awake()
    {
        text = GetComponent<TextMeshPro>();
        drift = Random.Range(-0.3f, 0.3f);
        transform.localScale = Vector3.zero;
    }

    private void Update()
    {
        // Real time, so the last "+10" still finishes when the level ends and the game pauses.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        age += dt;
        float t = age / Life;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += new Vector3(drift, 1.6f * (1f - t), 0f) * dt;

        // Pop in past full size, settle, then shrink a little at the end.
        float scale = t < 0.15f ? Mathf.Lerp(0f, 1.25f, t / 0.15f)
                    : t < 0.3f ? Mathf.Lerp(1.25f, 1f, (t - 0.15f) / 0.15f)
                    : 1f;
        transform.localScale = Vector3.one * scale;

        Color colour = text.color;
        colour.a = t < 0.6f ? 1f : 1f - (t - 0.6f) / 0.4f;
        text.color = colour;
    }
}
