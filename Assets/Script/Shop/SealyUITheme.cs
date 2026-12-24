using TMPro;
using UnityEngine;

/// <summary>
/// The cartoon look for screens built in code (shop, world map, ads): GUIPackCartoon buttons, panels,
/// font and icons. Filled in by "Sealy Bounce/Setup/Use cartoon UI pack"; lives in Resources/SealyUITheme.
/// </summary>
[CreateAssetMenu(menuName = "Sealy Bounce/UI Theme")]
public class SealyUITheme : ScriptableObject
{
    public TMP_FontAsset font;

    [Tooltip("Button pictures, one per colour. The colour list below says which is which.")]
    public Sprite[] buttons;
    public Color[] buttonColours;
    [Tooltip("Round buttons (world map levels), same order as buttons.")]
    public Sprite[] circles;

    public Sprite panel;
    public Sprite headline;
    public Sprite coin;
    public Sprite coinBag;
    public Sprite coinChest;
    public Sprite coinPile;
    public Sprite lockIcon;
    public Sprite star;
    public Sprite heart;
    public Sprite adIcon;
    public Sprite close;
    public Sprite levelMapBackground;

    [Header("Game art for the live map and menu")]
    public Sprite penguin;
    public Sprite penguin2;
    public Sprite crate;
    public Sprite shrimp;
    public Sprite waves;

    private static SealyUITheme loaded;
    private static bool tried;

    public static SealyUITheme Current
    {
        get
        {
            if (!tried) { loaded = Resources.Load<SealyUITheme>("SealyUITheme"); tried = true; }
            return loaded;
        }
    }

    /// <summary>The button picture closest to a colour.</summary>
    public Sprite ButtonFor(Color colour, bool round = false)
    {
        var list = round ? circles : buttons;
        if (list == null || list.Length == 0 || buttonColours == null) return null;
        int best = 0;
        float bestD = float.MaxValue;
        for (int i = 0; i < buttonColours.Length && i < list.Length; i++)
        {
            Color c = buttonColours[i];
            float d = (c.r - colour.r) * (c.r - colour.r) + (c.g - colour.g) * (c.g - colour.g) + (c.b - colour.b) * (c.b - colour.b);
            if (d < bestD && list[i] != null) { bestD = d; best = i; }
        }
        return list[best];
    }
}
