using TMPro;
using UnityEngine;

/// <summary>
/// Art used by the effects code. The asset lives at Assets/Resources/SealyJuiceConfig.
/// </summary>
[CreateAssetMenu(menuName = "Sealy Bounce/Juice Config")]
public class JuiceConfig : ScriptableObject
{
    [Header("Floating text")]
    public TMP_FontAsset font;
    public Material textMaterial;

    [Header("Particle sprites")]
    public Sprite soft;
    public Sprite dot;
    public Sprite star;
    public Sprite bubble;
    public Sprite chip;
}
