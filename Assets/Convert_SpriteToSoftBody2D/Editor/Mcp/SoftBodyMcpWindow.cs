#if UNITY_EDITOR
using System;
using System.Security.Cryptography;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D.Editor.Mcp
{
    /// <summary>Project-local, explicit opt-in controls for the optional MCP integration.</summary>
    internal sealed class SoftBodyMcpWindow : EditorWindow
    {
        private const int DefaultPort = 18742;
        private const int MinimumPort = 1024;
        private const int MaximumPort = 65535;
        private const int TokenBytes = 32;
        private const int MinimumWindowWidth = 480;
        private const int MinimumWindowHeight = 540;
        private const string WindowMenu = "Tools/SpriteSoftBody2D/MCP Integration";

        // Session-only by design: never serialize a bearer credential into project assets,
        // layouts, EditorPrefs, logs, source control, or copied configuration automatically.
        [NonSerialized] private string _token;
        [NonSerialized] private bool _showToken;
        [NonSerialized] private Vector2 _scrollPosition;
        [NonSerialized] private string _uiMessage;
        [SerializeField] private int _port = DefaultPort;
        private static bool _allowWrites;

        internal static bool AllowWrites => _allowWrites;

        [MenuItem(WindowMenu)]
        private static void OpenWindow()
        {
            var window = GetWindow<SoftBodyMcpWindow>("Soft Body MCP");
            window.minSize = new Vector2(MinimumWindowWidth, MinimumWindowHeight);
            window.Show();
        }

        private void OnEnable()
        {
            minSize = new Vector2(MinimumWindowWidth, MinimumWindowHeight);
            EditorApplication.update += RefreshStatus;
            AssemblyReloadEvents.beforeAssemblyReload += ClearWritePermission;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
        }

        private void OnDisable()
        {
            EditorApplication.update -= RefreshStatus;
            AssemblyReloadEvents.beforeAssemblyReload -= ClearWritePermission;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            StopAndForgetCredentials();
        }

        private static void ClearWritePermission()
        {
            _allowWrites = false;
        }

        private static void OnPlayModeChanged(PlayModeStateChange state)
        {
            ClearWritePermission();
        }

        private void RefreshStatus()
        {
            if (SoftBodyMcpServer.Port == 0) ClearWritePermission();
            Repaint();
        }

        private void OnGUI()
        {
            _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
            EditorGUILayout.LabelField("SpriteSoftBody2D MCP", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Optional, local Unity Editor integration for AI clients supporting MCP Streamable HTTP " +
                "and custom Authorization headers. No external executable or Node.js is required. " +
                "Nothing starts automatically or runs in a game build.", MessageType.Info);

            bool active = SoftBodyMcpServer.Port != 0;
            string endpoint = "http://127.0.0.1:" + (active ? SoftBodyMcpServer.Port : _port) + "/mcp/";
            EditorGUILayout.LabelField("Status", SoftBodyMcpServer.IsRunning ? "Listening (localhost only)" : active ? "Starting..." : "Stopped");
            using (new EditorGUI.DisabledScope(active))
                _port = EditorGUILayout.IntSlider("Port", _port, MinimumPort, MaximumPort);
            EditorGUILayout.SelectableLabel(endpoint, EditorStyles.textField, GUILayout.Height(EditorGUIUtility.singleLineHeight));

            using (new EditorGUI.DisabledScope(active))
            {
                _showToken = EditorGUILayout.Toggle("Show session token", _showToken);
                if (_showToken)
                    EditorGUILayout.SelectableLabel(_token ?? "Generate a token to begin.", EditorStyles.textField,
                        GUILayout.Height(EditorGUIUtility.singleLineHeight));
                else
                    EditorGUILayout.LabelField("Bearer token", string.IsNullOrEmpty(_token) ? "Not generated" : "Generated (hidden)");
                if (GUILayout.Button("Generate New Session Token")) GenerateToken();
            }
            using (new EditorGUI.DisabledScope(string.IsNullOrEmpty(_token)))
            {
                if (GUILayout.Button("Copy Bearer Token"))
                {
                    EditorGUIUtility.systemCopyBuffer = _token;
                    _uiMessage = "Token copied. Treat it as a secret and clear your clipboard after configuring the client.";
                }
            }

            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(active || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling))
                {
                    if (GUILayout.Button("Start Local Server"))
                    {
                        if (string.IsNullOrEmpty(_token)) GenerateToken();
                        ClearWritePermission();
                        _uiMessage = null;
                        SoftBodyMcpServer.Start(_port, _token);
                    }
                }
                using (new EditorGUI.DisabledScope(!active))
                    if (GUILayout.Button("Stop")) StopAndForgetCredentials();
            }

            using (new EditorGUI.DisabledScope(!SoftBodyMcpServer.IsRunning))
            {
                bool requestedWrites = EditorGUILayout.Toggle("Allow scene authoring", _allowWrites);
                if (requestedWrites != _allowWrites)
                {
                    _allowWrites = requestedWrites && EditorUtility.DisplayDialog("Allow MCP scene authoring?",
                        "Connected clients can request creating soft bodies, changing allowlisted settings, and rebuilding/resetting generated content. " +
                        "Every edit still requires your approval in Unity. Setup/reset are NOT Undo-supported. " +
                        "Setup can save generated cache assets and unrelated dirty assets through the core tool's SaveAssets call. " +
                        "Keep your project backed up. No scene is saved automatically.", "Allow With Confirmation", "Keep Read-Only");
                }
            }
            if (!string.IsNullOrEmpty(SoftBodyMcpServer.LastError))
                EditorGUILayout.HelpBox(SoftBodyMcpServer.LastError, MessageType.Error);
            if (!string.IsNullOrEmpty(_uiMessage)) EditorGUILayout.HelpBox(_uiMessage, MessageType.Info);

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Connect a client", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "1. Start the server and leave this window open.\n" +
                "2. Add a Streamable HTTP server in your AI client using the endpoint above.\n" +
                "3. Add the HTTP header Authorization: Bearer <your session token>.\n" +
                "4. Connect, then ask the client to list SpriteSoftBody2D bodies or eligible sprites.\n\n" +
                "Header configuration varies by client. Copying the template below does not modify any client configuration. " +
                "Clients supporting only stdio or legacy HTTP+SSE need a separate adapter (not included). " +
                "Browser-based connections and OAuth discovery are intentionally unsupported.", MessageType.None);
            if (GUILayout.Button("Copy Generic Configuration Template (No Secret)"))
            {
                var template = new JObject
                {
                    ["mcpServers"] = new JObject
                    {
                        ["sprite-soft-body-2d"] = new JObject
                        {
                            ["url"] = endpoint,
                            ["headers"] = new JObject { ["Authorization"] = "Bearer <PASTE_SESSION_TOKEN_HERE>" }
                        }
                    }
                };
                EditorGUIUtility.systemCopyBuffer = template.ToString(Formatting.Indented);
                _uiMessage = "Generic template copied without your token. Adapt the header syntax to your MCP client.";
            }

            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Scope and release status", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Preview integration v0.1.0 — validate with your target clients before shipping. " +
                "Supports body/target discovery, inspection, settings schemas, sprite search, component creation, " +
                "typed settings edits, setup and reset in manually saved, loaded scenes.\n\n" +
                "For safety, v1 setup/reset rejects prefab instances, nested bodies, SpriteSkin/bone-driven setups, " +
                "external controllers, outline rendering, and global timestep overrides. Bone tracking is inspection-only. " +
                "No arbitrary scripts, shell access, scene saving, or asset import operations are exposed. " +
                "A sprite's cache assets may be shared: review setup confirmation before approving.\n\n" +
                "Distribution: include the MCP Editor folder with your tool, along with its required runtime scripts " +
                "and GPU/morph partials. Requires Unity's com.unity.nuget.newtonsoft-json package (3.2.2 in this project). " +
                "This integration has been compiled against Unity 6000.3; other versions/platforms require validation. " +
                "The core tool also requires its existing 2D Animation/SpriteShape dependencies.\n\n" +
                "The server stops when this window closes, scripts reload, Play Mode changes, or Unity quits. " +
                "Restart and reconnect with a new token after stopping. Use a different port for another project.", MessageType.Warning);
            EditorGUILayout.EndScrollView();
        }

        private void GenerateToken()
        {
            byte[] bytes = new byte[TokenBytes];
            using (RandomNumberGenerator generator = RandomNumberGenerator.Create()) generator.GetBytes(bytes);
            _token = BitConverter.ToString(bytes).Replace("-", string.Empty).ToLowerInvariant();
            Array.Clear(bytes, 0, bytes.Length);
            _showToken = false;
            _uiMessage = "New session token generated. It is kept only in memory.";
        }

        private void StopAndForgetCredentials()
        {
            SoftBodyMcpServer.Stop();
            ClearWritePermission();
            _token = null;
            _showToken = false;
        }
    }
}
#endif
