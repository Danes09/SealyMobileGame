using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    [CustomEditor(typeof(GooeySoftBodyTile))]
    public sealed class GooeySoftBodyTileEditor : UnityEditor.Editor
    {
        private const int BrushControlHint = 420812;
        private const float DefaultRadius = 14f;
        private const float MinimumRadius = 5f;
        private const float MaximumRadius = 40f;
        private const float MarkerScale = 0.045f;
        private static readonly string[] SideLabels = { "Off", "North", "East", "South", "West" };
        private static readonly string[] EdgeFields = { "", "north", "east", "south", "west" };
        private static readonly Color[] EdgeColors = { Color.white, Color.cyan, Color.yellow, Color.magenta, Color.green };
        private int selectedSide;
        private bool erase;
        private float radius = DefaultRadius;
        private Vector2 lastMouse;
        private Vector2[] projectedPoints;
        private int activeControl;

        /// <summary>Draws edge selection and the regular tile settings.</summary>
        public override void OnInspectorGUI()
        {
            using (new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode))
            {
                EditorGUILayout.LabelField("Scene View Edge Paint", EditorStyles.boldLabel);
                EditorGUI.BeginChangeCheck();
                selectedSide = GUILayout.Toolbar(selectedSide, SideLabels);
                if (selectedSide != 0)
                {
                    erase = EditorGUILayout.Toggle("Erase Points", erase);
                    radius = EditorGUILayout.Slider("Brush Radius", radius, MinimumRadius, MaximumRadius);
                    EditorGUILayout.HelpBox("Left-click or drag in the Scene view to paint. Hold Shift to erase, and Alt to navigate. " +
                        "Painting changes only this side's Point Indices; set Open separately to allow connections.", MessageType.Info);
                }
                if (EditorGUI.EndChangeCheck()) SceneView.RepaintAll();
            }

            DrawDefaultInspector();
        }

        private void OnDisable() => ReleaseStroke();

        private void OnSceneGUI()
        {
            if (selectedSide == 0 || EditorApplication.isPlayingOrWillChangePlaymode)
            {
                ReleaseStroke();
                return;
            }

            var tile = (GooeySoftBodyTile)target;
            var body = tile.GetComponent<SpriteSoftBody2D>();
            if (body == null || !body.GetRingPreviewPositions(out var ring, out _)) return;

            Event input = Event.current;
            int control = GUIUtility.GetControlID(BrushControlHint, FocusType.Passive);
            string edge = EdgeFields[selectedSide];
            if (input.type == EventType.Layout && !input.alt) HandleUtility.AddDefaultControl(control);

            if (input.type == EventType.Repaint)
            {
                DrawPoints(tile, ring, edge);
                return;
            }

            EventType type = input.GetTypeForControl(control);
            if (activeControl == control && (type == EventType.MouseUp || input.type == EventType.Ignore))
            {
                ReleaseStroke();
                if (type == EventType.MouseUp) input.Use();
                return;
            }

            if (input.alt || input.button != 0) return;
            if (type == EventType.MouseDown && GUIUtility.hotControl == 0 && HandleUtility.nearestControl == control)
            {
                activeControl = control;
                GUIUtility.hotControl = control;
                lastMouse = input.mousePosition;
            }
            else if (type != EventType.MouseDrag || activeControl != control || GUIUtility.hotControl != control)
            {
                return;
            }

            if (projectedPoints == null || projectedPoints.Length != ring.Length)
                projectedPoints = new Vector2[ring.Length];
            for (int i = 0; i < ring.Length; i++)
            {
                var position = new Vector3(ring[i].x, ring[i].y, tile.transform.position.z);
                Vector3 projected = HandleUtility.WorldToGUIPointWithDepth(position);
                projectedPoints[i] = projected.z > 0f ? (Vector2)projected : Vector2.positiveInfinity;
            }
            PaintStroke(serializedObject, edge, projectedPoints, lastMouse, input.mousePosition, radius, !erase && !input.shift);
            lastMouse = input.mousePosition;
            input.Use();
            Repaint();
            SceneView.RepaintAll();
        }

        private void ReleaseStroke()
        {
            if (activeControl != 0 && GUIUtility.hotControl == activeControl) GUIUtility.hotControl = 0;
            activeControl = 0;
        }

        private void DrawPoints(GooeySoftBodyTile tile, Vector2[] ring, string edge)
        {
            serializedObject.UpdateIfRequiredOrScript();
            var selected = ReadIndices(serializedObject.FindProperty(edge + ".pointIndices"));
            for (int i = 0; i < ring.Length; i++)
            {
                var position = new Vector3(ring[i].x, ring[i].y, tile.transform.position.z);
                using (new Handles.DrawingScope(selected.Contains(i) ? EdgeColors[selectedSide] : Color.white))
                {
                    Handles.SphereHandleCap(0, position, Quaternion.identity,
                        HandleUtility.GetHandleSize(position) * MarkerScale, EventType.Repaint);
                }
            }
        }

        /// <summary>Applies one projected Scene view brush stroke to an edge's point indices.</summary>
        public static bool PaintStroke(SerializedObject tile, string edge, Vector2[] points, Vector2 start, Vector2 end, float radius, bool add)
        {
            if (tile == null || points == null || radius <= 0f) return false;
            tile.UpdateIfRequiredOrScript();
            var property = tile.FindProperty(edge + ".pointIndices");
            if (property == null) return false;

            var selected = ReadIndices(property);
            Vector2 delta = end - start;
            float lengthSquared = delta.sqrMagnitude;
            float radiusSquared = radius * radius;
            bool changed = false;
            for (int i = 0; i < points.Length; i++)
            {
                Vector2 point = points[i];
                if (float.IsInfinity(point.x) || float.IsInfinity(point.y)) continue;
                float fraction = lengthSquared > 0f ? Mathf.Clamp01(Vector2.Dot(point - start, delta) / lengthSquared) : 0f;
                if ((point - (start + fraction * delta)).sqrMagnitude > radiusSquared) continue;
                changed |= add ? selected.Add(i) : selected.Remove(i);
            }
            if (!changed) return false;

            property.arraySize = selected.Count;
            int index = 0;
            foreach (int point in selected) property.GetArrayElementAtIndex(index++).intValue = point;
            return tile.ApplyModifiedProperties();
        }

        private static SortedSet<int> ReadIndices(SerializedProperty property)
        {
            var indices = new SortedSet<int>();
            for (int i = 0; i < property.arraySize; i++) indices.Add(property.GetArrayElementAtIndex(i).intValue);
            return indices;
        }
    }
}
