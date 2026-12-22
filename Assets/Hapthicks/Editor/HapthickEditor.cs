// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using UnityEngine;
using UnityEditor;
using UnityEngine.UIElements;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System;
using System.Reflection;
using System.Globalization;
using UnityEngine.Networking;

/// <summary>
/// Hapthick Editor – Unity EditorWindow for creating and editing Hapthick haptic assets.
/// </summary>

namespace Hapthicks.Editor
{

    public class HapthickEditor : EditorWindow
    {
        // ------------------ Core fields for asset state ------------------
        private string currentFilePath = null;             // Currently open file
        private bool unsavedChanges = false;               // Tracks if there are unsaved modifications
        private AnimationCurve intensityCurve = AnimationCurve.Linear(0, 1, 1, 1); // Main intensity curve
        private AnimationCurve sharpnessCurve = new AnimationCurve(); // Main sharpness curve
        private float editableDuration = 1f;               // Duration of current haptic

        // ------------------ Audio fields and waveform preview ------------------
        private AudioClip selectedClip = null;             // Audio source for waveform generation
        private float waveformDetailSlider = 0.5f;         // Controls waveform sampling density
        private float minPointCount = 300f;                // Min points for waveform sampling
        private float maxPointCount = 3000f;               // Max points for waveform sampling
        private Texture2D waveformTexture = null;          // Cached preview image of waveform
        private List<Vector2> waveformEnvelope = new List<Vector2>(); // Waveform amplitude envelope

        // ------------------ Curve generation controls ------------------
        private float curveGenerationResolution = 5f;      // 1–10, affects intensity simplification
        private float intensityMax = 1f;                   // Max scaling for intensity
        private bool forceSmoothIOS = false;               // Force smooth playback on iOS devices
        private float noAmplitudeControlAndroidThreshold = 0.5f; // Threshold for no amplitude control on Android

        // ------------------ Sharpness (iOS) ------------------
        private float sharpnessBaseline = 0.0f;            // Minimum sharpness
        private float sharpnessMax = 1.0f;                 // Maximum sharpness
        private enum SharpnessMode { Curve, Constant }
        private SharpnessMode sharpnessMode = SharpnessMode.Curve;
        private float constantSharpnessValue = 0.5f;       // Used if sharpness is constant

        // ------------------ UI toggles & icons ------------------
        private bool showWaveformBg = true;                // Toggle waveform overlay
        private bool showAdvancedSettings = false;          // Foldout for advanced audio settings
        private bool showExport = false;                   // Foldout for AHAP export
        private bool showImport = false;                   // Foldout for AHAP import
        private Texture2D iosStoreIcon;                    // iOS app badge icon
        private Texture2D androidStoreIcon;                // Android app badge icon

        // ------------------ AHAP Export controls ------------------
        private enum AhapExportMode { ContinuousOnly, WithTransients }
        private float ahapPeakI = 0.35f;
        private float ahapValleyI = 0.25f;
        private float ahapSharpHi = 0.8f;
        private AhapExportMode ahapExportMode = AhapExportMode.ContinuousOnly;

        // ------------------ AHAP Import controls ------------------
        private string continuousAhapImportPath = "";
        private string transientAhapImportPath = "";

        // ------------------ QR Code state ------------------
        private Texture2D qrTexture = null;
        private string qrError = null;
        private bool isGeneratingQR = false;
        private const string uploadcarePublicKey = "918fcdda3d220091dc09";

        // ------------------ Editor state & scroll ------------------
        private enum EditorState { Welcome, Editing }
        private EditorState state = EditorState.Welcome;
        private Vector2 scrollPos;

        // ------------------ EditorWindow menu entry ------------------
        [MenuItem("Tools/Hapthick Editor")]
        public static void ShowWindow() => GetWindow<HapthickEditor>("Hapthick Editor");

        // ------------------ Main Editor GUI dispatcher ------------------
        private void OnGUI()
        {
            GUILayout.Space(10);
            if (state == EditorState.Welcome) DrawWelcomeGUI();
            else DrawEditingGUI();
        }

        // ------------------ Welcome Screen GUI ------------------
        private void DrawWelcomeGUI()
        {
            GUILayout.Label("Hapthick Editor", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // Open existing .hapthick file
            if (GUILayout.Button("📂 Open Existing Hapthick", GUILayout.Height(40)))
            {
                string path = EditorUtility.OpenFilePanel("Open Hapthick", Application.dataPath, "hapthick");
                if (!string.IsNullOrEmpty(path)) { LoadJson(path); state = EditorState.Editing; }
            }

            GUILayout.Space(10);

            // Create new .hapthick file
            if (GUILayout.Button("🆕 Create New Hapthick", GUILayout.Height(40)))
            {
                string path = EditorUtility.SaveFilePanel("Create New Hapthick", Application.dataPath, "NewHapthick", "hapthick");
                if (!string.IsNullOrEmpty(path))
                {
                    intensityCurve = AnimationCurve.Linear(0, 1, 1, 1);
                    sharpnessCurve = new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, .5f));
                    editableDuration = 1f;
                    selectedClip = null;
                    ClearWaveform();

                    currentFilePath = path;
                    SaveJson(path);
                    unsavedChanges = false;
                    state = EditorState.Editing;
                    qrTexture = null;
                    qrError = null;
                    isGeneratingQR = false;
                }
            }

            GUILayout.Space(10);

            // Import from AHAP files (foldout section)
            showImport = EditorGUILayout.Foldout(showImport, "Create from AHAP files", true);
            if (showImport)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PrefixLabel("Continuous .ahap");
                if (GUILayout.Button(string.IsNullOrEmpty(continuousAhapImportPath) ? "Choose File..." : Path.GetFileName(continuousAhapImportPath)))
                {
                    string path = EditorUtility.OpenFilePanel("Select Continuous AHAP", Application.dataPath, "ahap");
                    if (!string.IsNullOrEmpty(path)) continuousAhapImportPath = path;
                }
                EditorGUILayout.EndHorizontal();

                EditorGUILayout.BeginHorizontal();
                EditorGUILayout.PrefixLabel("Transient .ahap");
                if (GUILayout.Button(string.IsNullOrEmpty(transientAhapImportPath) ? "Choose File..." : Path.GetFileName(transientAhapImportPath)))
                {
                    string path = EditorUtility.OpenFilePanel("Select Transient AHAP", Application.dataPath, "ahap");
                    if (!string.IsNullOrEmpty(path)) transientAhapImportPath = path;
                }
                EditorGUILayout.EndHorizontal();

                GUILayout.Space(5);

                // Import button for selected AHAP files
                if (GUILayout.Button("Import AHAP", GUILayout.Height(25)))
                {
                    bool hasContinuous = !string.IsNullOrEmpty(continuousAhapImportPath);
                    bool hasTransient = !string.IsNullOrEmpty(transientAhapImportPath);

                    if (!hasContinuous && !hasTransient)
                    {
                        EditorUtility.DisplayDialog("Missing Files", "Please select at least one AHAP file (continuous or transient).", "OK");
                    }
                    else if ((hasContinuous && !File.Exists(continuousAhapImportPath)) || (hasTransient && !File.Exists(transientAhapImportPath)))
                    {
                        EditorUtility.DisplayDialog("File Error", "One or more AHAP files could not be found.", "OK");
                    }
                    else
                    {
                        ImportAhapAndCreateHapthick(continuousAhapImportPath, transientAhapImportPath);
                    }
                }

                EditorGUI.indentLevel--;
            }

            // Documentation button
            GUILayout.FlexibleSpace(); // Push download section to bottom

            if (GUILayout.Button("Documentation", GUILayout.Height(25)))
            {
                Application.OpenURL("https://moeinzavar.me/hapthicks");
            }

            if (GUILayout.Button("Tutorial Videos", GUILayout.Height(25)))
            {
                Application.OpenURL("https://youtube.com/playlist?list=PLnW7VKSXS9tg765_2NIuGzpftXiDZD3pg&si=5P2Vbg6e13jqxehV");
            }

            GUILayout.Space(20);

            EditorGUILayout.LabelField(
                "Download Hapthicks Companion App to Quick Test your Hapthicks",
                new GUIStyle(EditorStyles.wordWrappedLabel)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 13,
                },
                GUILayout.ExpandWidth(true)
            );

            EditorGUILayout.LabelField(
                "Available on the App Store and Google Play",
                new GUIStyle(EditorStyles.label)
                {
                    alignment = TextAnchor.MiddleCenter,
                    fontSize = 11,
                    fontStyle = FontStyle.Italic,
                    normal = { textColor = new Color(0.6f, 0.6f, 0.6f) }
                },
                GUILayout.ExpandWidth(true)
            );

            GUILayout.Space(10);

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();

            if (GUILayout.Button("📱 Get the Companion App", GUILayout.Width(250), GUILayout.Height(40)))
            {
                Application.OpenURL("https://moeinzavar.me/hapthicks/#installingapp");
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndHorizontal();

            GUILayout.Space(20);
        }

        // ------------------ Editing Screen GUI ------------------
        private void DrawEditingGUI()
        {
            scrollPos = EditorGUILayout.BeginScrollView(scrollPos);

            GUILayout.Label($"Editing: {Path.GetFileName(currentFilePath)}", EditorStyles.boldLabel);
            GUILayout.Space(10);

            // Audio Section
            GUILayout.Label("Audio", EditorStyles.boldLabel);

            AudioClip newClip = (AudioClip)EditorGUILayout.ObjectField("Clip", selectedClip, typeof(AudioClip), false);
            if (newClip != selectedClip)
            {
                selectedClip = newClip;
                ClearWaveform(); // Reset waveform when new clip assigned
                WaveformOverlayManager.Disable();
                waveformTexture = null;
            }

            waveformDetailSlider = EditorGUILayout.Slider("Waveform Detail", waveformDetailSlider, 0f, 1f);

            bool newShow = EditorGUILayout.Toggle("Show Audio Waveform", showWaveformBg);
            if (newShow != showWaveformBg)
            {
                showWaveformBg = newShow;
                if (showWaveformBg) WaveformOverlayManager.Enable(waveformTexture, editableDuration);
                else WaveformOverlayManager.Disable();
                Repaint();
            }

            // Advanced Audio Settings (foldout)
            showAdvancedSettings = EditorGUILayout.Foldout(showAdvancedSettings, "Advanced Settings", true);
            if (showAdvancedSettings)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.BeginHorizontal();
                minPointCount = EditorGUILayout.FloatField("Min Point Count", minPointCount);
                if (GUILayout.Button("Reset Value", GUILayout.Width(100)))
                {
                    minPointCount = 300f;
                }
                EditorGUILayout.EndHorizontal();
                EditorGUILayout.BeginHorizontal();
                maxPointCount = EditorGUILayout.FloatField("Max Point Count", maxPointCount);
                if (GUILayout.Button("Reset Value", GUILayout.Width(100)))
                {
                    maxPointCount = 3000f;
                }
                EditorGUILayout.EndHorizontal();
                EditorGUI.indentLevel--;
            }

            // Waveform generation button
            if (GUILayout.Button("Generate Audio Waveform", GUILayout.Height(25)))
            {
                if (selectedClip == null)
                {
                    EditorUtility.DisplayDialog("No AudioClip", "Please assign an AudioClip first.", "OK");
                }
                else
                {
                    showWaveformBg = true;
                    GenerateWaveformEnvelope(selectedClip);
                    RebuildWaveformTexture(selectedClip);
                    if (showWaveformBg)
                        WaveformOverlayManager.Enable(waveformTexture, editableDuration);
                }
                Repaint();
            }

            GUILayout.Space(15);

            // Curve Generation Section
            GUILayout.Label("Curve Generation", EditorStyles.boldLabel);

            curveGenerationResolution = EditorGUILayout.Slider("Curve Resolution", curveGenerationResolution, 1f, 10f);
            intensityMax = EditorGUILayout.Slider("Intensity Max", intensityMax, 0f, 1f);

            if (GUILayout.Button("Generate Intensity Curve (From AudioClip)", GUILayout.Height(25)))
                GenerateIntensityCurve();

            sharpnessBaseline = EditorGUILayout.Slider("Sharpness Baseline", sharpnessBaseline, 0f, 1f);
            sharpnessMax = EditorGUILayout.Slider("Sharpness Max", sharpnessMax, 0f, 1f);

            if (GUILayout.Button("Generate Sharpness Curve (From Intensity)", GUILayout.Height(25)))
                GenerateSharpnessCurve();

            GUILayout.Space(15);

            // Duration field
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.BeginHorizontal();
            GUILayout.Label("Haptic Duration", EditorStyles.boldLabel, GUILayout.Width(150));
            float inputDur = EditorGUILayout.FloatField(editableDuration);
            EditorGUILayout.EndHorizontal();
            if (EditorGUI.EndChangeCheck())
            {
                float newDur = Mathf.Max(0.01f, inputDur);
                AdjustCurveDuration(newDur);
                editableDuration = newDur;
                unsavedChanges = true;
            }

            GUILayout.Space(15);

            // Intensity and Sharpness Curve Editors
            GUILayout.Label("Intensity", EditorStyles.boldLabel);
            intensityCurve = DrawCurveWithWaveform(intensityCurve, Color.green);
            MatchSharpnessTimesToIntensity();

            GUILayout.Space(8);
            EditorGUI.BeginChangeCheck();
            bool newForceSmoothIOS = EditorGUILayout.ToggleLeft("Force Smooth on iOS (Use Continuous Only)", forceSmoothIOS);
            if (EditorGUI.EndChangeCheck())
            {
                forceSmoothIOS = newForceSmoothIOS;
                unsavedChanges = true;
            }

            EditorGUILayout.HelpBox("On Android, smooth waveform playback is always used. Enable this to match iOS version to Android version by disabling tap-like spikes.", MessageType.Info);

            GUILayout.Space(8);
            EditorGUI.BeginChangeCheck();
            float newThreshold = EditorGUILayout.Slider("No Amplitude Control Threshold (Android)", noAmplitudeControlAndroidThreshold, 0f, 1f);
            if (EditorGUI.EndChangeCheck())
            {
                noAmplitudeControlAndroidThreshold = newThreshold;
                unsavedChanges = true;
            }

            EditorGUILayout.HelpBox("On Android Devices with No Amplitude Control (Usually Old or Economy Devices) only if your curve goes above this threshold, it plays the vibration otherwise it will be ignored.", MessageType.Info);

            GUILayout.Space(15);

            GUILayout.Label("Sharpness (iOS devices only)", EditorStyles.boldLabel);
            GUILayout.Label("Mode");

            EditorGUILayout.BeginHorizontal();
            bool isCurve = GUILayout.Toggle(sharpnessMode == SharpnessMode.Curve, "Curve", EditorStyles.radioButton);
            bool isConstant = GUILayout.Toggle(sharpnessMode == SharpnessMode.Constant, "Constant", EditorStyles.radioButton);
            EditorGUILayout.EndHorizontal();

            if (isCurve && sharpnessMode != SharpnessMode.Curve)
            {
                sharpnessMode = SharpnessMode.Curve;
                unsavedChanges = true;
            }
            else if (isConstant && sharpnessMode != SharpnessMode.Constant)
            {
                sharpnessMode = SharpnessMode.Constant;
                unsavedChanges = true;
            }

            if (sharpnessMode == SharpnessMode.Curve)
            {
                GUILayout.Label("Sharpness Curve");
                sharpnessCurve = DrawCurveWithWaveform(sharpnessCurve, Color.cyan);
            }
            else
            {
                GUILayout.Label("Sharpness Value");
                EditorGUI.BeginChangeCheck();
                float newValue = EditorGUILayout.Slider(constantSharpnessValue, 0f, 1f);
                if (EditorGUI.EndChangeCheck())
                {
                    constantSharpnessValue = newValue;
                    unsavedChanges = true;
                }
            }

            GUILayout.Space(20);

            // Reset/Save Controls
            if (GUILayout.Button("🧹 Reset", GUILayout.Height(25)))
            {
                if (EditorUtility.DisplayDialog("Reset Haptic?", "Are you sure you want to reset the haptic data?", "Yes", "Cancel"))
                {
                    intensityCurve = AnimationCurve.Linear(0, 1, 1, 1);
                    sharpnessCurve = new AnimationCurve(new Keyframe(0, .5f), new Keyframe(1, .5f));
                    constantSharpnessValue = 0.5f;
                    forceSmoothIOS = false;
                    noAmplitudeControlAndroidThreshold = 0.5f;
                    sharpnessMode = SharpnessMode.Curve;
                    editableDuration = 1f;
                    unsavedChanges = true;
                    Repaint();
                }
            }

            if (GUILayout.Button("💾 Save As...", GUILayout.Height(25)))
            {
                string path = EditorUtility.SaveFilePanel("Save Haptic As", Application.dataPath, "HapticCopy", "hapthick");
                if (!string.IsNullOrEmpty(path))
                {
                    currentFilePath = path;
                    SaveJson(currentFilePath);
                    unsavedChanges = false;
                    EditorUtility.DisplayDialog("Saved As", $"Now editing a new copy:\n{currentFilePath}", "OK");
                }
            }

            if (GUILayout.Button("💾 Save", GUILayout.Height(30)))
            {
                SaveJson(currentFilePath);
                unsavedChanges = false;
                EditorUtility.DisplayDialog("Saved", $"Haptic data saved to:\n{currentFilePath}", "OK");
            }

            // QR code export for mobile testing
            if (GUILayout.Button("📦 QR Code (For Hapthick Mobile App)", GUILayout.Height(30)))
            {
                SaveJson(currentFilePath);
                qrTexture = null;
                qrError = null;
                isGeneratingQR = true;
                UploadHapthickAndGenerateQR(currentFilePath);
            }

            if (isGeneratingQR)
            {
                GUILayout.Label("Generating QR code...", EditorStyles.helpBox);
            }
            else if (qrTexture != null)
            {
                GUILayout.Label("Scan to download:");
                GUILayout.Label(qrTexture, GUILayout.Width(200), GUILayout.Height(200));
            }
            else if (!string.IsNullOrEmpty(qrError))
            {
                EditorGUILayout.HelpBox("Error: " + qrError, MessageType.Error);
            }

            GUILayout.Space(10);

            // AHAP Export foldout and controls
            showExport = EditorGUILayout.Foldout(showExport, "AHAP Export", true);
            if (showExport)
            {
                EditorGUI.indentLevel++;

                GUILayout.Label("Mode");
                EditorGUILayout.BeginHorizontal();
                bool continuousOnly = GUILayout.Toggle(ahapExportMode == AhapExportMode.ContinuousOnly, "Continuous Only", EditorStyles.radioButton);
                bool withTransients = GUILayout.Toggle(ahapExportMode == AhapExportMode.WithTransients, "With Transients", EditorStyles.radioButton);
                EditorGUILayout.EndHorizontal();

                if (continuousOnly && ahapExportMode != AhapExportMode.ContinuousOnly)
                    ahapExportMode = AhapExportMode.ContinuousOnly;
                else if (withTransients && ahapExportMode != AhapExportMode.WithTransients)
                    ahapExportMode = AhapExportMode.WithTransients;

                // Transient peak/valley/sharpness values
                if (ahapExportMode == AhapExportMode.WithTransients)
                {
                    EditorGUILayout.BeginHorizontal();
                    ahapPeakI = EditorGUILayout.FloatField("PEAK_I", ahapPeakI);
                    if (GUILayout.Button("Reset Value", GUILayout.Width(100))) ahapPeakI = 0.35f;
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.BeginHorizontal();
                    ahapValleyI = EditorGUILayout.FloatField("VALLEY_I", ahapValleyI);
                    if (GUILayout.Button("Reset Value", GUILayout.Width(100))) ahapValleyI = 0.25f;
                    EditorGUILayout.EndHorizontal();

                    EditorGUILayout.BeginHorizontal();
                    ahapSharpHi = EditorGUILayout.FloatField("SHARP_HI", ahapSharpHi);
                    if (GUILayout.Button("Reset Value", GUILayout.Width(100))) ahapSharpHi = 0.8f;
                    EditorGUILayout.EndHorizontal();
                }

                // Export button
                if (GUILayout.Button("Export as .AHAP", GUILayout.Height(25)))
                {
                    string json = ""; // Holds serialized hapthick data

                    if (unsavedChanges)
                    {
                        // Save temporary JSON if there are unsaved changes before exporting
                        string tempPath = Path.Combine(Path.GetTempPath(), "temp_haptic.hapthick");
                        SaveJson(tempPath);

                        // Read json from temporary file
                        json = File.ReadAllText(tempPath);

                        // Delete temporary file after use
                        File.Delete(tempPath);
                    }
                    else
                    {
                        // Read json directly from current file path if no unsaved changes
                        json = File.ReadAllText(currentFilePath);
                    }

                    List<float> t = new(); // Time values
                    List<float> i = new(); // Intensity values
                    List<float> sh = new(); // Sharpness values
                    var data = JsonUtility.FromJson<HapticData>(json);

                    // Determine if sharpness should be forced constant
                    bool forceConstant = data.settings != null && data.settings.sharpnessMode == 1;
                    float constantValue = forceConstant ? Mathf.Clamp01(data.settings.constantSharpnessValue) : 0.5f;

                    // Collect all key points from the curve
                    foreach (var p in data.curve)
                    {
                        t.Add(p.time);
                        i.Add(Mathf.Clamp01(p.intensity));
                        sh.Add(forceConstant ? constantValue : Mathf.Clamp01(p.sharpness));
                    }

                    List<int> peaks = new List<int>(); // Used for transients

                    // File path to save the exported AHAP file(s)
                    string ahapExportPath = EditorUtility.SaveFilePanel("Export AHAP", Application.dataPath, "HapticExport", "ahap");
                    if (!string.IsNullOrEmpty(ahapExportPath))
                    {
                        // If transients are requested, classify peaks
                        if (withTransients)
                            peaks = AhapGenerator.ClassifyPeaks(t, i, sh, new IOSTransientFilter(ahapPeakI, ahapValleyI, ahapSharpHi));

                        // Generate AHAP JSON
                        string continuousAhap = AhapGenerator.BuildContinuousAHAP(t, i, sh, peaks);
                        string transientAhap = AhapGenerator.BuildTransientAHAP(t, i, sh, peaks);

                        // Save continuous part
                        if (!string.IsNullOrEmpty(continuousAhap))
                        {
                            // Save as *_continuous.ahap
                            string continuousPath = Path.Combine(Path.GetDirectoryName(ahapExportPath), Path.GetFileNameWithoutExtension(ahapExportPath) + "_continuous.ahap");
                            File.WriteAllText(continuousPath, continuousAhap);
                            AssetDatabase.Refresh();
                        }

                        // Save transient part if generated
                        if (!string.IsNullOrEmpty(transientAhap))
                        {
                            // Save as *_transient.ahap
                            string transientPath = Path.Combine(Path.GetDirectoryName(ahapExportPath), Path.GetFileNameWithoutExtension(ahapExportPath) + "_transient.ahap");
                            File.WriteAllText(transientPath, transientAhap);
                            AssetDatabase.Refresh();
                        }
                    }
                }

                EditorGUI.indentLevel--;
            }

            GUILayout.Space(10);

            // ----- Back to Menu Button -----
            if (GUILayout.Button("↩ Back to Menu", GUILayout.Height(25)))
            {
                if (unsavedChanges)
                {
                    // Prompt user to save changes before leaving
                    bool save = EditorUtility.DisplayDialog(
                        "Unsaved Changes",
                        "You have unsaved changes. Do you want to save before exiting?",
                        "Save", "Don't Save");

                    if (save)
                    {
                        SaveJson(currentFilePath);
                        unsavedChanges = false;
                    }

                    // If user chooses "Don't Save", continue without saving
                }

                // Reset state and fields for returning to welcome
                state = EditorState.Welcome;
                currentFilePath = null;
                qrTexture = null;
                qrError = null;
                isGeneratingQR = false;
                intensityCurve = null;
                sharpnessCurve = null;
                selectedClip = null;
                continuousAhapImportPath = null;
                transientAhapImportPath = null;
                ClearWaveform();
                WaveformOverlayManager.Disable();
            }

            EditorGUILayout.EndScrollView();
        }

        // ------------------ Load store icons on enable ------------------
        private void OnEnable()
        {
            iosStoreIcon = Resources.Load<Texture2D>("ios_store_icon");
            androidStoreIcon = Resources.Load<Texture2D>("android_store_icon");
        }

        // ------------------ Static method to open and load a Hapthick file ------------------
        public static void OpenAsset(string path)
        {
            var window = GetWindow<HapthickEditor>("Hapthick Editor");

            // If already editing this file, do nothing
            if (window.state == EditorState.Editing && window.currentFilePath == path)
            {
                return;
            }

            // Prompt to save changes if editing another file
            if (window.state == EditorState.Editing && window.unsavedChanges)
            {
                bool save = EditorUtility.DisplayDialog("Unsaved Changes",
                    "You have unsaved changes. Save before switching files?",
                    "Save", "Don't Save");

                if (save)
                {
                    window.SaveJson(window.currentFilePath);
                    window.unsavedChanges = false;
                }
            }

            // Actually load the file
            window.LoadJson(path);
            window.qrTexture = null;
            window.qrError = null;
            window.isGeneratingQR = false;
            window.state = EditorState.Editing;
            window.currentFilePath = path;
            window.Repaint();
        }

        /* ───────────────  Import AHAP  ─────────────── */
        private static void ImportAhapAndCreateHapthick(string continuousPath, string transientPath)
        {
            List<CurvePoint> finalPoints = new();
            bool hasSharpness = false;

            // Load CONTINUOUS .ahap
            if (!string.IsNullOrEmpty(continuousPath) && File.Exists(continuousPath))
            {
                try
                {
                    var json = File.ReadAllText(continuousPath);
                    var root = JsonUtility.FromJson<AHAPRoot>(json);

                    List<Vector2> intensityPoints = new();
                    List<Vector2> sharpnessPoints = new();

                    foreach (var item in root.Pattern)
                    {
                        if (item.ParameterCurve != null)
                        {
                            string id = item.ParameterCurve.ParameterID;
                            if (item.ParameterCurve.ParameterCurveControlPoints != null)
                            {
                                foreach (var pt in item.ParameterCurve.ParameterCurveControlPoints)
                                {
                                    if (id == "HapticIntensityControl")
                                        intensityPoints.Add(new Vector2(pt.Time, pt.ParameterValue));
                                    else if (id == "HapticSharpnessControl")
                                    {
                                        sharpnessPoints.Add(new Vector2(pt.Time, pt.ParameterValue));
                                        hasSharpness = true;
                                    }
                                }
                            }
                        }
                    }

                    foreach (var pt in intensityPoints)
                    {
                        float sharp = sharpnessPoints.FirstOrDefault(s => Mathf.Approximately(s.x, pt.x)).y;
                        finalPoints.Add(new CurvePoint
                        {
                            time = pt.x,
                            intensity = pt.y,
                            sharpness = hasSharpness ? sharp : 0.5f
                        });
                    }
                }
                catch (Exception e)
                {
                    EditorUtility.DisplayDialog("Import Error", $"Failed to read continuous AHAP:\n{e.Message}", "OK");
                    return;
                }
            }

            // Load TRANSIENT .ahap
            if (!string.IsNullOrEmpty(transientPath) && File.Exists(transientPath))
            {
                try
                {
                    var json = File.ReadAllText(transientPath);
                    var root = JsonUtility.FromJson<AHAPRoot>(json);

                    foreach (var item in root.Pattern)
                    {
                        if (item.Event != null && item.Event.EventType == "HapticTransient")
                        {
                            float time = float.Parse(item.Event.Time, CultureInfo.InvariantCulture);
                            float intensity = 1f, sharpness = 0.5f;

                            foreach (var param in item.Event.EventParameters)
                            {
                                if (param.ParameterID == "HapticIntensity") intensity = param.ParameterValue;
                                if (param.ParameterID == "HapticSharpness") { sharpness = param.ParameterValue; hasSharpness = true; }
                            }

                            finalPoints.Add(new CurvePoint { time = time, intensity = intensity, sharpness = sharpness });
                        }
                    }
                }
                catch (Exception e)
                {
                    EditorUtility.DisplayDialog("Import Error", $"Failed to read transient AHAP:\n{e.Message}", "OK");
                    return;
                }
            }

            if (finalPoints.Count == 0)
            {
                EditorUtility.DisplayDialog("Import Error", "No valid haptic data found in provided AHAP files.", "OK");
                return;
            }

            finalPoints.Sort((a, b) => a.time.CompareTo(b.time));

            string savePath = EditorUtility.SaveFilePanel("Save Imported Haptic", Application.dataPath, "ImportedHaptic", "hapthick");
            if (!string.IsNullOrEmpty(savePath))
            {
                var data = new HapticData
                {
                    curve = finalPoints,
                    settings = new HapticEditorSettings
                    {
                        forceSmoothIOS = false,
                        noAmplitudeControlAndroidThreshold = 0.5f,
                        sharpnessMode = hasSharpness ? 0 : 1,
                        constantSharpnessValue = 0.5f,
                        curveResolution = 5f,
                        intensityMax = 1f,
                        waveformDetail = 0.5f,
                        minPointCount = 300,
                        maxPointCount = 3000,
                        showAudioWaveform = false,
                        clipPath = ""
                    }
                };

                File.WriteAllText(savePath, JsonUtility.ToJson(data, true));
                AssetDatabase.Refresh();
                OpenAsset(savePath);
            }
        }

        /* ───────────────  Import AHAP Helper Classes  ─────────────── */
        [Serializable]
        public class AHAPRoot
        {
            public AHAPPatternItem[] Pattern;
        }

        [Serializable]
        public class AHAPPatternItem
        {
            public AHAPEvent Event;
            public AHAPParamCurve ParameterCurve;
        }

        [Serializable]
        public class AHAPEvent
        {
            public string EventType;
            public string Time;
            public List<AHAPParam> EventParameters;
        }

        [Serializable]
        public class AHAPParam
        {
            public string ParameterID;
            public float ParameterValue;
        }

        [Serializable]
        public class AHAPParamCurve
        {
            public string ParameterID;
            public float Time;
            public List<AHAPControlPoint> ParameterCurveControlPoints;
        }

        [Serializable]
        public class AHAPControlPoint
        {
            public float Time;
            public float ParameterValue;
        }

        /* ───────────  Generate Curves  ─────────── */
        private void GenerateIntensityCurve()
        {
            if (selectedClip == null)
            {
                EditorUtility.DisplayDialog("No AudioClip", "Please assign an AudioClip first.", "OK");
                return;
            }

            GenerateWaveformEnvelope(selectedClip);
            RebuildWaveformTexture(selectedClip);
            if (showWaveformBg)
                WaveformOverlayManager.Enable(waveformTexture, editableDuration);


            float lengthSec = selectedClip.length;
            float eps = Mathf.Lerp(0.08f, 0.005f, (curveGenerationResolution - 1f) / 9f);
            List<int> keep = RDP(waveformEnvelope, eps); keep.Sort();

            intensityCurve = new AnimationCurve();

            // Step 1: find global max amplitude in envelope
            float maxAmp = waveformEnvelope.Max(p => p.y);
            float normalizationFactor = (maxAmp > 0f) ? (intensityMax / maxAmp) : 0f;

            // Step 2: apply it
            foreach (int i in keep)
            {
                Vector2 p = waveformEnvelope[i];
                float scaled = Mathf.Clamp01(p.y * normalizationFactor);
                intensityCurve.AddKey(new Keyframe(p.x, scaled));
            }

            if (!Mathf.Approximately(intensityCurve.keys.Last().time, lengthSec))
                intensityCurve.AddKey(new Keyframe(lengthSec, intensityCurve.keys.Last().value));

            // Normalize sharpness curve to sharpnessMax
            float currentMax = sharpnessCurve.keys.Max(k => k.value);

            if (currentMax > 0f && !Mathf.Approximately(currentMax, sharpnessMax))
            {
                float scale = sharpnessMax / currentMax;
                for (int i = 0; i < sharpnessCurve.length; i++)
                {
                    var k = sharpnessCurve.keys[i];
                    k.value = Mathf.Clamp01(k.value * scale);
                    sharpnessCurve.MoveKey(i, k);
                }
            }

            editableDuration = lengthSec;
            unsavedChanges = true;

            WaveformOverlayManager.Disable();
            WaveformOverlayManager.Enable(waveformTexture, editableDuration);

            Repaint();
        }


        private void GenerateSharpnessCurve()
        {
            if (intensityCurve == null || intensityCurve.length < 3)
            {
                EditorUtility.DisplayDialog("No Intensity Curve", "Please generate the Intensity Curve first.", "OK");
                return;
            }

            if (sharpnessMax <= sharpnessBaseline)
            {
                EditorUtility.DisplayDialog("Invalid Sharpness Max", "Sharpness Max must be greater than Baseline.", "OK");
                return;
            }

            float lengthSec = editableDuration;

            sharpnessCurve = new AnimationCurve();

            float scale = sharpnessMax - sharpnessBaseline;

            foreach (var originalKey in intensityCurve.keys)
            {
                if (originalKey.time < 0f || originalKey.time > lengthSec) continue;

                var key = originalKey;
                key.value = Mathf.Clamp((key.value * scale) + sharpnessBaseline, sharpnessBaseline, sharpnessMax);
                sharpnessCurve.AddKey(key);
            }


            if (!Mathf.Approximately(sharpnessCurve.keys.LastOrDefault().time, lengthSec))
                sharpnessCurve.AddKey(new Keyframe(lengthSec, sharpnessBaseline));

            editableDuration = lengthSec;
            unsavedChanges = true;
        }

        /* ────────  CURVE WITH WAVEFORM  ──────── */
        private AnimationCurve DrawCurveWithWaveform(AnimationCurve curve, Color curveColor)
        {
            Rect rect = GUILayoutUtility.GetRect(10, 150, GUILayout.ExpandWidth(true));

            EditorGUI.BeginChangeCheck();
            var newCurve = EditorGUI.CurveField(rect, GUIContent.none, curve, curveColor, new Rect(0, 0, editableDuration, 1));
            bool curveChanged = EditorGUI.EndChangeCheck();

            if (showWaveformBg && waveformTexture != null && selectedClip != null)
            {
                int oldDepth = GUI.depth;
                GUI.depth = -1000;
                GUI.color = new Color(0, .7f, 1f, .3f);

                float audioLength = selectedClip.length;
                float scale = audioLength > 0f ? 1f / audioLength : 1f;

                float uWidth = scale * editableDuration;
                Rect uv = new Rect(0f, 0f, uWidth, 1f);

                GUI.DrawTextureWithTexCoords(rect, waveformTexture, uv, true);

                GUI.color = Color.white;
                GUI.depth = oldDepth;
            }

            if (curveChanged)
                unsavedChanges = true;

            return newCurve;
        }


        /* ────────  WAVEFORM TEXTURE BUILD  ──────── */
        private void RebuildWaveformTexture(AudioClip clip)
        {
            ClearWaveform();

            int width = Mathf.Max((int)position.width - 40, 1024);
            int height = 256;

            waveformTexture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            Color clear = new Color(0, 0, 0, 0);
            Color[] pixels = Enumerable.Repeat(clear, width * height).ToArray();

            int channels = clip.channels;
            int totalFrames = clip.samples;
            int framesPerColumn = Mathf.Max(1, totalFrames / width);

            float[] samples = new float[totalFrames * channels];
            clip.GetData(samples, 0);

            /*  Draw only the upper half from the baseline (y = 0) upward. */
            for (int i = 1; i < waveformEnvelope.Count; i++)
            {
                Vector2 a = waveformEnvelope[i - 1];
                Vector2 b = waveformEnvelope[i];

                int x0 = Mathf.RoundToInt(a.x / clip.length * width);
                int y0 = Mathf.RoundToInt(a.y * (height - 1));
                int x1 = Mathf.RoundToInt(b.x / clip.length * width);
                int y1 = Mathf.RoundToInt(b.y * (height - 1));

                // Fill under curve: draw vertical lines down to bottom
                int xStart = Mathf.Min(x0, x1);
                int xEnd = Mathf.Max(x0, x1);
                for (int x = xStart; x <= xEnd; x++)
                {
                    // Linear interpolation to get Y at x
                    float t = (x - x0) / (float)Mathf.Max(1, x1 - x0);
                    float yInterp = Mathf.Lerp(y0, y1, t);
                    DrawVerticalFill(pixels, width, height, x, Mathf.RoundToInt(yInterp), Color.white);
                }

                // Optionally also draw the curve outline itself
                DrawLine(pixels, width, height, x0, y0, x1, y1, Color.white);
            }

            waveformTexture.SetPixels(pixels);
            waveformTexture.Apply();
            waveformTexture.wrapMode = TextureWrapMode.Clamp;
            waveformTexture.filterMode = FilterMode.Bilinear;
            waveformTexture.hideFlags = HideFlags.DontSave;

            WaveformOverlayManager.UpdateWaveform(waveformTexture, editableDuration);
        }

        private void DrawVerticalFill(Color[] pixels, int texWidth, int texHeight, int x, int yTop, Color color)
        {
            yTop = Mathf.Clamp(yTop, 0, texHeight - 1);
            for (int y = 0; y <= yTop; y++)
            {
                if (x >= 0 && x < texWidth)
                    pixels[y * texWidth + x] = color;
            }
        }

        private void DrawLine(Color[] pixels, int texWidth, int texHeight, int x0, int y0, int x1, int y1, Color color)
        {
            int dx = Mathf.Abs(x1 - x0), dy = Mathf.Abs(y1 - y0);
            int sx = (x0 < x1) ? 1 : -1;
            int sy = (y0 < y1) ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                if (x0 >= 0 && x0 < texWidth && y0 >= 0 && y0 < texHeight)
                    pixels[y0 * texWidth + x0] = color;

                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;
                if (e2 > -dy) { err -= dy; x0 += sx; }
                if (e2 < dx) { err += dx; y0 += sy; }
            }
        }

        private void ClearWaveform()
        {
            if (waveformTexture) DestroyImmediate(waveformTexture);
            waveformTexture = null;
        }

        /* ───────────  ADAPTIVE CURVE BUILDER  ────────── */
        private void GenerateWaveformEnvelope(AudioClip clip)
        {
            int channels = clip.channels;
            int sr = clip.frequency;
            int totalSamples = clip.samples;

            float desiredPointCount = Mathf.Lerp(minPointCount, maxPointCount, waveformDetailSlider);
            float STEP_SEC = Mathf.Max(clip.length / desiredPointCount, 1f / sr);
            int stepSamples = Mathf.Max(1, Mathf.RoundToInt(sr * STEP_SEC));
            int steps = Mathf.CeilToInt((float)totalSamples / stepSamples) + 1;

            waveformEnvelope.Clear();
            float[] raw = new float[totalSamples * channels];
            clip.GetData(raw, 0);

            for (int s = 0; s < steps; s++)
            {
                int start = s * stepSamples; if (start >= totalSamples) break;
                int end = Mathf.Min(start + stepSamples, totalSamples);

                double sum = 0; int cnt = 0;
                for (int i = start; i < end; i++) { sum += Mathf.Abs(raw[i * channels]); cnt++; }
                float amp = cnt > 0 ? (float)(sum / cnt) : 0f;
                waveformEnvelope.Add(new Vector2((float)start / sr, amp));
            }
        }

        /* ----------  Ramer–Douglas–Peucker ---------- */
        private static List<int> RDP(List<Vector2> pts, float eps)
        {
            var keep = new HashSet<int> { 0, pts.Count - 1 };
            Recurse(0, pts.Count - 1);
            return keep.ToList();

            void Recurse(int a, int b)
            {
                if (b <= a + 1) return;

                float maxD = 0; int idx = -1;
                Vector2 A = pts[a], B = pts[b];
                float dx = B.x - A.x, dy = B.y - A.y;
                float len2 = dx * dx + dy * dy + 1e-6f;

                for (int i = a + 1; i < b; i++)
                {
                    Vector2 P = pts[i];
                    float d = Mathf.Abs(dy * P.x - dx * P.y + B.x * A.y - B.y * A.x) / Mathf.Sqrt(len2);
                    if (d > maxD) { maxD = d; idx = i; }
                }

                if (maxD > eps && idx != -1)
                {
                    keep.Add(idx);
                    Recurse(a, idx);
                    Recurse(idx, b);
                }
            }
        }

        /* ───────────  UTILITIES  ─────────── */
        private void MatchSharpnessTimesToIntensity()
        {
            if (intensityCurve == null) return;

            var iKeys = intensityCurve.keys;
            var sKeys = sharpnessCurve.keys;

            if (sKeys.Length != iKeys.Length) sKeys = new Keyframe[iKeys.Length];

            for (int i = 0; i < iKeys.Length; i++)
            {
                float time = iKeys[i].time;
                float value = (i < sharpnessCurve.length) ? sharpnessCurve.keys[i].value : .5f;
                sKeys[i] = new Keyframe(time, Mathf.Clamp01(value));
            }
            sharpnessCurve.keys = sKeys;
        }

        private void AdjustCurveDuration(float newDur)
        {
            if (intensityCurve == null || intensityCurve.keys.Length == 0)
            {
                intensityCurve.AddKey(newDur, 1f);
                sharpnessCurve.AddKey(newDur, .5f);
                return;
            }

            var last = intensityCurve.keys.Last();
            if (!Mathf.Approximately(last.time, newDur))
            {
                intensityCurve.RemoveKey(intensityCurve.length - 1);
                sharpnessCurve.RemoveKey(sharpnessCurve.length - 1);

                intensityCurve.AddKey(newDur, Mathf.Clamp01(last.value));
                sharpnessCurve.AddKey(newDur, .5f);
            }
        }

        /* ───────────────  JSON I/O  ─────────────── */
        private void LoadJson(string path)
        {
            var data = JsonUtility.FromJson<HapticData>(File.ReadAllText(path));
            intensityCurve = new AnimationCurve();
            sharpnessCurve = new AnimationCurve();

            foreach (var pt in data.curve)
            {
                intensityCurve.AddKey(new Keyframe(pt.time, Mathf.Clamp01(pt.intensity)));
                sharpnessCurve.AddKey(new Keyframe(pt.time, Mathf.Clamp01(pt.sharpness)));
            }

            if (data.settings != null)
            {
                waveformDetailSlider = data.settings.waveformDetail;
                showWaveformBg = data.settings.showAudioWaveform;
                minPointCount = data.settings.minPointCount;
                maxPointCount = data.settings.maxPointCount;
                curveGenerationResolution = data.settings.curveResolution;
                intensityMax = data.settings.intensityMax;
                sharpnessBaseline = data.settings.sharpnessBaseline;
                sharpnessMax = data.settings.sharpnessMax;
                sharpnessMode = (SharpnessMode)data.settings.sharpnessMode;
                forceSmoothIOS = data.settings.forceSmoothIOS;
                noAmplitudeControlAndroidThreshold = data.settings.noAmplitudeControlAndroidThreshold;
                constantSharpnessValue = data.settings.constantSharpnessValue;

                if (!string.IsNullOrEmpty(data.settings.clipPath))
                {
                    AudioClip loadedAudio = AssetDatabase.LoadAssetAtPath<AudioClip>(data.settings.clipPath);
                    if (loadedAudio != null)
                    {
                        selectedClip = loadedAudio;
                        GenerateWaveformEnvelope(selectedClip);
                        RebuildWaveformTexture(selectedClip);
                        if (showWaveformBg) WaveformOverlayManager.Enable(waveformTexture, editableDuration);
                    }
                }
            }

            editableDuration = intensityCurve.keys.Length > 0 ? intensityCurve.keys.Last().time : 1f;
            currentFilePath = path;
            MatchSharpnessTimesToIntensity();
            unsavedChanges = false;
        }

        private void SaveJson(string path)
        {
            var data = new HapticData();

            for (int i = 0; i < intensityCurve.length; i++)
            {
                var ki = intensityCurve.keys[i];
                float s = (i < sharpnessCurve.length) ? sharpnessCurve.keys[i].value : .5f;
                data.curve.Add(new CurvePoint { time = ki.time, intensity = Mathf.Clamp01(ki.value), sharpness = Mathf.Clamp01(s) });
            }

            data.settings.clipPath = selectedClip ? AssetDatabase.GetAssetPath(selectedClip) : "";
            data.settings.waveformDetail = waveformDetailSlider;
            data.settings.showAudioWaveform = showWaveformBg;
            data.settings.minPointCount = minPointCount;
            data.settings.maxPointCount = maxPointCount;
            data.settings.curveResolution = curveGenerationResolution;
            data.settings.intensityMax = intensityMax;
            data.settings.sharpnessBaseline = sharpnessBaseline;
            data.settings.sharpnessMax = sharpnessMax;
            data.settings.sharpnessMode = (int)sharpnessMode;
            data.settings.forceSmoothIOS = forceSmoothIOS;
            data.settings.noAmplitudeControlAndroidThreshold = noAmplitudeControlAndroidThreshold;
            data.settings.constantSharpnessValue = constantSharpnessValue;

            File.WriteAllText(path, JsonUtility.ToJson(data, true));

            if (!AssetDatabase.IsAssetImportWorkerProcess())
                AssetDatabase.Refresh();
        }

        /* ───────────  CLEAN‑UP  ─────────── */
        private void OnDisable()
        {
            if (state == EditorState.Editing && unsavedChanges)
            {
                bool save = EditorUtility.DisplayDialog("Unsaved Changes",
                    "You have unsaved changes to your Hapthick file. Save before closing?", "Yes", "No");

                if (save)
                {
                    SaveJson(currentFilePath);
                    unsavedChanges = false;
                }
            }

            ClearWaveform();
            WaveformOverlayManager.Disable();
        }

        /* ════════════════════════════════════════════
         *   OVERLAY MANAGER – keeps popup in sync
         * ════════════════════════════════════════════ */
        private static class WaveformOverlayManager
        {
            private static readonly HashSet<EditorWindow> processed = new HashSet<EditorWindow>();
            private static readonly Dictionary<EditorWindow, VisualElement> overlays = new Dictionary<EditorWindow, VisualElement>();

            private static Texture2D waveform;
            private static float durationSec = 1f;
            private static bool enabled;

            private static readonly Type curveWinType =
                Assembly.GetAssembly(typeof(EditorWindow))?.GetType("UnityEditor.CurveEditorWindow");

            private const BindingFlags INST = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;

            public static void Enable(Texture2D tex, float dur)
            {
                waveform = tex;
                durationSec = Mathf.Max(0.0001f, dur);
                if (enabled) return;
                enabled = true;
                EditorApplication.update += Update;
            }

            public static void Disable()
            {
                if (!enabled) return;
                enabled = false;
                EditorApplication.update -= Update;

                foreach (var kv in overlays)
                    if (kv.Key && kv.Value != null)
                        kv.Key.rootVisualElement.Remove(kv.Value);

                overlays.Clear();
                processed.Clear();
            }

            public static void UpdateWaveform(Texture2D tex, float dur)
            {
                waveform = tex;
                if (dur > 0) durationSec = dur;
            }

            private static void Update()
            {
                if (!enabled || waveform == null || curveWinType == null) return;

                foreach (EditorWindow win in Resources.FindObjectsOfTypeAll(curveWinType))
                    if (!processed.Contains(win))
                        InjectOverlay(win);

                processed.RemoveWhere(w => w == null);
            }

            private static void InjectOverlay(EditorWindow win)
            {
                if (win.rootVisualElement == null) return;

                var container = new IMGUIContainer(() =>
                {
                    if (waveform == null) return;

                    if (!TryGetCurveViewRects(win, out Rect graphRect, out Rect shownArea))
                    {
                        // fallback: draw full‑window if reflection failed
                        graphRect = new Rect(0, 0, win.position.width, win.position.height);
                        shownArea = new Rect(0, 0, durationSec, 1);
                    }

                    float uStart = Mathf.Clamp01(shownArea.xMin / durationSec);
                    float uEnd = Mathf.Clamp01(shownArea.xMax / durationSec);
                    float uWidth = Mathf.Max(0.0001f, uEnd - uStart);


                    /* ---- Vertical mapping (new) ----
                       We want Y==0 in data space to line up with whatever
                       pixel row currently represents 0 in the grid.
                    */
                    float pixelsPerUnitY = graphRect.height / shownArea.height;
                    float baselinePixel = graphRect.yMax - (-shownArea.yMin) * pixelsPerUnitY;
                    float waveHeightPx = pixelsPerUnitY;      // because texture encodes 0..1

                    const float trimAmount = 40;

                    Rect dest = new Rect(
                        graphRect.xMin + trimAmount,
                        baselinePixel - waveHeightPx + trimAmount,
                        graphRect.width - trimAmount - trimAmount,
                        waveHeightPx - trimAmount - trimAmount);

                    Rect uv = new Rect(uStart, 0, Mathf.Max(0.0001f, uWidth), 1f);

                    GUI.depth = -2000;
                    GUI.color = new Color(0, .7f, 1f, .3f);
                    GUI.BeginClip(graphRect);      // clip to curve area
                    GUI.DrawTextureWithTexCoords(dest, waveform, uv, true);
                    GUI.EndClip();
                    GUI.color = Color.white;
                    GUI.depth = 0;
                });

                container.pickingMode = PickingMode.Ignore;
                container.style.position = Position.Absolute;
                container.style.top = 0;
                container.style.left = 0;
                container.style.right = 0;
                container.style.bottom = 0;

                win.rootVisualElement.Add(container);

                overlays[win] = container;
                processed.Add(win);
            }

            /// <summary>
            /// Gets the curve graph rectangle and currently visible data area.
            /// </summary>
            private static bool TryGetCurveViewRects(EditorWindow win, out Rect drawRect, out Rect shownArea)
            {
                drawRect = shownArea = default;

                try
                {
                    var ceField = curveWinType.GetField("m_CurveEditor", INST);
                    if (ceField == null) return false;

                    object curveEditor = ceField.GetValue(win);
                    if (curveEditor == null) return false;

                    var drawRectProp = curveEditor.GetType().GetProperty("drawRect", INST);
                    var shownProp = curveEditor.GetType().GetProperty("shownAreaInsideMargins", INST);

                    if (drawRectProp == null || shownProp == null) return false;

                    drawRect = (Rect)drawRectProp.GetValue(curveEditor, null);
                    shownArea = (Rect)shownProp.GetValue(curveEditor, null);
                    return true;
                }
                catch
                {
                    return false;
                }
            }
        }

        /* ───────────  QR Code Generation  ─────────── */

        private async void UploadHapthickAndGenerateQR(string path)
        {
            try
            {
                byte[] fileData = File.ReadAllBytes(path);
                WWWForm form = new WWWForm();
                form.AddField("UPLOADCARE_PUB_KEY", uploadcarePublicKey);
                form.AddField("UPLOADCARE_STORE", "auto");
                form.AddBinaryData("file", fileData, Path.GetFileName(path), "application/json");

                UnityWebRequest uploadReq = UnityWebRequest.Post("https://upload.uploadcare.com/base/", form);
                var uploadOp = uploadReq.SendWebRequest();

                while (!uploadOp.isDone) await System.Threading.Tasks.Task.Yield();

                if (uploadReq.result != UnityWebRequest.Result.Success)
                    throw new Exception(uploadReq.error);

                string json = uploadReq.downloadHandler.text;
                string uuid = JsonUtility.FromJson<UploadcareResult>(json).file;

                string fullUrl = $"https://ucarecdn.com/{uuid}/{Path.GetFileName(path)}";

                // Generate QR via QRServer (no API key needed)
                string qrUrl = $"https://api.qrserver.com/v1/create-qr-code/?data={UnityWebRequest.EscapeURL(fullUrl)}&size=200x200";

                UnityWebRequest qrReq = UnityWebRequestTexture.GetTexture(qrUrl);
                var qrOp = qrReq.SendWebRequest();

                while (!qrOp.isDone) await System.Threading.Tasks.Task.Yield();

                if (qrReq.result != UnityWebRequest.Result.Success)
                    throw new Exception(qrReq.error);

                qrTexture = DownloadHandlerTexture.GetContent(qrReq);
                qrError = null;
            }
            catch (Exception ex)
            {
                qrError = ex.Message;
                qrTexture = null;
            }

            isGeneratingQR = false;
            Repaint();
        }

        [Serializable]
        private class UploadcareResult { public string file; }


    }
}