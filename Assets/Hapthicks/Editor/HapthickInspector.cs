// © Moein Zavar. All rights reserved.
// Full documentation available at: https://moeinzavar.me/hapthicks

using UnityEditor;
using UnityEngine;
using System.IO;
using System;
using System.Reflection;

/// <summary>
/// Custom inspector for .hapthick assets, showing intensity and sharpness curves,
/// and a button to open them in the full Haptic Editor.
/// </summary>

namespace Hapthicks.Editor
{
    [CustomEditor(typeof(TextAsset))]
    public class HapthickInspector : UnityEditor.Editor
    {
        private AnimationCurve intensityCurve;  // Curve for haptic intensity
        private AnimationCurve sharpnessCurve;  // Curve for haptic sharpness
        private bool isHapthick = false;        // Is the asset a .hapthick file?
        private float duration = 1f;            // Duration of the haptic event
        private bool forcedSmoothIOS = false; // Whether to force smooth playback on iOS
        private float noAmplitudeControlAndroidThreshold = 0.5f; // Threshold for no amplitude control on Android
        private bool useSharpnessCurve = true; // Whether to use the sharpness curve
        private float sharpnessConstantValue = 0.5f; // Constant sharpness value if sharpness mode is constant

        /// <summary>
        /// Custom inspector GUI override.
        /// Displays curves and open-in-editor button for .hapthick files.
        /// </summary>
        public override void OnInspectorGUI()
        {
            // Get the path of the selected asset
            string assetPath = AssetDatabase.GetAssetPath(target);
            isHapthick = assetPath.EndsWith(".hapthick");

            // If this isn't a .hapthick file, show the default inspector and exit
            if (!isHapthick)
            {
                base.OnInspectorGUI();
                return;
            }

            // If curves aren't loaded yet, load them from file
            if (intensityCurve == null || sharpnessCurve == null)
            {
                LoadCurves(assetPath);
            }

            bool wasEnabled = GUI.enabled;
            GUI.enabled = true;

            EditorGUILayout.Space();

            GUILayout.Label("Hapthick Settings", EditorStyles.boldLabel);

            // Show duration
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Duration: ");
            EditorGUILayout.LabelField(duration.ToString("0.###") + "s", GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            //Show forced smooth playback setting for iOS
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Force Smooth on iOS (Use Continues Only):");
            EditorGUILayout.LabelField(forcedSmoothIOS.ToString(), GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            // Show no amplitude control threshold for Android
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("No Amplitude Control Threshold (Android):");
            EditorGUILayout.LabelField(noAmplitudeControlAndroidThreshold.ToString("0.###"), GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(20);

            GUILayout.Label("Sharpness Settings", EditorStyles.boldLabel);
            // Show sharpness curve usage setting
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Sharpness Mode:");
            EditorGUILayout.LabelField(useSharpnessCurve ? "Curve" : "Constant", GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            // Show constant sharpness value
            EditorGUILayout.Space();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Constant Sharpness Value:");
            EditorGUILayout.LabelField(sharpnessConstantValue.ToString("0.###"), GUILayout.Width(60));
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(20);


            // Draw the intensity curve
            GUILayout.Label("Intensity", EditorStyles.boldLabel);
            intensityCurve = DrawMyCurve(intensityCurve, Color.green);
            GUILayout.Space(10);

            // Draw the sharpness curve
            GUILayout.Label("Sharpness", EditorStyles.boldLabel);
            sharpnessCurve = DrawMyCurve(sharpnessCurve, Color.cyan);
            GUILayout.Space(15);

            // Button to open this .hapthick asset in the custom Haptic Editor
            if (GUILayout.Button("Open in Haptic Editor"))
            {
                HapthickEditor.OpenAsset(assetPath);
            }

            GUI.enabled = wasEnabled;
        }

        /// <summary>
        /// Draws a curve field with a given color, and clamps zoom in the editor.
        /// </summary>
        private AnimationCurve DrawMyCurve(AnimationCurve curve, Color color)
        {
            // Reserve space for curve display
            Rect rect = GUILayoutUtility.GetRect(10, 150, GUILayout.ExpandWidth(true));

            // Draw curve
            var result = EditorGUI.CurveField(rect, GUIContent.none, curve, color, new Rect(0, 0, duration, 1f));

            // Clamp zoom in Unity curve editor so you can't zoom out too far horizontally or vertically
            ClampZoomOutInThisCurveEditor(duration);

            return result;
        }

        /// <summary>
        /// Uses reflection to clamp the zoom in all open CurveEditorWindow instances to the right bounds.
        /// Prevents users from zooming out beyond a reasonable haptic length.
        /// </summary>
        private void ClampZoomOutInThisCurveEditor(float maxDuration)
        {
            var curveWinType = typeof(EditorWindow).Assembly.GetType("UnityEditor.CurveEditorWindow");
            if (curveWinType == null) return;

            // Iterate all open curve editor windows
            foreach (EditorWindow win in Resources.FindObjectsOfTypeAll(curveWinType))
            {
                var field = curveWinType.GetField("m_CurveEditor", BindingFlags.Instance | BindingFlags.NonPublic);
                if (field == null) continue;

                var curveEditor = field.GetValue(win);
                if (curveEditor == null) continue;

                // Get SetShownHRangeInsideMargins and SetShownVRangeInsideMargins methods (if any)
                var setShownH = curveEditor.GetType().GetMethod("SetShownHRangeInsideMargins", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                var setShownV = curveEditor.GetType().GetMethod("SetShownVRangeInsideMargins", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);

                // Read shown area property to decide if clamping is needed
                var shownProp = curveEditor.GetType().GetProperty("shownAreaInsideMargins", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
                if (shownProp == null) continue;

                Rect shown = (Rect)shownProp.GetValue(curveEditor);

                float minX = shown.xMin;
                float maxX = shown.xMax;

                // Clamp horizontal zoom out (allow 25% extra but no more)
                if (maxX - minX > maxDuration * 1.25f)
                {
                    setShownH?.Invoke(curveEditor, new object[] { 0f, maxDuration * 1.25f });
                }

                // Clamp vertical zoom always to 0-1
                setShownV?.Invoke(curveEditor, new object[] { 0f, 1f });

                break; // only patch one editor window
            }
        }

        /// <summary>
        /// Reverts a curve to the version on disk (reloads from the asset file).
        /// Not used in default inspector, but could be for undo/redo or reset.
        /// </summary>
        private void RevertCurve(AnimationCurve curve, string path, bool isIntensity)
        {
            string json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<HapticData>(json);

            curve.keys = new Keyframe[0];  // Clear curve keys

            foreach (var p in data.curve)
            {
                float value = isIntensity
                    ? Mathf.Clamp01(p.intensity)
                    : (data.settings.sharpnessMode == 1 ? data.settings.constantSharpnessValue : Mathf.Clamp01(p.sharpness));
                curve.AddKey(new Keyframe(p.time, value));
            }
            GUI.changed = false;
        }

        /// <summary>
        /// Loads the intensity and sharpness curves from the .hapthick JSON data file.
        /// </summary>
        private void LoadCurves(string path)
        {
            string json = File.ReadAllText(path);
            var data = JsonUtility.FromJson<HapticData>(json);

            intensityCurve = new AnimationCurve();
            sharpnessCurve = new AnimationCurve();

            // If sharpness mode is constant, all sharpness values are set to the constant.
            bool forceConstant = data.settings != null && data.settings.sharpnessMode == 1;
            float constantVal = data.settings != null ? data.settings.constantSharpnessValue : 0.5f;

            foreach (var p in data.curve)
            {
                intensityCurve.AddKey(new Keyframe(p.time, Mathf.Clamp01(p.intensity)));
                sharpnessCurve.AddKey(new Keyframe(p.time, forceConstant ? constantVal : Mathf.Clamp01(p.sharpness)));
            }

            // Get the duration from the last key in the intensity curve
            duration = intensityCurve.length > 0 ? intensityCurve.keys[^1].time : 1f;

            if (data.settings != null)
            {
                //Get the forced smooth playback setting for iOS
                forcedSmoothIOS = data.settings.forceSmoothIOS;

                // Get the no amplitude control threshold for Android
                noAmplitudeControlAndroidThreshold = data.settings.noAmplitudeControlAndroidThreshold;

                // Get the sharpness curve usage setting
                useSharpnessCurve = data.settings.sharpnessMode == 0; // 0

                // Get the constant value
                sharpnessConstantValue = data.settings.constantSharpnessValue;
            }
        }
    }
}