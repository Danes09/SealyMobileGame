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

    [Tooltip("Sealy's picture, for menus that have no Sealy in them (shop previews).")]
    public Sprite sealy;

    // Ready-made particle effects from the asset packs (Cartoon FX Remaster). They play on top of the
    // code-made bursts. Empty fields are skipped. Filled in by Sealy Bounce > Setup > Use asset pack effects.
    [Header("Pack effects")]
    public GameObject fxBallHit;
    public GameObject fxCrateBreak;
    public GameObject fxEnemyHit;
    public GameObject fxArmourHit;
    public GameObject fxEnemyDefeated;
    public GameObject fxBomb;
    public GameObject fxHeal;
    public GameObject fxEnergy;
    public GameObject fxPoints;
    public GameObject fxFood;
    public GameObject fxSplash;
    public GameObject fxRipple;
    public GameObject fxStun;
    [Tooltip("Size of the pack effects in the game world; the packs are made for bigger scenes.")]
    public float fxScale = 0.45f;
}
