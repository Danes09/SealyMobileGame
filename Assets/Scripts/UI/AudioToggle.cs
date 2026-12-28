using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// A button that turns the music or the sound effects on and off. The choice is saved.
/// </summary>
[RequireComponent(typeof(Button))]
public class AudioToggle : MonoBehaviour
{
    public enum Kind { Music, Sound, Vibration, Christmas, SlowAim, Joystick }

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
        get { return kind == Kind.Music ? GameAudio.MusicOn : kind == Kind.Sound ? GameAudio.SoundOn : kind == Kind.Christmas ? SeasonEvent.Enabled : kind == Kind.SlowAim ? KickAim.Setting != KickAim.Mode.Off : kind == Kind.Joystick ? DragStick.ShowStick : SealyHaptics.Enabled; }
    }

    private void Toggle()
    {
        if (kind == Kind.Music) GameAudio.MusicOn = !GameAudio.MusicOn;
        else if (kind == Kind.Sound) GameAudio.SoundOn = !GameAudio.SoundOn;
        else if (kind == Kind.Christmas)
        {
            // Turning the Christmas look on or off reloads the screen so snow, lights and music change at once.
            SeasonEvent.Enabled = !SeasonEvent.Enabled;
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().name);
            return;
        }
        // AIR, ALWAYS, OFF and round again.
        else if (kind == Kind.SlowAim) KickAim.Setting = (KickAim.Mode)(((int)KickAim.Setting + 1) % 3);
        else if (kind == Kind.Joystick) DragStick.ShowStick = !DragStick.ShowStick;
        else SealyHaptics.Enabled = !SealyHaptics.Enabled;
        Refresh();
    }

    private void Refresh()
    {
        bool on = IsOn;
        if (background != null) background.sprite = on ? onSprite : offSprite;
        if (label != null) label.text = !on ? "OFF" : kind != Kind.SlowAim ? "ON" : KickAim.Setting == KickAim.Mode.Air ? "AIR" : "ALWAYS";
        if (icon != null)
        {
            Color colour = icon.color;
            colour.a = on ? 1f : 0.45f;
            icon.color = colour;
        }
    }
}
