using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections.Generic;
using System.Collections;

public class ValueDisplayUI : MonoBehaviour
{
    private const float ScaleSignThreshold = 0.0001f;
    private const float ValueChangeThreshold = 0.0001f;

    [Header("UI Components")]
    [SerializeField] private List<Image> fillImagesUI = new List<Image>();
    [SerializeField] private List<TMP_Text> valueTextsUI = new List<TMP_Text>();

    [Header("Icon Support")]
    [SerializeField] private Image iconImage; // NEW: Reference to the icon image


    [Header("Settings")]
    [SerializeField] private bool useThisColour = false;
    [SerializeField] private Color customColor = Color.white;
    [SerializeField] private bool useColorTransition = false;
    [SerializeField] private List<Color> colorStages = new List<Color> { Color.green, Color.yellow, Color.red };
    [SerializeField] private float animationDuration = 1f;
    [SerializeField] private bool showMaxAmount = false; // Display format option
    [SerializeField] private bool animateText = true; // New option to toggle text animation

    [Tooltip("When enabled, the text can display values beyond the max (e.g. '4/3'). " +
             "When disabled, the text is clamped to the max (e.g. always shows '3/3').")]
    [SerializeField] private bool allowOverloadDisplay = true;

    [Tooltip("When enabled, the display starts hidden, appears after its value changes, and hides again after the delay.")]
    [SerializeField] private bool showOnlyWhenValueChanges;

    [Tooltip("Seconds the display remains visible after the most recent value change.")]
    [SerializeField, Min(0f)] private float visibleDurationAfterValueChange = 2f;

    [Tooltip("Seconds used to fade the display out. Set to zero to hide immediately.")]
    [SerializeField, Min(0f)] private float visibilityFadeDuration = 0.2f;

    [Tooltip("Optional CanvasGroup controlling the complete display. One is created automatically when needed.")]
    [SerializeField] private CanvasGroup visibilityCanvasGroup;

    [Header("World Space Orientation")]
    [Tooltip("Keeps this display readable when an ancestor is mirrored with negative X or Y scale.")]
    [SerializeField] private bool maintainCorrectOrientationWhenParentFlips;

    [Tooltip("When enabled, vertical mirroring from an ancestor is corrected in addition to horizontal mirroring.")]
    [SerializeField] private bool correctVerticalParentFlip = true;

    [Header("Debug")]
    [SerializeField] private float currentValue;
    [SerializeField] private float maxValue; // Added to track max value
    [SerializeField] private float targetFillAmount;
    [SerializeField] private float currentFillAmount;

    private Coroutine currentAnimation;
    private Coroutine textAnimationCoroutine;
    private Coroutine visibilityCoroutine;
    private Vector3 orientationScaleMagnitude;
    private bool hasReceivedInitialValue;
    private bool hasInitializedDisplayValue;

    private void Awake()
    {
        CacheOrientationScale();
        InitializeConditionalVisibility();
        // Initialize values to prevent null reference issues
        currentValue = 0f;
        maxValue = 1f; // Default max value
        currentFillAmount = 0f;
        targetFillAmount = 0f;

        if (useThisColour)
        {
            SetUIColor(customColor);
        }
    }

    // NEW: Method to set the effect icon
    public void SetEffectIcon(Sprite iconSprite)
    {
        if (iconImage != null && iconSprite != null)
        {
            iconImage.sprite = iconSprite;
        }
    }

    private void InitializeConditionalVisibility()
    {
        if (!showOnlyWhenValueChanges)
            return;

        if (visibilityCanvasGroup == null)
            visibilityCanvasGroup = GetComponent<CanvasGroup>();
        if (visibilityCanvasGroup == null)
            visibilityCanvasGroup = gameObject.AddComponent<CanvasGroup>();

        SetDisplayVisibility(0f);
    }

    private void HandleValueVisibility(float previousValue, float updatedValue)
    {
        if (!showOnlyWhenValueChanges)
            return;

        if (!hasReceivedInitialValue)
        {
            hasReceivedInitialValue = true;
            SetDisplayVisibility(0f);
            return;
        }

        if (Mathf.Abs(updatedValue - previousValue) <= ValueChangeThreshold)
            return;

        if (visibilityCoroutine != null)
            StopCoroutine(visibilityCoroutine);
        if (!isActiveAndEnabled)
        {
            visibilityCoroutine = null;
            SetDisplayVisibility(1f);
            return;
        }
        visibilityCoroutine = StartCoroutine(ShowThenHideDisplay());
    }

    private IEnumerator ShowThenHideDisplay()
    {
        SetDisplayVisibility(1f);

        if (visibleDurationAfterValueChange > 0f)
            yield return new WaitForSeconds(visibleDurationAfterValueChange);

        if (visibilityFadeDuration > 0f)
        {
            float elapsedTime = 0f;
            while (elapsedTime < visibilityFadeDuration)
            {
                elapsedTime += Time.deltaTime;
                float normalizedTime = Mathf.Clamp01(elapsedTime / visibilityFadeDuration);
                SetDisplayVisibility(1f - normalizedTime);
                yield return null;
            }
        }

        SetDisplayVisibility(0f);
        visibilityCoroutine = null;
    }

    private void SetDisplayVisibility(float alpha)
    {
        if (visibilityCanvasGroup == null)
            return;

        bool isVisible = alpha > 0f;
        visibilityCanvasGroup.alpha = alpha;
        visibilityCanvasGroup.interactable = isVisible;
        visibilityCanvasGroup.blocksRaycasts = isVisible;
    }

    private void LateUpdate()
    {
        if (!maintainCorrectOrientationWhenParentFlips)
            return;

        ApplyOrientationCorrection();
    }

    private void CacheOrientationScale()
    {
        Vector3 localScale = transform.localScale;
        orientationScaleMagnitude = new Vector3(
            Mathf.Abs(localScale.x),
            Mathf.Abs(localScale.y),
            localScale.z);
    }

    private void ApplyOrientationCorrection()
    {
        Vector3 parentScale = transform.parent != null ? transform.parent.lossyScale : Vector3.one;
        Vector3 correctedScale = transform.localScale;

        if (orientationScaleMagnitude.x > ScaleSignThreshold)
            correctedScale.x = parentScale.x < 0f ? -orientationScaleMagnitude.x : orientationScaleMagnitude.x;

        if (correctVerticalParentFlip && orientationScaleMagnitude.y > ScaleSignThreshold)
            correctedScale.y = parentScale.y < 0f ? -orientationScaleMagnitude.y : orientationScaleMagnitude.y;

        correctedScale.z = orientationScaleMagnitude.z;
        transform.localScale = correctedScale;
    }

    private void OnDisable()
    {
        StopAllCoroutines();
        currentAnimation = null;
        textAnimationCoroutine = null;
        visibilityCoroutine = null;
    }

    private void Start()
    {
        // Set initial UI state
        UpdateFillAmount();

        // Preserve values supplied by another component before this Start runs.
        UpdateTextDisplay(currentValue);
    }

    /// <summary>Updates the display, retargeting an active fill animation without restarting it.</summary>
    public void UpdateValue(float newValue, float max)
    {
        if (!hasInitializedDisplayValue || !isActiveAndEnabled || animationDuration <= 0f)
        {
            SetValueInstant(newValue, max);
            return;
        }

        if (max <= 0)
        {
            Debug.LogError("Max value passed to UpdateValue is zero or negative! Cannot calculate fill amount.");
            return;
        }

        // Store the previous value for animation
        float previousValue = currentValue;

        // allowOverloadDisplay: store the raw value so text can exceed max (e.g. 4/3).
        // When disabled, clamp to max so text never exceeds the target (e.g. always 3/3).
        currentValue = allowOverloadDisplay ? Mathf.Max(0, newValue) : Mathf.Clamp(newValue, 0, max);
        maxValue = max; // Store max value for display formatting

        // Fill amount is always clamped to 0–1 regardless of display mode.
        targetFillAmount = Mathf.Clamp01(currentValue / max);
        HandleValueVisibility(previousValue, currentValue);

        // Continuous health decay changes the target every frame. Let the active
        // animation finish instead of repeatedly resetting its elapsed time to zero.
        if (currentAnimation == null)
            currentAnimation = StartCoroutine(AnimateFillAmount());

        // Update text with or without animation based on setting
        UpdateText(previousValue);
    }
    /// <summary>Sets only the bar fill image colors without changing text or icon colors.</summary>
    public void SetFillColor(Color newColor)
    {
        foreach (Image image in fillImagesUI)
        {
            if (image != null)
                image.color = newColor;
        }
    }



    public void SetUIColor(Color newColor)
    {
        foreach (Image image in fillImagesUI)
        {
            if (image != null)
            {
                image.color = newColor;
            }
        }

        foreach (TMP_Text text in valueTextsUI)
        {
            if (text != null)
            {
                text.color = newColor;
            }
        }
    }

    private IEnumerator AnimateFillAmount()
    {
        // Start from the current visual state
        float startFillAmount = currentFillAmount;
        float elapsedTime = 0f;

        while (elapsedTime < animationDuration)
        {
            currentFillAmount = Mathf.Lerp(startFillAmount, targetFillAmount, elapsedTime / animationDuration);
            UpdateFillAmount();
            elapsedTime += Time.deltaTime;
            yield return null;
        }

        // Ensure we reach the exact target value
        currentFillAmount = targetFillAmount;
        UpdateFillAmount();
        currentAnimation = null;
    }

    private void UpdateFillAmount()
    {
        foreach (Image image in fillImagesUI)
        {
            if (image != null)
            {
                image.fillAmount = currentFillAmount;
                if (useColorTransition && colorStages.Count > 1)
                {
                    image.color = GetTransitionColor(currentFillAmount);
                }
            }
        }

    }

    private Color GetTransitionColor(float fillAmount)
    {
        int lastIndex = colorStages.Count - 1;
        float scaledFill = fillAmount * lastIndex;
        int lowerIndex = Mathf.FloorToInt(scaledFill);
        int upperIndex = Mathf.Clamp(lowerIndex + 1, 0, lastIndex);
        float lerpFactor = scaledFill - lowerIndex;

        return Color.Lerp(colorStages[lowerIndex], colorStages[upperIndex], lerpFactor);
    }

    private void UpdateText(float previousValue)
    {
        // Stop any running text animation
        if (textAnimationCoroutine != null)
        {
            StopCoroutine(textAnimationCoroutine);
            textAnimationCoroutine = null;
        }

        if (animateText)
        {
            // Animate text value over time
            textAnimationCoroutine = StartCoroutine(AnimateTextValue(previousValue, currentValue));
        }
        else
        {
            // Update text instantly without animation
            UpdateTextDisplay(currentValue);
        }
    }

    // New helper method to update text display without animation
    private void UpdateTextDisplay(float value)
    {
        int displayInt = Mathf.RoundToInt(value);

        foreach (TMP_Text text in valueTextsUI)
        {
            if (text != null)
            {
                // Format the text based on the showMaxAmount setting
                if (showMaxAmount)
                    text.text = $"{displayInt}/{Mathf.RoundToInt(maxValue)}";
                else
                    text.text = displayInt.ToString();
            }
        }
    }

    private IEnumerator AnimateTextValue(float startValue, float targetValue)
    {
        float elapsed = 0f;
        float duration = animationDuration;

        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            float t = elapsed / duration;
            float interpolatedValue = Mathf.Lerp(startValue, targetValue, t);

            // Update the text display with the interpolated value
            UpdateTextDisplay(interpolatedValue);

            yield return null;
        }

        // Ensure final exact value is set
        UpdateTextDisplay(targetValue);
        textAnimationCoroutine = null;
    }

    // Public method to set values instantly without animation
    public void SetValueInstant(float newValue, float max)
    {
        if (max <= 0)
        {
            Debug.LogError("Max value passed to SetValueInstant is zero or negative!");
            return;
        }

        // Stop any running animations
        if (currentAnimation != null)
        {
            StopCoroutine(currentAnimation);
            currentAnimation = null;
        }

        if (textAnimationCoroutine != null)
        {
            StopCoroutine(textAnimationCoroutine);
            textAnimationCoroutine = null;
        }

        float previousValue = currentValue;

        // Set values directly — raw or clamped based on allowOverloadDisplay, fill always clamped.
        currentValue = allowOverloadDisplay ? Mathf.Max(0, newValue) : Mathf.Clamp(newValue, 0, max);
        maxValue = max; // Store max value for display formatting
        targetFillAmount = Mathf.Clamp01(currentValue / max);
        currentFillAmount = targetFillAmount;
        hasInitializedDisplayValue = true;
        HandleValueVisibility(previousValue, currentValue);

        // Update UI immediately
        UpdateFillAmount();

        // Update text without animation
        UpdateTextDisplay(currentValue);
    }
}
