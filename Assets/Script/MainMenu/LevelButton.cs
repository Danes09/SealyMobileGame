using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Put on a level-select button. Until its level is unlocked the button is disabled and shows a lock.
/// Refreshes every time the level list is opened.
/// </summary>
[RequireComponent(typeof(Button))]
public class LevelButton : MonoBehaviour
{
    [Tooltip("Level number this button starts (1 = GameLevel_C01_L01).")]
    public int level = 1;

    [Range(0f, 1f)]
    [Tooltip("Only used when there is no lock icon: how see-through the label gets when locked.")]
    public float lockedLabelAlpha = 0.35f;

    [Header("Optional lock look")]
    [Tooltip("Shown only while the level is locked.")]
    public GameObject lockIcon;
    [Tooltip("Hidden while the level is locked (the level number).")]
    public GameObject label;
    public Sprite unlockedSprite;
    public Sprite lockedSprite;

    private void OnEnable()
    {
        Refresh();
    }

    public void Refresh()
    {
        bool unlocked = LevelProgress.IsUnlocked(level);

        Button button = GetComponent<Button>();
        button.interactable = unlocked;

        if (lockIcon != null)
        {
            lockIcon.SetActive(!unlocked);
            if (label != null) label.SetActive(unlocked);

            var image = button.targetGraphic as Image;
            if (image != null && unlockedSprite != null && lockedSprite != null)
                image.sprite = unlocked ? unlockedSprite : lockedSprite;
            return;
        }

        // No lock icon: dim the label instead; the button's own tint only affects its background image.
        foreach (Graphic graphic in GetComponentsInChildren<Graphic>(true))
        {
            if (graphic == button.targetGraphic)
                continue;

            Color colour = graphic.color;
            colour.a = unlocked ? 1f : lockedLabelAlpha;
            graphic.color = colour;
        }
    }
}
