// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Hapthicks
{

    // Root container for all Hapthick data (curve and settings)
    [Serializable]
    public class Hapthick
    {
        public HapticData data;

        // Construct with provided data
        public Hapthick(HapticData d) => data = d;

        // Deserialize from JSON string (Unity format)
        public static Hapthick FromJson(string json) => new Hapthick(JsonUtility.FromJson<HapticData>(json));

        // Serialize to JSON string (Unity format)
        public string ToJson() => JsonUtility.ToJson(data);
    }

    // Represents one point/keyframe in the haptic envelope
    [Serializable]
    public class CurvePoint
    {
        public float time;      // Time position (seconds)
        public float intensity; // Intensity value (0-1)
        public float sharpness; // Sharpness value (0-1)
    }

    // Holds settings for haptic editing/generation (not runtime-only)
    [Serializable]
    public class HapticEditorSettings
    {
        public string clipPath;           // Path to audio or waveform file (if any)
        public float waveformDetail;      // Detail/resolution of displayed waveform
        public bool showAudioWaveform;    // Whether to show the audio waveform in editor
        public float minPointCount;       // Editor: Minimum allowed curve points
        public float maxPointCount;       // Editor: Maximum allowed curve points
        public float curveResolution;     // Interpolation/curve resolution for preview
        public float intensityMax;        // Editor: Cap for intensity values
        public float noAmplitudeControlAndroidThreshold; // Threshold for no amplitude control on Android
        public bool forceSmoothIOS;
        public float sharpnessBaseline;   // Editor: Baseline for sharpness adjustments
        public float sharpnessMax;        // Editor: Cap for sharpness values
        public int sharpnessMode;         // 0=variable, 1=constant for all
        public float constantSharpnessValue; // If sharpnessMode==1, use this value
    }

    // Complete haptic data (curve points + settings)
    // Used for serialization and playback
    [Serializable]
    public class HapticData
    {
        public List<CurvePoint> curve = new List<CurvePoint>();          // Envelope points
        public HapticEditorSettings settings = new HapticEditorSettings(); // Editing & playback config
    }

}