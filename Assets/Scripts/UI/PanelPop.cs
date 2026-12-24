using UnityEngine;

/// <summary>
/// Plays a pop-in when a panel is shown: the backdrop fades in and the card scales up with a small overshoot.
/// Runs on real time because panels open while the game is paused.
/// </summary>
public class PanelPop : MonoBehaviour
{
    [Tooltip("Scales up. Usually the card in the middle of the panel.")]
    public RectTransform card;
    [Tooltip("Fades in. Usually on the panel root.")]
    public CanvasGroup fade;
    public float duration = 0.32f;
    [Tooltip("Sound from the audio library played when the panel opens. Leave empty for none.")]
    public string sound = "ui_open";

    private float time;
    private bool playing;

    private void OnEnable()
    {
        time = 0f;
        playing = true;
        Apply(0f);
        if (!string.IsNullOrEmpty(sound)) GameAudio.Play(sound, 0.7f, 0.03f);
    }

    private void Update()
    {
        if (!playing) return;
        time += Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float t = Mathf.Clamp01(time / duration);
        Apply(t);
        if (t >= 1f) playing = false;
    }

    private void Apply(float t)
    {
        if (fade != null) fade.alpha = Mathf.Clamp01(t * 2.5f);
        if (card != null) card.localScale = Vector3.one * Mathf.LerpUnclamped(0.75f, 1f, EaseOutBack(t));
    }

    private static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f;
        const float c3 = c1 + 1f;
        float u = t - 1f;
        return 1f + c3 * u * u * u + c1 * u * u;
    }
}
