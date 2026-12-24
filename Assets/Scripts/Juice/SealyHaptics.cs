using UnityEngine;

/// <summary>
/// Phone vibration through the Hapthicks pack. Short taps for hits, a longer buzz for big moments.
/// Players can turn it off (PlayerPrefs "sealy.vibrate"). Does nothing in the editor or on Windows.
/// </summary>
public static class SealyHaptics
{
    private static float lastTime = -1f;

    public static bool Enabled
    {
        get { return PlayerPrefs.GetInt("sealy.vibrate", 1) == 1; }
        set { PlayerPrefs.SetInt("sealy.vibrate", value ? 1 : 0); PlayerPrefs.Save(); if (value) Tap(0.6f); }
    }

    /// <summary>Counts calls, so tests on PC can check the game asked for vibration.</summary>
    public static int Count { get; private set; }

    /// <summary>A short tap. strength 0-1.</summary>
    public static void Tap(float strength, float sharpness = 0.6f)
    {
        if (!Enabled) return;
        // Never buzz more than ~20 times a second; it feels like noise.
        if (Time.unscaledTime - lastTime < 0.05f) return;
        lastTime = Time.unscaledTime;
        Count++;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        try { Hapthicks.HapthicksPlayer.PlaySimpleTap(Mathf.Clamp01(strength), sharpness); } catch (System.Exception) { }
#endif
    }

    /// <summary>A longer buzz, for bombs, bosses and winning.</summary>
    public static void Buzz(float seconds, float strength)
    {
        if (!Enabled) return;
        lastTime = Time.unscaledTime;
        Count++;
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
        try { Hapthicks.HapthicksPlayer.PlayFlat(seconds, Mathf.Clamp01(strength), 0.4f); } catch (System.Exception) { }
#endif
    }
}
