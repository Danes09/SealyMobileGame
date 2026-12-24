using UnityEngine;

/// <summary>
/// Keeps a UI element gently alive: it floats up and down, tilts and breathes. Used on the logo and on icons.
/// </summary>
public class UIBob : MonoBehaviour
{
    [Tooltip("How far it floats up and down, in UI units.")]
    public float height = 12f;
    [Tooltip("How far it tilts, in degrees.")]
    public float tilt = 0f;
    [Tooltip("How much it grows and shrinks (0.05 = 5%).")]
    public float pulse = 0f;
    public float speed = 1.6f;

    private RectTransform rect;
    private Vector2 basePosition;
    private Vector3 baseScale;
    private float phase;

    private void Awake()
    {
        rect = (RectTransform)transform;
        basePosition = rect.anchoredPosition;
        baseScale = rect.localScale;
        phase = Random.value * 6f;
    }

    /// <summary>Moves the spot it floats around.</summary>
    public void Shift(Vector2 by)
    {
        if (rect != null) basePosition += by;   // before Awake the new place is picked up there
        ((RectTransform)transform).anchoredPosition += by;
    }

    private void OnDisable()
    {
        rect.anchoredPosition = basePosition;
        rect.localScale = baseScale;
        rect.localRotation = Quaternion.identity;
    }

    private void Update()
    {
        float t = Time.unscaledTime * speed + phase;
        rect.anchoredPosition = basePosition + new Vector2(0f, Mathf.Sin(t) * height);
        if (tilt != 0f) rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.7f) * tilt);
        if (pulse != 0f) rect.localScale = baseScale * (1f + Mathf.Sin(t * 1.3f) * pulse);
    }
}
