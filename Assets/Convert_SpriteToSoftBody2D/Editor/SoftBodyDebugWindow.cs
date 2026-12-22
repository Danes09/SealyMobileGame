using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using RoundBoxGames.SpriteSoftBody2D;

namespace RoundBoxGames.SpriteSoftBody2D.EditorTools
{
    /// <summary>
    /// Editor window that shows a live breakdown of SpriteSoftBody2D sleep/wake
    /// states across the active scene. Open via Window > Soft Body Debug.
    /// </summary>
    public class SoftBodyDebugWindow : EditorWindow
    {
        // ── Constants ─────────────────────────────────────────────────────────────
        private const float RefreshInterval  = 0.25f;   // seconds between auto-refresh
        private const float RowHeight        = 20f;
        private const float ScrollAreaHeight = 320f;

        // ── State ─────────────────────────────────────────────────────────────────
        private SpriteSoftBody2D[]       _allBodies   = System.Array.Empty<SpriteSoftBody2D>();
        private Vector2                  _scrollPos;
        private double                   _lastRefreshTime;
        private bool                     _autoRefresh = true;
        private string                   _searchFilter = string.Empty;

        // ── Colours ───────────────────────────────────────────────────────────────
        private static readonly Color ColActive    = new Color(0.20f, 0.80f, 0.35f, 1f);
        private static readonly Color ColSleeping  = new Color(0.85f, 0.40f, 0.30f, 1f);
        private static readonly Color ColVisible   = new Color(0.35f, 0.65f, 1.00f, 1f);
        private static readonly Color ColHidden    = new Color(0.55f, 0.55f, 0.55f, 1f);

        // ─────────────────────────────────────────────────────────────────────────

        [MenuItem("Window/Soft Body Debug")]
        public static void Open() =>
            GetWindow<SoftBodyDebugWindow>("Soft Body Debug").Show();

        private void OnEnable()
        {
            Refresh();
            EditorApplication.update += OnEditorUpdate;
        }

        private void OnDisable() =>
            EditorApplication.update -= OnEditorUpdate;

        private void OnEditorUpdate()
        {
            if (!_autoRefresh) return;
            if (EditorApplication.timeSinceStartup - _lastRefreshTime < RefreshInterval) return;
            Refresh();
            Repaint();
        }

        // ── Data collection ───────────────────────────────────────────────────────

        /// <summary>Collects all SpriteSoftBody2D instances in all loaded scenes.</summary>
        private void Refresh()
        {
            _allBodies = Object.FindObjectsByType<SpriteSoftBody2D>(FindObjectsSortMode.None);
            _lastRefreshTime = EditorApplication.timeSinceStartup;
        }

        // ── GUI ───────────────────────────────────────────────────────────────────

        private void OnGUI()
        {
            DrawToolbar();
            DrawSummary();
            EditorGUILayout.Space(4);
            DrawTable();
        }

        private void DrawToolbar()
        {
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);

            _autoRefresh = GUILayout.Toggle(_autoRefresh, "Auto Refresh", EditorStyles.toolbarButton, GUILayout.Width(100));

            if (GUILayout.Button("Refresh Now", EditorStyles.toolbarButton, GUILayout.Width(90)))
                Refresh();

            GUILayout.FlexibleSpace();

            EditorGUILayout.LabelField("Filter:", GUILayout.Width(38));
            _searchFilter = EditorGUILayout.TextField(_searchFilter, EditorStyles.toolbarSearchField, GUILayout.Width(160));

            EditorGUILayout.EndHorizontal();
        }

        private void DrawSummary()
        {
            int total    = 0;
            int active   = 0;  // setup and not sleeping
            int sleeping = 0;
            int visible  = 0;

            foreach (var body in _allBodies)
            {
                if (body == null || !body.IsSetup) continue;
                total++;
                if (body.IsPhysicsSleeping) sleeping++;
                else                        active++;
                if (body.IsVisible)         visible++;
            }

            int notSetup = _allBodies.Length - total;

            EditorGUILayout.BeginVertical(EditorStyles.helpBox);

            EditorGUILayout.BeginHorizontal();
            DrawBadge($"Total Found  {_allBodies.Length}",  Color.white);
            DrawBadge($"Not Setup  {notSetup}",             ColHidden);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.BeginHorizontal();
            DrawBadge($"Setup  {total}",      Color.white);
            DrawBadge($"Active  {active}",    ColActive);
            DrawBadge($"Sleeping  {sleeping}", ColSleeping);
            DrawBadge($"Visible  {visible}",  ColVisible);
            EditorGUILayout.EndHorizontal();

            EditorGUILayout.EndVertical();
        }

        private void DrawTable()
        {
            // Header
            EditorGUILayout.BeginHorizontal(EditorStyles.toolbar);
            GUILayout.Label("GameObject",    GUILayout.Width(200));
            GUILayout.Label("Setup",         GUILayout.Width(44));
            GUILayout.Label("Visible",       GUILayout.Width(56));
            GUILayout.Label("Physics",       GUILayout.Width(64));
            GUILayout.Label("Points",        GUILayout.Width(48));
            EditorGUILayout.EndHorizontal();

            _scrollPos = EditorGUILayout.BeginScrollView(_scrollPos, GUILayout.Height(ScrollAreaHeight));

            foreach (var body in _allBodies)
            {
                if (body == null) continue;
                if (!string.IsNullOrEmpty(_searchFilter) &&
                    !body.gameObject.name.ToLower().Contains(_searchFilter.ToLower()))
                    continue;

                DrawRow(body);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawRow(SpriteSoftBody2D body)
        {
            bool isSetup    = body.IsSetup;
            bool isVisible  = body.IsVisible;
            bool isSleeping = body.IsPhysicsSleeping;

            Rect rowRect = EditorGUILayout.BeginHorizontal();

            // Subtle row background based on state
            Color bg = !isSetup   ? new Color(0.5f, 0.5f, 0.5f, 0.08f)
                     : isSleeping ? new Color(0.9f, 0.3f, 0.2f, 0.12f)
                     :              new Color(0.2f, 0.8f, 0.3f, 0.10f);
            EditorGUI.DrawRect(rowRect, bg);

            // Clickable name — selects the object in the hierarchy
            if (GUILayout.Button(body.gameObject.name, EditorStyles.label, GUILayout.Width(200)))
                Selection.activeGameObject = body.gameObject;

            DrawStatusDot(isSetup,   "●", "○", ColActive,   ColHidden,  44);
            DrawStatusDot(isVisible, "●", "○", ColVisible,  ColHidden,  56);

            if (!isSetup)
            {
                GUI.contentColor = ColHidden;
                GUILayout.Label("—", GUILayout.Width(64));
                GUILayout.Label("—", GUILayout.Width(48));
                GUI.contentColor = Color.white;
            }
            else
            {
                GUI.contentColor = isSleeping ? ColSleeping : ColActive;
                GUILayout.Label(isSleeping ? "Sleeping" : "Active", GUILayout.Width(64));
                GUI.contentColor = Color.white;
                GUILayout.Label(body.PointCount.ToString(), GUILayout.Width(48));
            }

            EditorGUILayout.EndHorizontal();
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private static void DrawBadge(string text, Color color)
        {
            var prev = GUI.contentColor;
            GUI.contentColor = color;
            GUILayout.Label(text, EditorStyles.boldLabel);
            GUI.contentColor = prev;
        }

        private static void DrawStatusDot(bool state, string on, string off, Color onColor, Color offColor, float width)
        {
            var prev = GUI.contentColor;
            GUI.contentColor = state ? onColor : offColor;
            GUILayout.Label(state ? on : off, GUILayout.Width(width));
            GUI.contentColor = prev;
        }
    }
}
