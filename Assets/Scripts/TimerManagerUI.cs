using UnityEngine;
using TMPro;
using UnityEngine.UI;
using System.Collections;
using System.Collections.Generic;

public class TimerManagerUI : MonoBehaviour
{
    [SerializeField] private Image timerFillImageUI;
    [SerializeField] private TMP_Text timerTextUI;
    [SerializeField] private bool useColorTransition = false;
    [Tooltip("When enabled, the radial fill grows from empty to full while the displayed number still counts down.")]
    [SerializeField] private bool fillUpOverTime;
    [SerializeField] private List<Color> colorStages = new List<Color> { Color.green, Color.yellow, Color.red };

    [Header("Time Display Format")]
    [SerializeField] private TimeDisplayFormat timeFormat = TimeDisplayFormat.SecondsOnly;
    [SerializeField] private bool showLeadingZeros = true;

    public Color newUIColour = Color.white;

    public enum TimeDisplayFormat
    {
        SecondsOnly,      // "30"
        MinutesOnly,      // "1" (shows only minutes when >= 60 seconds)
        MinutesAndSeconds // "01:30" (MM:SS format)
    }

    private const float ZeroSeconds = 0f;
    private const float FullRatio = 1f;

    private Coroutine currentTimerCoroutine;
    private float remainingSeconds;
    private float timerDuration;
    private System.Action completionCallback;
    private bool externallyDrivenDisplay;

    /// <summary>Gets the remaining time, including after the timer is stopped.</summary>
    public float RemainingSeconds => remainingSeconds;

    /// <summary>Gets whether the timer is actively counting down.</summary>
    public bool IsRunning { get; private set; }

    /// <summary>Replaces the current timer and invokes onComplete once when time runs out.</summary>
    public void StartTimer(float duration, System.Action onComplete)
    {
        if (timerFillImageUI == null || timerTextUI == null)
        {
            Debug.LogError("Timer UI components (Image or Text) not assigned in the prefab.");
            return;
        }

        if (!isActiveAndEnabled || float.IsNaN(duration) || float.IsInfinity(duration))
        {
            return;
        }

        StopTimer();
        externallyDrivenDisplay = false;
        remainingSeconds = Mathf.Max(ZeroSeconds, duration);
        timerDuration = remainingSeconds;
        completionCallback = onComplete;
        IsRunning = true;
        RefreshTimerUI();

        if (remainingSeconds <= ZeroSeconds)
        {
            CompleteTimer();
            return;
        }

        currentTimerCoroutine = StartCoroutine(TimerCountdown());
        Debug.Log($"Started new timer for {duration} seconds");
    }

    /// <summary>
    /// Displays an owner's countdown without starting a second clock or invoking completion callbacks.
    /// Safe before activation; subsequent calls keep number, fill and transition colour synchronized.
    /// </summary>
    public void SetCountdownDisplay(float secondsRemaining, float durationSeconds)
    {
        if (float.IsNaN(secondsRemaining) || float.IsInfinity(secondsRemaining) ||
            float.IsNaN(durationSeconds) || float.IsInfinity(durationSeconds))
            return;

        if (!externallyDrivenDisplay)
        {
            StopTimer();
            externallyDrivenDisplay = true;
        }
        remainingSeconds = Mathf.Max(ZeroSeconds, secondsRemaining);
        timerDuration = Mathf.Max(remainingSeconds, durationSeconds);
        RefreshTimerUI();
    }

    /// <summary>Stops the timer without completing it or clearing its remaining time.</summary>
    public void StopTimer()
    {
        IsRunning = false;
        completionCallback = null;
        if (currentTimerCoroutine != null)
        {
            StopCoroutine(currentTimerCoroutine);
            currentTimerCoroutine = null;
            Debug.Log("Timer stopped manually");
        }
    }

    /// <summary>
    /// Applies a signed time adjustment and returns the actual clamped change.
    /// Nonfinite adjustments and stopped timers return zero. Reaching zero completes immediately.
    /// </summary>
    public float AdjustRemainingTime(float seconds)
    {
        if (!IsRunning || !isActiveAndEnabled || float.IsNaN(seconds) || float.IsInfinity(seconds))
        {
            return ZeroSeconds;
        }

        float previousRemainingSeconds = remainingSeconds;
        remainingSeconds = (float)System.Math.Min(float.MaxValue,
            System.Math.Max(ZeroSeconds, (double)remainingSeconds + seconds));
        timerDuration = Mathf.Max(timerDuration, remainingSeconds);
        float appliedSeconds = remainingSeconds - previousRemainingSeconds;
        RefreshTimerUI();

        if (remainingSeconds <= ZeroSeconds)
        {
            CompleteTimer();
        }

        return appliedSeconds;
    }

    private void OnDisable()
    {
        StopTimer();
    }

    public void ChangeUIColor(Color newColor)
    {
        newUIColour = newColor;
        if (timerFillImageUI != null)
        {
            timerFillImageUI.color = newUIColour;
        }
        else
        {
            Debug.LogError("Timer UI Image component is not assigned.");
        }
    }

    public void SetTimeFormat(TimeDisplayFormat format)
    {
        timeFormat = format;
    }

    public void SetShowLeadingZeros(bool showZeros)
    {
        showLeadingZeros = showZeros;
    }

    private string FormatTime(float timeInSeconds)
    {
        int totalSeconds = Mathf.CeilToInt(timeInSeconds);
        
        switch (timeFormat)
        {
            case TimeDisplayFormat.SecondsOnly:
                return totalSeconds.ToString();
                
            case TimeDisplayFormat.MinutesOnly:
                int minutes = Mathf.CeilToInt(timeInSeconds / 60f);
                return minutes.ToString();
                
            case TimeDisplayFormat.MinutesAndSeconds:
                int mins = totalSeconds / 60;
                int secs = totalSeconds % 60;
                
                if (showLeadingZeros)
                    return string.Format("{0:D2}:{1:D2}", mins, secs);
                else
                    return string.Format("{0}:{1:D2}", mins, secs);
                    
            default:
                return totalSeconds.ToString();
        }
    }

    public void SetImageIcon(Sprite iconSprite)
    {
        if (timerFillImageUI != null && iconSprite != null)
        {
            timerFillImageUI.sprite = iconSprite;
        }
    }

    private IEnumerator TimerCountdown()
    {
        while (IsRunning)
        {
            yield return null;

            if (!IsRunning)
            {
                yield break;
            }

            remainingSeconds = Mathf.Max(ZeroSeconds, remainingSeconds - Time.deltaTime);
            RefreshTimerUI();

            if (remainingSeconds <= ZeroSeconds)
            {
                currentTimerCoroutine = null;
                CompleteTimer();
                yield break;
            }
        }
    }

    private void RefreshTimerUI()
    {
        float remainingRatio = timerDuration > ZeroSeconds
            ? Mathf.Clamp01(remainingSeconds / timerDuration)
            : ZeroSeconds;

        if (timerFillImageUI != null)
        {
            timerFillImageUI.fillAmount = fillUpOverTime ? FullRatio - remainingRatio : remainingRatio;
            if (useColorTransition && colorStages.Count > 1)
            {
                timerFillImageUI.color = GetTransitionColor(FullRatio - remainingRatio);
            }
        }

        if (timerTextUI != null)
        {
            timerTextUI.text = FormatTime(remainingSeconds);
        }
    }

    private void CompleteTimer()
    {
        if (!IsRunning)
        {
            return;
        }

        System.Action onComplete = completionCallback;
        StopTimer();
        Debug.Log("Timer countdown completed");
        onComplete?.Invoke();
    }

    private Color GetTransitionColor(float progress)
    {
        int lastIndex = colorStages.Count - 1;
        float scaledProgress = progress * lastIndex;
        int lowerIndex = Mathf.FloorToInt(scaledProgress);
        int upperIndex = Mathf.Clamp(lowerIndex + 1, 0, lastIndex);
        float lerpFactor = scaledProgress - lowerIndex;

        return Color.Lerp(colorStages[lowerIndex], colorStages[upperIndex], lerpFactor);
    }
}
