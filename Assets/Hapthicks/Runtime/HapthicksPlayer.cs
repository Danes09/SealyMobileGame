// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using System;
using System.Text;
using System.Globalization;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using UnityEngine;
using System.Timers;

namespace Hapthicks
{

    // Predefined Android vibration effects (Android 10+)
    public enum AndroidPredefinedEffect
    {
        Click = 0,
        DoubleClick = 1,
        Tick = 2,
        Thud = 3,
        Pop = 4,
        HeavyClick = 5,
        TextureTick = 6
    }

    // Predefined iOS haptic feedback types
    public enum iOSPredefinedEffect
    {
        NotificationError = 0,
        NotificationSuccess = 1,
        NotificationWarning = 2,
        ImpactLight = 3,
        ImpactMedium = 4,
        ImpactHeavy = 5,
        ImpactSoft = 6,
        ImpactRigid = 7,
        SelectionFeedback = 8
    }

    // Holds info about a single haptic being played
    public class HapticInfo
    {
        public IntPtr IosHandle { get; private set; } // Ref for native iOS haptic
        public float AddedTime { get; private set; }  // When haptic was triggered
        public float Duration { get; private set; }   // How long it lasts
        public float NoAmplitudeAndroidThreshold { get; private set; } // Threshold for no amplitude control on Android
        public bool InvertThreshold { get; private set; } // Whether to invert the threshold for Android
        public float EndTime => AddedTime + Duration; // Cached, avoids recompute
        public List<float> T { get; private set; }        // Time points of envelope
        public List<float> Intens { get; private set; }   // Intensity envelope
        public List<float> Sharp { get; private set; }    // Sharpness envelope

        // Creates a new HapticInfo for tracking
        public HapticInfo(
            List<float> t,
            List<float> intens,
            List<float> sharp,
            float playbackTime,
            float noAmplitudeControlAndroidThreshold,
            bool invertThreshold)
        {
            T = t;
            Intens = intens;
            Sharp = sharp;
            Duration = t[^1];
            NoAmplitudeAndroidThreshold = noAmplitudeControlAndroidThreshold;
            InvertThreshold = invertThreshold;
            AddedTime = playbackTime;
        }

        public void SetIOSHandle(IntPtr h) => IosHandle = h; // Assign native handle
    }

    // Static haptic manager for both platforms
    public static class HapthicksPlayer
    {
        public static float PlaybackTime { get; private set; } = 0.0f; // Time since any haptic started
        private static readonly List<HapticInfo> _hapticInfos = new List<HapticInfo>(); // Active haptics
        private static readonly List<HapticInfo> _hapticInfoToRemove = new();          // Used in tick for removal
        private static readonly object _hapticsLock = new();
        private static Timer _timer; // System timer for updating PlaybackTime
        public static Action<HapticInfo> OnHapticEnded;   // Event when a haptic ends
        public static Action<HapticInfo> OnHapticStarted; // Event when a haptic starts

#if UNITY_ANDROID && !UNITY_EDITOR
    // Ensures Android objects are initialized before any method is used
    static HapthicksPlayer()
    {
        _ = unityActivity;
        _ = vibrator;
        _ = sdkInt;
    }
#endif


        // Registers new haptic and starts timer if needed
        private static HapticInfo AddHapticInfo(List<float> t, List<float> intens, List<float> sharp, float noAmplitudeControlAndroidThreshold, bool invertThreshold = false)
        {
            Timer timerToStart = null;
            HapticInfo hapticInfo;

            lock (_hapticsLock)
            {
                if (_timer == null)
                {
                    _timer = new Timer(10); // 10ms interval (100 Hz)
                    _timer.Elapsed += OnTimerElapsed;
                    timerToStart = _timer;
                }

                float playbackTime = PlaybackTime;
                hapticInfo = new HapticInfo(t, intens, sharp, playbackTime, noAmplitudeControlAndroidThreshold, invertThreshold);
                _hapticInfos.Add(hapticInfo);
            }

            timerToStart?.Start();
            OnHapticStarted?.Invoke(hapticInfo);
            return hapticInfo;
        }

        // Remove a finished or stopped haptic
        private static void RemoveHapticInfo(HapticInfo hapticInfo)
        {
            if (hapticInfo == null) return;

#if UNITY_IOS && !UNITY_EDITOR
    if (hapticInfo.IosHandle != IntPtr.Zero)
    {
        StopHaptic_NS(hapticInfo.IosHandle);
        CFRelease(hapticInfo.IosHandle);
        hapticInfo.SetIOSHandle(IntPtr.Zero);
    }
#endif

            Timer timerToStop = null;

            lock (_hapticsLock)
            {
                if (!_hapticInfos.Remove(hapticInfo))
                    return;

                if (_hapticInfos.Count == 0 && _timer != null)
                {
                    timerToStop = _timer;
                    _timer = null;
                    PlaybackTime = 0.0f;
                }
            }

            if (timerToStop != null)
            {
                timerToStop.Stop();
                timerToStop.Elapsed -= OnTimerElapsed;
                timerToStop.Dispose();
            }

            OnHapticEnded?.Invoke(hapticInfo);

#if UNITY_ANDROID && !UNITY_EDITOR
    RegenerateAndroidWaveform();
#endif
        }

        // Timer tick: advance playback time and check for finished haptics
        private static void OnTimerElapsed(object sender, ElapsedEventArgs e)
        {
            HapticInfo[] expiredHaptics;

            lock (_hapticsLock)
            {
                if (_hapticInfos.Count == 0)
                    return;

                PlaybackTime += 0.01f; // Timer is 10ms

                _hapticInfoToRemove.Clear();
                foreach (HapticInfo hapticInfo in _hapticInfos)
                {
                    if (PlaybackTime >= hapticInfo.EndTime)
                        _hapticInfoToRemove.Add(hapticInfo);
                }

                if (_hapticInfoToRemove.Count == 0)
                    return;

                expiredHaptics = _hapticInfoToRemove.ToArray();
                _hapticInfoToRemove.Clear();
            }

            // Remove all finished haptics
            foreach (HapticInfo haptic in expiredHaptics)
                RemoveHapticInfo(haptic);
        }

        // Check if Android device supports amplitude control
        public static bool HasAmplitudeControl()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
    return sdkInt >= 26 && vibrator != null && vibrator.Call<bool>("hasAmplitudeControl");
#else
            return false;
#endif
        }


        // ═════════════════════════════════════════════════════════════════ iOS BINDINGS (Native methods)
#if UNITY_IOS && !UNITY_EDITOR
    // Built‑in iOS haptic feedback generators
    [DllImport("__Internal")] private static extern void _IOSNotificationFeedbackError();
    [DllImport("__Internal")] private static extern void _IOSNotificationFeedbackSuccess();
    [DllImport("__Internal")] private static extern void _IOSNotificationFeedbackWarning();
    [DllImport("__Internal")] private static extern void _IOSImpactFeedbackLight();
    [DllImport("__Internal")] private static extern void _IOSImpactFeedbackMedium();
    [DllImport("__Internal")] private static extern void _IOSImpactFeedbackHeavy();
    [DllImport("__Internal")] private static extern void _IOSImpactFeedbackSoft();
    [DllImport("__Internal")] private static extern void _IOSImpactFeedbackRigid();
    [DllImport("__Internal")] private static extern void _IOSSelectionFeedback();

    // Advanced AHAP player and helpers
    [DllImport("__Internal")] private static extern IntPtr PlayAHAPDual_NS(
        IntPtr nsContinuous, IntPtr nsTransient);

    [DllImport("__Internal")] private static extern void StopHaptic_NS(IntPtr nsRef);
    [DllImport("__Internal")] private static extern IntPtr UnityCreateNSString(string str);
    [DllImport("__Internal")] private static extern void CFRelease(IntPtr ptr);
#endif

        // Ensures haptic engine lifecycle watcher is always present on iOS builds
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitHapticEngineWatcher()
        {
#if UNITY_IOS && !UNITY_EDITOR
    GameObject go = new GameObject("HapticEngineWatcher");
    go.hideFlags = HideFlags.HideAndDontSave;
    go.AddComponent<HapticEngineLifecycle>();
    UnityEngine.Object.DontDestroyOnLoad(go);
#endif
        }

        // ═══════════════════════════════════════════════ Android cached fields
#if UNITY_ANDROID && !UNITY_EDITOR
// Get UnityPlayer activity, vibrator instance, and SDK version at class-load time
    private static readonly AndroidJavaObject unityActivity =
        new AndroidJavaClass("com.unity3d.player.UnityPlayer")
        .GetStatic<AndroidJavaObject>("currentActivity");

    private static readonly AndroidJavaObject vibrator =
        unityActivity.Call<AndroidJavaObject>("getSystemService", "vibrator");

    private static readonly int sdkInt =
        new AndroidJavaClass("android.os.Build$VERSION")
        .GetStatic<int>("SDK_INT");


    // Play one of the Android system vibration patterns (API 30+ only)
        private static void PlayAndroidPredefined(int code)
    {
#if UNITY_ANDROID && !UNITY_EDITOR
    if (sdkInt >= 30 && vibrator != null)
    {
        using (var vibrationEffectClass = new AndroidJavaClass("android.os.VibrationEffect"))
        {
            AndroidJavaObject effect = vibrationEffectClass.CallStatic<AndroidJavaObject>(
                "createPredefined", code);
            vibrator.Call("vibrate", effect);
        }
    }
    else
    {
       Debug.Log("VibrationEffect not available on this Android version.");
    }
#endif
    }
#endif

        // ═══════════════════════════════════════════════ Predefined Public wrappers

        // Play a built-in predefined haptic for iOS or Android
        public static void PlayPredefinedHaptic(iOSPredefinedEffect iOSHaptic = iOSPredefinedEffect.NotificationError, AndroidPredefinedEffect androidHaptic = AndroidPredefinedEffect.Click)
        {
#if UNITY_IOS && !UNITY_EDITOR
        // Call appropriate native method for iOS
        switch (iOSHaptic)
        {
            case iOSPredefinedEffect.NotificationError:
                _IOSNotificationFeedbackError();
                break;
            case iOSPredefinedEffect.NotificationSuccess:
                _IOSNotificationFeedbackSuccess();
                break;
            case iOSPredefinedEffect.NotificationWarning:
                _IOSNotificationFeedbackWarning();
                break;
            case iOSPredefinedEffect.ImpactLight:
                _IOSImpactFeedbackLight();
                break;
            case iOSPredefinedEffect.ImpactMedium:
                _IOSImpactFeedbackMedium();
                break;
            case iOSPredefinedEffect.ImpactHeavy:
                _IOSImpactFeedbackHeavy();
                break;
            case iOSPredefinedEffect.ImpactSoft:
                _IOSImpactFeedbackSoft();
                break;
            case iOSPredefinedEffect.ImpactRigid:
                _IOSImpactFeedbackRigid();
                break;
            case iOSPredefinedEffect.SelectionFeedback:
                _IOSSelectionFeedback();
                break;
        }
#elif UNITY_ANDROID && !UNITY_EDITOR
    PlayAndroidPredefined((int)androidHaptic);
#endif
            // Unsupported platforms: no-op
        }

        // ═══════════════════════════════════════════════ Flat Haptic Player

        // Play a flat haptic envelope (same intensity/sharpness throughout)
        public static HapticInfo PlayFlat(float duration, float intensity, float sharpness)
        {
            duration = Mathf.Max(0.01f, duration);
            intensity = Mathf.Clamp01(intensity);
            sharpness = Mathf.Clamp01(sharpness);

            // ───── Build the basic two-point curve ────────────────────────────────
            List<float> t = new() { 0f, duration };
            List<float> intens = new() { intensity, intensity };
            List<float> sharp = new() { sharpness, sharpness };


#if UNITY_ANDROID && !UNITY_EDITOR
// Phones WITHOUT amplitude control still need a polarity flip in the first
// millisecond so that PlayDutyCycleWaveform does not build a zero-length seg.
if (!HasAmplitudeControl())
{
    const float flipTime = 0.001f;      // 1 ms after start
    const float eps      = 0.01f;       // tiny step across threshold

    float flipIntensity = intensity > eps ? 0f : Mathf.Min(1f, intensity + eps);

    // Insert at the beginning                   [0, flipTime, …]
    t.Insert(1, flipTime);
    intens.Insert(1, flipIntensity);
    sharp.Insert(1, sharpness);

    // And once again just before the end        […, duration-flipTime, duration]
    t.Insert(t.Count - 1, duration - flipTime);
    intens.Insert(intens.Count - 1, flipIntensity);
    sharp.Insert(sharp.Count - 1, sharpness);
}
#endif

            HapticInfo info = AddHapticInfo(t, intens, sharp, 1f, true);

#if UNITY_IOS && !UNITY_EDITOR
    string cont = AhapGenerator.BuildContinuousAHAP(t, intens, sharp, new List<int>());
    if (cont.Length > 0)
    {
        var nsC = UnityCreateNSString(cont);
        var nsT = UnityCreateNSString("");                 // no transient
        IntPtr h = PlayAHAPDual_NS(nsC, nsT);
        CFRelease(nsC);  CFRelease(nsT);
        if (h != IntPtr.Zero) info.SetIOSHandle(h);
    }
#elif UNITY_ANDROID && !UNITY_EDITOR
    RegenerateAndroidWaveform();                           // normal path
#endif

            return info;
        }


        // ═══════════════════════════════════════════════ Simple Tap Haptic

        // Plays a short tap with given intensity and sharpness
        public static HapticInfo PlaySimpleTap(float intensity, float sharpness)
        {
            const float duration = 0.05f;                          // ≈ 50 ms
            intensity = Mathf.Clamp01(intensity);
            sharpness = Mathf.Clamp01(sharpness);

            List<float> t = new() { 0f, duration };
            List<float> intens = new() { intensity, intensity };
            List<float> sharp = new() { sharpness, sharpness };

#if UNITY_ANDROID && !UNITY_EDITOR
// Phones WITHOUT amplitude control still need a polarity flip in the first
// millisecond so that PlayDutyCycleWaveform does not build a zero-length seg.
if (!HasAmplitudeControl())
{
    const float flipTime = 0.001f;      // 1 ms after start
    const float eps      = 0.01f;       // tiny step across threshold

    float flipIntensity = intensity > eps ? 0f : Mathf.Min(1f, intensity + eps);

    // Insert at the beginning                   [0, flipTime, …]
    t.Insert(1, flipTime);
    intens.Insert(1, flipIntensity);
    sharp.Insert(1, sharpness);

    // And once again just before the end        […, duration-flipTime, duration]
    t.Insert(t.Count - 1, duration - flipTime);
    intens.Insert(intens.Count - 1, flipIntensity);
    sharp.Insert(sharp.Count - 1, sharpness);
}
#endif

            HapticInfo info = AddHapticInfo(t, intens, sharp, 1f, true);

#if UNITY_IOS && !UNITY_EDITOR
    string cont = AhapGenerator.BuildContinuousAHAP(t, intens, sharp, new List<int>());
    string tran = AhapGenerator.BuildTransientAHAP(t, intens, sharp, new List<int>{0});
    if (cont.Length > 0 || tran.Length > 0)
    {
        var nsC = UnityCreateNSString(cont.Length > 0 ? cont : "");
        var nsT = UnityCreateNSString(tran);
        IntPtr h = PlayAHAPDual_NS(nsC, nsT);
        CFRelease(nsC);  CFRelease(nsT);
        if (h != IntPtr.Zero) info.SetIOSHandle(h);
    }
#elif UNITY_ANDROID && !UNITY_EDITOR
    RegenerateAndroidWaveform();
#endif
            return info;
        }

        // ═══════════════════════════════════════════════ Hapthick Player


        // Plays a custom haptic from a Json String
        public static HapticInfo PlayHapthick(string hapthickJson, IOSTransientFilter iosTransientFilter = null)
        {
            if (string.IsNullOrWhiteSpace(hapthickJson))
                return null;

            Hapthick hapthick;
            try
            {
                hapthick = Hapthick.FromJson(hapthickJson);
            }
            catch (Exception e)
            {
                Debug.LogError($"[PlayHapthick] Failed to parse Hapthick JSON: {e.Message}");
                return null;
            }

            return PlayHapthick(hapthick, iosTransientFilter);
        }


        // Backward-compatible overload: play from a TextAsset dropped in the Inspector.
        public static HapticInfo PlayHapthick(TextAsset hapthickText, IOSTransientFilter iosTransientFilter = null)
        {
            // Just forward to the string overload
            return PlayHapthick(hapthickText != null ? hapthickText.text : null, iosTransientFilter);
        }

        // Internal path once the Hapthick object is parsed.
        private static HapticInfo PlayHapthick(Hapthick hapthick, IOSTransientFilter iosTransientFilter)
        {
            if (hapthick == null || hapthick.data == null || hapthick.data.curve == null || hapthick.data.curve.Count == 0)
                return null;

            List<float> t = new();
            List<float> intens = new();
            List<float> sharp = new();

            bool forceContinuousOnlyIOS = hapthick.data.settings != null && hapthick.data.settings.forceSmoothIOS;
            bool forceConstant = hapthick.data.settings != null && hapthick.data.settings.sharpnessMode == 1;
            float constantValue = forceConstant
                ? Mathf.Clamp01(hapthick.data.settings.constantSharpnessValue)
                : 0.5f;

            foreach (var p in hapthick.data.curve)
            {
                t.Add(p.time);
                intens.Add(Mathf.Clamp01(p.intensity));
                sharp.Add(forceConstant ? constantValue : Mathf.Clamp01(p.sharpness));
            }

            float noAmplitudeControlAndroidThreshold = hapthick.data.settings != null
                ? Mathf.Clamp01(hapthick.data.settings.noAmplitudeControlAndroidThreshold)
                : 0.5f;

            HapticInfo info = AddHapticInfo(t, intens, sharp, noAmplitudeControlAndroidThreshold);

#if UNITY_IOS && !UNITY_EDITOR
            List<int> peaks = forceContinuousOnlyIOS ? new List<int>() : AhapGenerator.ClassifyPeaks(t, intens, sharp, iosTransientFilter);

            string cont = AhapGenerator.BuildContinuousAHAP(t, intens, sharp, peaks);
            string tran = forceContinuousOnlyIOS ? "" : AhapGenerator.BuildTransientAHAP(t, intens, sharp, peaks);

            if (cont.Length > 0 || tran.Length > 0)
            {
                var nsC = UnityCreateNSString(cont);
                var nsT = UnityCreateNSString(tran);
                IntPtr refId = PlayAHAPDual_NS(nsC, nsT);
                CFRelease(nsC);
                CFRelease(nsT);

                if (refId != IntPtr.Zero)
                {
                    info.SetIOSHandle(refId);
                }
            }
#elif UNITY_ANDROID && !UNITY_EDITOR
            RegenerateAndroidWaveform();
#endif
            return info;
        }


        // ═══════════════════════════════════════════════ Android waveform generator

#if UNITY_ANDROID && !UNITY_EDITOR

// Rebuild Android vibration waveform based on all running haptics
private static void RegenerateAndroidWaveform()
{
    if (vibrator == null)
        return;

    HapticInfo[] snapshot;
    float playbackTime;

    lock (_hapticsLock)
    {
        if (_hapticInfos.Count == 0)
        {
            snapshot = Array.Empty<HapticInfo>();
        }
        else
        {
            snapshot = _hapticInfos.ToArray();
        }

        playbackTime = PlaybackTime;
    }

    if (snapshot.Length == 0)
    {
        vibrator.Call("cancel");
        return;
    }

    const int sampleRate = 1000;       // 1 kHz
    const int sampleMs   = 1;

    // Remaining play time starting "now"
    float remaining = 0f;
    foreach (var h in snapshot)
        remaining = Mathf.Max(remaining, h.EndTime - playbackTime);

    int totalSamples = Mathf.CeilToInt(remaining * sampleRate);
    if (totalSamples <= 0) return;

    var envelope = new float[totalSamples];

    bool hasAmp = (sdkInt >= 26) && vibrator.Call<bool>("hasAmplitudeControl");

    // ───── Build per-sample envelope ───────────────────────────────────────
    foreach (var h in snapshot)
    {
        float offset = Mathf.Max(0, playbackTime - h.AddedTime);

        for (int k = 1; k < h.T.Count; k++)
        {
            if (h.T[k] <= offset) continue;                 // segment already over

            float segStart = Mathf.Max(h.T[k - 1], offset) - offset;
            float segEnd   = h.T[k] - offset;
            int   iStart   = Mathf.RoundToInt(segStart * sampleRate);
            int   iEnd     = Mathf.RoundToInt(segEnd   * sampleRate);

                for (int s = iStart; s < iEnd && s < totalSamples; s++)
                {
                    float t     = (s / (float)sampleRate) + offset;
                    float lerp  = Mathf.InverseLerp(h.T[k - 1], h.T[k], t);
                    float srcAmp= Mathf.Lerp     (h.Intens[k - 1], h.Intens[k], lerp);
                    float amp   = srcAmp;

                    if (!hasAmp)                       // binary phone
                    {
                        const float EPS = 1e-4f;
                        bool isOn = h.InvertThreshold
                            ? srcAmp <= h.NoAmplitudeAndroidThreshold + EPS
                            : srcAmp >= h.NoAmplitudeAndroidThreshold - 0.2;

                        amp = isOn ? 1f : 0f;
                    }
                    envelope[s] = Mathf.Max(envelope[s], amp);
                }
        }
    }

    // Stop anything still vibrating
    vibrator.Call("cancel");

    // ───── Output path 1: true amplitude control ───────────────────────────
    if (hasAmp)
    {
        List<long> timings = new() { 0 };
        List<int>  amps    = new() { 0 };

        int lastAmp = -1, segLen = 0;
        for (int s = 0; s < envelope.Length; s++)
        {
            int amp = Mathf.RoundToInt(Mathf.Clamp01(envelope[s]) * 255);

            if (Mathf.Abs(amp - lastAmp) <= 2) segLen++;
            else
            {
                if (segLen > 0) { timings.Add(segLen * sampleMs); amps.Add(lastAmp); }
                lastAmp = amp; segLen = 1;
            }
        }
        if (segLen > 0) { timings.Add(segLen * sampleMs); amps.Add(lastAmp); }

        using var vfx    = new AndroidJavaClass("android.os.VibrationEffect");
        using var effect = vfx.CallStatic<AndroidJavaObject>(
                               "createWaveform", timings.ToArray(), amps.ToArray(), -1);
        vibrator.Call("vibrate", effect);
        return;
    }

    // ───── Output path 2: no amplitude control ─────────────────────────────
    PlayDutyCycleWaveform(envelope, sampleRate);
}

// Play a duty-cycle waveform on devices that lack amplitude control
private static void PlayDutyCycleWaveform(float[] envelope, int sampleRate)
{
    if (envelope.Length == 0) return;

    int  sampleMs = 1000 / sampleRate;
    List<long> pattern = new() { 0 };        // first element = initial delay

    bool motorOn = envelope[0] == 1f;        // current motor state
    long segLen  = 0;

    foreach (float amp in envelope)
    {
        bool onNow = amp == 1f;              // binary envelope already

        if (onNow == motorOn)
        {
            segLen += sampleMs;              // extend current segment
        }
        else
        {
            pattern.Add(segLen);             // close segment
            motorOn = onNow;
            segLen  = sampleMs;              // start new one
        }
    }
    if (segLen > 0) pattern.Add(segLen);     // flush last segment

    /* ───── NEW: make sure the 1st explicit segment is ON ───── */
    if (pattern.Count > 1 && envelope[0] == 0f)   // we began with OFF
    {
        pattern[0] += pattern[1];                 // roll OFF time into delay
        pattern.RemoveAt(1);
    }
    /* ───────────────────────────────────────────────────────── */

    if (pattern.Count == 1) return;          // nothing left to play

    long[] timings = pattern.ToArray();

    if (sdkInt >= 26)
    {
        using var vfx    = new AndroidJavaClass("android.os.VibrationEffect");
        using var effect = vfx.CallStatic<AndroidJavaObject>(
                               "createWaveform", timings, -1 /* no repeat */);
        vibrator.Call("vibrate", effect);
    }
    else
    {
        vibrator.Call("vibrate", timings, -1 /* no repeat */);
    }
}

#endif


        // ═══════════════════════════════════════════════ Stop Haptic

        // Stop a currently playing haptic and clean up resources
        public static void StopHaptic(HapticInfo info)
        {
            if (info == null) return;

            RemoveHapticInfo(info);
        }

    }
}
