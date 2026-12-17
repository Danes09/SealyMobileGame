using TMPro;
using UnityEngine;

/// <summary>
/// A number or word that pops up, drifts upward, fades and removes itself. Created by Juice.Text.
/// </summary>
public class FloatingText : MonoBehaviour
{
    [Tooltip("Seconds on screen.")]
    public float life = 0.9f;
    [Tooltip("How fast it drifts upward at the start.")]
    public float rise = 1.6f;
    [Tooltip("Sideways drift. Set at random unless the creator overrides it.")]
    public float drift;

    private TextMeshPro text;
    private float age;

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
        float t = age / life;
        if (t >= 1f)
        {
            Destroy(gameObject);
            return;
        }

        transform.position += new Vector3(drift, rise * (1f - t), 0f) * dt;

        // Pop in past full size, settle, then shrink a little at the end.
        float popIn = Mathf.Min(0.15f, 0.135f / life);   // the pop takes the same real time however long the text stays
        float scale = t < popIn ? Mathf.Lerp(0f, 1.25f, t / popIn)
                    : t < popIn * 2f ? Mathf.Lerp(1.25f, 1f, (t - popIn) / popIn)
                    : 1f;
        transform.localScale = Vector3.one * scale;

        Color colour = text.color;
        float fadeFrom = Mathf.Max(0.6f, 1f - 0.36f / life);
        colour.a = t < fadeFrom ? 1f : 1f - (t - fadeFrom) / (1f - fadeFrom);
        text.color = colour;
    }
}
