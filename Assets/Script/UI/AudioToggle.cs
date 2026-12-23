using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A button that turns the music or the sound effects on and off. The choice is saved.
/// </summary>
[RequireComponent(typeof(Button))]
public class AudioToggle : MonoBehaviour
{
    public enum Kind { Music, Sound, Vibration }

    public Kind kind;
    public Image background;
    public Sprite onSprite;
    public Sprite offSprite;
    [Tooltip("Optional. Shows ON or OFF.")]
    public TMP_Text label;
    [Tooltip("Optional. Dimmed when off.")]
    public Graphic icon;

    private void Awake()
    {
        GetComponent<Button>().onClick.AddListener(Toggle);
    }

    private void OnEnable()
    {
        Refresh();
    }

    private bool IsOn
    {
        get { return kind == Kind.Music ? GameAudio.MusicOn : kind == Kind.Sound ? GameAudio.SoundOn : SealyHaptics.Enabled; }
    }

    private void Toggle()
    {
        if (kind == Kind.Music) GameAudio.MusicOn = !GameAudio.MusicOn;
        else if (kind == Kind.Sound) GameAudio.SoundOn = !GameAudio.SoundOn;
        else SealyHaptics.Enabled = !SealyHaptics.Enabled;
        Refresh();
    }

    private void Refresh()
    {
        bool on = IsOn;
        if (background != null) background.sprite = on ? onSprite : offSprite;
        if (label != null) label.text = on ? "ON" : "OFF";
        if (icon != null)
        {
            Color colour = icon.color;
            colour.a = on ? 1f : 0.45f;
            icon.color = colour;
        }
    }
}
