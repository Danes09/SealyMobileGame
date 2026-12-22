using System.Collections.Generic;
using UnityEngine;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Moves a flying character either to random positions within a radius (Random mode)
    /// or along a user-defined sequence of waypoints (Waypoint mode).
    /// Waypoints are placed by clicking in the Scene view while "Add Waypoint" mode is active.
    /// Supports both 2D and 3D, ping-pong or loop travel order, hover oscillation, and animation.
    /// </summary>
    public class DemoFlyingPatrolController : MonoBehaviour
    {
        // ── Enums ─────────────────────────────────────────────────────────────────

        public enum MovementMode  { _2D, _3D }
        public enum PatrolMode    { Random, Waypoint }
        public enum WaypointLoop  { Loop, PingPong }

        // ── Inspector ─────────────────────────────────────────────────────────────

        [Header("Movement")]
        public MovementMode movementMode = MovementMode._2D;
        public float moveSpeed = 2f;
        [Tooltip("How close the character must get to a target before it is considered reached.")]
        public float arrivalThreshold = 0.2f;

        [Tooltip("When enabled, the object flips its X scale to face the direction of travel (2D). " +
                 "Disable for objects that should not mirror when changing direction.")]
        public bool flipDirectionWithMovement = true;

        [Tooltip("When enabled, the object rotates to face the direction of travel (3D). " +
                 "Disable for objects that should keep their original orientation.")]
        public bool rotateDirectionWithMovement = true;

        [Header("Patrol Mode")]
        public PatrolMode patrolMode = PatrolMode.Random;

        // Random sub-settings
        [Tooltip("World-space centre of the patrol area (Random mode). Defaults to start position if empty.")]
        public Transform patrolCenter;
        [Tooltip("Maximum distance from the patrol centre a random target can be chosen.")]
        public float patrolRadius = 5f;

        // Waypoint sub-settings
        [Tooltip("Ordered list of world-space waypoint positions (Waypoint mode).")]
        public List<Vector3> waypoints = new List<Vector3>();
        [Tooltip("How the character travels through the waypoint list once it reaches the end.")]
        public WaypointLoop waypointLoop = WaypointLoop.Loop;

        [Header("Hover")]
        [Tooltip("Gentle up/down oscillation on top of movement. Set amplitude to 0 to disable.")]
        public float hoverAmplitude = 0.3f;
        public float hoverFrequency = 1.2f;

        [Header("Pause at Destinations")]
        [Tooltip("Time in seconds to linger at each destination before moving to the next.")]
        public float pauseDuration = 0.5f;

        [Header("Animation")]
        public Animator animator;
        public AnimationClip idleClip;
        public AnimationClip flyClip;
        [Tooltip("Multiplier applied to the playback speed of all clips.")]
        public float animationSpeed = 1f;

        // ── Private state ─────────────────────────────────────────────────────────

        private Rigidbody    rb;
        private Rigidbody2D  rb2D;
        private Vector3      originalScale;
        private Vector3      centerPosition;   // used by Random mode
        private Vector3      currentTarget;

        private bool isPausing  = false;
        private float pauseTimer = 0f;
        private float hoverTime  = 0f;

        // Waypoint traversal
        private int  waypointIndex    = 0;
        private int  pingPongDirection = 1;   // +1 forward, -1 backward

        // Animation
        private AnimatorOverrideController overrideController;
        private bool hasAnimator;

        private const string IdleStateName = "Idle";
        private const string FlyStateName  = "Fly";

        private static readonly int IdleStateHash = Animator.StringToHash(IdleStateName);
        private static readonly int FlyStateHash  = Animator.StringToHash(FlyStateName);

        private enum AnimState { None, Idle, Fly }
        private AnimState currentAnimState = AnimState.None;

        // ── Unity lifecycle ───────────────────────────────────────────────────────

        void Start()
        {
            originalScale  = transform.localScale;
            centerPosition = patrolCenter != null ? patrolCenter.position : transform.position;

            if (movementMode == MovementMode._3D)
            {
                rb = GetComponent<Rigidbody>();
                if (rb == null)
                    Debug.LogError("DemoFlyingPatrolController: No Rigidbody found for 3D mode.", this);
                else
                    rb.useGravity = false;
            }
            else
            {
                rb2D = GetComponent<Rigidbody2D>();
                if (rb2D == null)
                    Debug.LogError("DemoFlyingPatrolController: No Rigidbody2D found for 2D mode.", this);
                else
                    rb2D.gravityScale = 0f;
            }

            PickNextTarget();
            SetupAnimator();
        }

        void Update()
        {
            if (patrolCenter != null)
                centerPosition = patrolCenter.position;

            hoverTime += Time.deltaTime;

            if (isPausing)
            {
                pauseTimer -= Time.deltaTime;
                if (pauseTimer <= 0f)
                {
                    isPausing = false;
                    AdvanceWaypointIndex();
                    PickNextTarget();
                }

                StopMovement();
                SetAnimState(AnimState.Idle);
                return;
            }

            MoveTowardsTarget();
            CheckArrival();
            UpdateAnimatorSpeed();
        }

        // ── Movement ──────────────────────────────────────────────────────────────

        void MoveTowardsTarget()
        {
            Vector3 direction = currentTarget - transform.position;
            float hoverOffset = Mathf.Sin(hoverTime * hoverFrequency * Mathf.PI * 2f) * hoverAmplitude;

            if (movementMode == MovementMode._2D)
            {
                if (rb2D == null) return;
                Vector2 velocity = direction.normalized * moveSpeed;
                velocity.y += hoverOffset;
                rb2D.linearVelocity = velocity;
                if (flipDirectionWithMovement)
                    FlipScale2D(direction.x);
            }
            else
            {
                if (rb == null) return;
                Vector3 velocity = direction.normalized * moveSpeed;
                velocity.y += hoverOffset;
                rb.linearVelocity = velocity;

                if (rotateDirectionWithMovement)
                {
                    Vector3 flatDir = new Vector3(direction.x, 0f, direction.z);
                    if (flatDir.sqrMagnitude > 0.01f)
                    {
                        Quaternion targetRot = Quaternion.LookRotation(flatDir);
                        rb.rotation = Quaternion.Slerp(rb.rotation, targetRot, Time.deltaTime * 8f);
                    }
                }
            }

            SetAnimState(AnimState.Fly);
        }

        void CheckArrival()
        {
            float dist = movementMode == MovementMode._2D
                ? Vector2.Distance(transform.position, currentTarget)
                : Vector3.Distance(transform.position, currentTarget);

            if (dist > arrivalThreshold) return;

            if (pauseDuration > 0f)
            {
                isPausing  = true;
                pauseTimer = pauseDuration;
                // AdvanceWaypointIndex is called after the pause ends (see Update).
            }
            else
            {
                AdvanceWaypointIndex();
                PickNextTarget();
            }
        }

        void StopMovement()
        {
            if (movementMode == MovementMode._2D && rb2D != null)
                rb2D.linearVelocity = Vector2.zero;
            else if (movementMode == MovementMode._3D && rb != null)
                rb.linearVelocity = Vector3.zero;
        }

        // ── Target selection ──────────────────────────────────────────────────────

        /// <summary>Sets currentTarget based on the active patrol mode and current waypoint index.</summary>
        void PickNextTarget()
        {
            if (patrolMode == PatrolMode.Waypoint)
            {
                if (waypoints == null || waypoints.Count == 0)
                {
                    // Fallback to a stationary hover if no waypoints are defined.
                    currentTarget = transform.position;
                    return;
                }

                waypointIndex = Mathf.Clamp(waypointIndex, 0, waypoints.Count - 1);
                currentTarget = waypoints[waypointIndex];
            }
            else
            {
                PickRandomTarget();
            }
        }

        /// <summary>Advances waypointIndex according to the selected loop mode (Random mode is a no-op).</summary>
        void AdvanceWaypointIndex()
        {
            if (patrolMode == PatrolMode.Random || waypoints == null || waypoints.Count <= 1)
                return;

            if (waypointLoop == WaypointLoop.Loop)
            {
                waypointIndex = (waypointIndex + 1) % waypoints.Count;
            }
            else // PingPong
            {
                waypointIndex += pingPongDirection;
                if (waypointIndex >= waypoints.Count)
                {
                    waypointIndex    = waypoints.Count - 2;
                    pingPongDirection = -1;
                }
                else if (waypointIndex < 0)
                {
                    waypointIndex    = 1;
                    pingPongDirection = 1;
                }
            }
        }

        void PickRandomTarget()
        {
            Vector2 randomCircle = Random.insideUnitCircle * patrolRadius;

            if (movementMode == MovementMode._2D)
            {
                currentTarget = centerPosition + new Vector3(randomCircle.x, randomCircle.y, 0f);
            }
            else
            {
                float vert = Random.Range(-patrolRadius * 0.3f, patrolRadius * 0.3f);
                currentTarget = centerPosition + new Vector3(randomCircle.x, vert, randomCircle.y);
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        void FlipScale2D(float directionX)
        {
            if (directionX == 0f) return;
            float xScale = Mathf.Abs(originalScale.x);
            transform.localScale = new Vector3(directionX > 0f ? xScale : -xScale, originalScale.y, originalScale.z);
        }

        // ── Animation ─────────────────────────────────────────────────────────────

        void SetupAnimator()
        {
            if (animator == null) return;

            RuntimeAnimatorController baseController = BuildBaseController();
            if (baseController == null) return;

            overrideController = new AnimatorOverrideController(baseController);
            ApplyClipOverrides();
            animator.runtimeAnimatorController = overrideController;
            hasAnimator = true;
        }

        void ApplyClipOverrides()
        {
            if (overrideController == null) return;

            var overrides = new List<KeyValuePair<AnimationClip, AnimationClip>>();
            overrideController.GetOverrides(overrides);

            for (int i = 0; i < overrides.Count; i++)
            {
                string clipName = overrides[i].Key?.name;
                if (clipName == IdleStateName && idleClip != null)
                    overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, idleClip);
                else if (clipName == FlyStateName && flyClip != null)
                    overrides[i] = new KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, flyClip);
            }

            overrideController.ApplyOverrides(overrides);
        }

        void SetAnimState(AnimState target)
        {
            if (!hasAnimator) return;
            if (target == currentAnimState) return;
            currentAnimState = target;
            int hash = target == AnimState.Fly ? FlyStateHash : IdleStateHash;
            animator.Play(hash, 0);
        }

        void UpdateAnimatorSpeed()
        {
            if (hasAnimator)
                animator.speed = animationSpeed;
        }

        RuntimeAnimatorController BuildBaseController()
        {
#if UNITY_EDITOR
            return BuildEditorController();
#else
            if (animator != null && animator.runtimeAnimatorController != null)
                return animator.runtimeAnimatorController;
            Debug.LogError("DemoFlyingPatrolController: No Animator Controller assigned.");
            return null;
#endif
        }

#if UNITY_EDITOR
        UnityEditor.Animations.AnimatorController BuildEditorController()
        {
            var controller = new UnityEditor.Animations.AnimatorController();
            controller.name = "DemoFlyingPatrolAnimator_Runtime";
            controller.AddLayer("Base Layer");

            var sm = controller.layers[0].stateMachine;

            var idlePlaceholder = new AnimationClip { name = IdleStateName };
            var flyPlaceholder  = new AnimationClip { name = FlyStateName  };

            var idleState = sm.AddState(IdleStateName);
            var flyState  = sm.AddState(FlyStateName);

            idleState.motion = idlePlaceholder;
            flyState.motion  = flyPlaceholder;

            sm.defaultState = idleState;
            return controller;
        }
#endif

        // ── Gizmos ────────────────────────────────────────────────────────────────

        void OnDrawGizmos()
        {
            if (patrolMode == PatrolMode.Random)
                DrawRandomGizmos();
            else
                DrawWaypointGizmos();
        }

        void DrawRandomGizmos()
        {
            Vector3 center = patrolCenter != null
                ? patrolCenter.position
                : (Application.isPlaying ? centerPosition : transform.position);

            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.25f);
            if (movementMode == MovementMode._2D)
                DrawCircleGizmo(center, patrolRadius);
            else
                Gizmos.DrawWireSphere(center, patrolRadius);

            Gizmos.color = new Color(0.4f, 0.8f, 1f, 1f);
            Gizmos.DrawSphere(center, 0.1f);

            if (Application.isPlaying)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawSphere(currentTarget, 0.12f);
                Gizmos.DrawLine(transform.position, currentTarget);
            }
        }

        void DrawWaypointGizmos()
        {
            if (waypoints == null || waypoints.Count == 0) return;

            for (int i = 0; i < waypoints.Count; i++)
            {
                // Node
                bool isCurrent = Application.isPlaying && i == waypointIndex;
                Gizmos.color = isCurrent ? Color.yellow : new Color(0.4f, 1f, 0.6f, 1f);
                Gizmos.DrawSphere(waypoints[i], 0.15f);

                // Label index drawn via Handles in the custom editor; skip here for runtime gizmos.

                // Edge to next waypoint
                if (i < waypoints.Count - 1)
                {
                    Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.8f);
                    Gizmos.DrawLine(waypoints[i], waypoints[i + 1]);
                }
                else if (waypointLoop == WaypointLoop.Loop && waypoints.Count > 1)
                {
                    // Close the loop
                    Gizmos.color = new Color(0.4f, 1f, 0.6f, 0.35f);
                    Gizmos.DrawLine(waypoints[i], waypoints[0]);
                }
            }

            // Draw current target indicator at runtime
            if (Application.isPlaying)
            {
                Gizmos.color = Color.yellow;
                Gizmos.DrawLine(transform.position, currentTarget);
            }
        }

        static void DrawCircleGizmo(Vector3 center, float radius)
        {
            const int segments = 36;
            float angleStep = 360f / segments;
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * angleStep * Mathf.Deg2Rad;
                Vector3 next = center + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}

// ── Custom Inspector ──────────────────────────────────────────────────────────
#if UNITY_EDITOR
namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    using UnityEditor;

    [CustomEditor(typeof(DemoFlyingPatrolController))]
    public class DemoFlyingPatrolControllerEditor : Editor
    {
        // When true, the next left-click in the Scene view adds a waypoint.
        private bool isAddingWaypoints = false;

        private SerializedProperty movementModeProp;
        private SerializedProperty moveSpeedProp;
        private SerializedProperty arrivalThresholdProp;
        private SerializedProperty patrolModeProp;
        private SerializedProperty patrolCenterProp;
        private SerializedProperty patrolRadiusProp;
        private SerializedProperty waypointsProp;
        private SerializedProperty waypointLoopProp;
        private SerializedProperty hoverAmplitudeProp;
        private SerializedProperty hoverFrequencyProp;
        private SerializedProperty pauseDurationProp;
        private SerializedProperty animatorProp;
        private SerializedProperty idleClipProp;
        private SerializedProperty flyClipProp;
        private SerializedProperty animationSpeedProp;

        void OnEnable()
        {
            movementModeProp    = serializedObject.FindProperty("movementMode");
            moveSpeedProp       = serializedObject.FindProperty("moveSpeed");
            arrivalThresholdProp = serializedObject.FindProperty("arrivalThreshold");
            patrolModeProp      = serializedObject.FindProperty("patrolMode");
            patrolCenterProp    = serializedObject.FindProperty("patrolCenter");
            patrolRadiusProp    = serializedObject.FindProperty("patrolRadius");
            waypointsProp       = serializedObject.FindProperty("waypoints");
            waypointLoopProp    = serializedObject.FindProperty("waypointLoop");
            hoverAmplitudeProp  = serializedObject.FindProperty("hoverAmplitude");
            hoverFrequencyProp  = serializedObject.FindProperty("hoverFrequency");
            pauseDurationProp   = serializedObject.FindProperty("pauseDuration");
            animatorProp        = serializedObject.FindProperty("animator");
            idleClipProp        = serializedObject.FindProperty("idleClip");
            flyClipProp         = serializedObject.FindProperty("flyClip");
            animationSpeedProp  = serializedObject.FindProperty("animationSpeed");
        }

        void OnDisable()
        {
            // Always leave adding mode when the inspector loses focus.
            isAddingWaypoints = false;
        }

        public override void OnInspectorGUI()
        {
            serializedObject.Update();

            var ctrl = (DemoFlyingPatrolController)target;

            // ── Movement ──────────────────────────────────────────────────────
            EditorGUILayout.LabelField("Movement", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(movementModeProp);
            EditorGUILayout.PropertyField(moveSpeedProp);
            EditorGUILayout.PropertyField(arrivalThresholdProp);

            EditorGUILayout.Space(4);

            // ── Patrol Mode ───────────────────────────────────────────────────
            EditorGUILayout.LabelField("Patrol", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(patrolModeProp);

            bool isWaypoint = (DemoFlyingPatrolController.PatrolMode)patrolModeProp.enumValueIndex
                              == DemoFlyingPatrolController.PatrolMode.Waypoint;

            if (isWaypoint)
            {
                DrawWaypointSection(ctrl);
            }
            else
            {
                EditorGUILayout.PropertyField(patrolCenterProp);
                EditorGUILayout.PropertyField(patrolRadiusProp);
                // Make sure adding mode is off when switching back to Random.
                isAddingWaypoints = false;
            }

            EditorGUILayout.Space(4);

            // ── Hover ─────────────────────────────────────────────────────────
            EditorGUILayout.LabelField("Hover", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(hoverAmplitudeProp);
            EditorGUILayout.PropertyField(hoverFrequencyProp);

            EditorGUILayout.Space(4);

            // ── Pause ─────────────────────────────────────────────────────────
            EditorGUILayout.LabelField("Pause at Destinations", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(pauseDurationProp);

            EditorGUILayout.Space(4);

            // ── Animation ─────────────────────────────────────────────────────
            EditorGUILayout.LabelField("Animation", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(animatorProp);
            EditorGUILayout.PropertyField(idleClipProp);
            EditorGUILayout.PropertyField(flyClipProp);
            EditorGUILayout.PropertyField(animationSpeedProp);

            serializedObject.ApplyModifiedProperties();
        }

        void DrawWaypointSection(DemoFlyingPatrolController ctrl)
        {
            EditorGUILayout.PropertyField(waypointLoopProp, new GUIContent("Loop Mode"));
            EditorGUILayout.Space(4);

            // ── Add Waypoint button ───────────────────────────────────────────
            GUI.backgroundColor = isAddingWaypoints ? new Color(0.4f, 1f, 0.5f) : Color.white;
            if (GUILayout.Button(isAddingWaypoints ? "● Click in Scene to Add  (click here to stop)" : "Add Waypoint"))
            {
                isAddingWaypoints = !isAddingWaypoints;
                // Ensure scene-view receives OnSceneGUI events.
                if (isAddingWaypoints)
                    SceneView.RepaintAll();
            }
            GUI.backgroundColor = Color.white;

            if (isAddingWaypoints)
                EditorGUILayout.HelpBox("Left-click anywhere in the Scene view to place a waypoint. Press Escape or click the button again to stop.", MessageType.Info);

            EditorGUILayout.Space(4);

            // ── Waypoint list ─────────────────────────────────────────────────
            int count = waypointsProp.arraySize;
            EditorGUILayout.LabelField($"Waypoints ({count})", EditorStyles.boldLabel);

            for (int i = 0; i < count; i++)
            {
                SerializedProperty elem = waypointsProp.GetArrayElementAtIndex(i);

                EditorGUILayout.BeginHorizontal();

                EditorGUILayout.LabelField($"  {i}", GUILayout.Width(24));
                EditorGUI.BeginChangeCheck();
                Vector3 newPos = EditorGUILayout.Vector3Field(GUIContent.none, elem.vector3Value);
                if (EditorGUI.EndChangeCheck())
                    elem.vector3Value = newPos;

                // Move up
                GUI.enabled = i > 0;
                if (GUILayout.Button("▲", GUILayout.Width(24)))
                {
                    waypointsProp.MoveArrayElement(i, i - 1);
                    serializedObject.ApplyModifiedProperties();
                    break;
                }
                // Move down
                GUI.enabled = i < count - 1;
                if (GUILayout.Button("▼", GUILayout.Width(24)))
                {
                    waypointsProp.MoveArrayElement(i, i + 1);
                    serializedObject.ApplyModifiedProperties();
                    break;
                }
                GUI.enabled = true;

                // Delete
                GUI.backgroundColor = new Color(1f, 0.4f, 0.4f);
                if (GUILayout.Button("✕", GUILayout.Width(24)))
                {
                    waypointsProp.DeleteArrayElementAtIndex(i);
                    serializedObject.ApplyModifiedProperties();
                    break;
                }
                GUI.backgroundColor = Color.white;

                EditorGUILayout.EndHorizontal();
            }

            if (count == 0)
                EditorGUILayout.HelpBox("No waypoints yet. Click \"Add Waypoint\" then click in the Scene view.", MessageType.None);

            // Clear All
            if (count > 0)
            {
                EditorGUILayout.Space(2);
                GUI.backgroundColor = new Color(1f, 0.6f, 0.3f);
                if (GUILayout.Button("Clear All Waypoints"))
                {
                    waypointsProp.ClearArray();
                    serializedObject.ApplyModifiedProperties();
                }
                GUI.backgroundColor = Color.white;
            }
        }

        void OnSceneGUI()
        {
            var ctrl = (DemoFlyingPatrolController)target;

            // ── Always draw draggable handles for existing waypoints ───────────
            // These must be registered BEFORE AddDefaultControl so they keep
            // input priority even while "Add Waypoint" mode is active.
            if (ctrl.waypoints != null)
            {
                Handles.color = new Color(0.4f, 1f, 0.6f, 1f);
                for (int i = 0; i < ctrl.waypoints.Count; i++)
                {
                    Vector3 wp = ctrl.waypoints[i];

                    float handleSize = HandleUtility.GetHandleSize(wp) * 0.12f;

                    EditorGUI.BeginChangeCheck();
                    Vector3 moved = Handles.FreeMoveHandle(wp, handleSize, Vector3.zero, Handles.SphereHandleCap);
                    if (EditorGUI.EndChangeCheck())
                    {
                        Undo.RecordObject(ctrl, "Move Waypoint");
                        ctrl.waypoints[i] = moved;
                        EditorUtility.SetDirty(ctrl);
                    }

                    Handles.Label(wp + Vector3.up * handleSize * 2f, i.ToString(), EditorStyles.boldLabel);
                }
            }

            if (!isAddingWaypoints) return;

            Event e = Event.current;

            // Escape cancels adding mode.
            if (e.type == EventType.KeyDown && e.keyCode == KeyCode.Escape)
            {
                isAddingWaypoints = false;
                e.Use();
                Repaint();
                return;
            }

            // Take over default control so clicks don't deselect the object.
            // Called AFTER FreeMoveHandle so existing handles still get priority.
            int controlId = GUIUtility.GetControlID(FocusType.Passive);
            HandleUtility.AddDefaultControl(controlId);

            if (e.type == EventType.MouseDown && e.button == 0)
            {
                Vector3 worldPos = RaycastToPlane(e.mousePosition, ctrl);

                Undo.RecordObject(ctrl, "Add Waypoint");
                ctrl.waypoints.Add(worldPos);
                EditorUtility.SetDirty(ctrl);
                serializedObject.Update();

                e.Use();
                Repaint();
                SceneView.RepaintAll();
            }

            SceneView.RepaintAll();
        }

        /// <summary>
        /// Converts a Scene-view GUI mouse position to a world position by raycasting
        /// against the character's reference plane. Uses HandleUtility.GUIPointToWorldRay
        /// so the Scene view toolbar offset and DPI scaling are handled correctly.
        /// </summary>
        static Vector3 RaycastToPlane(Vector2 guiMousePos, DemoFlyingPatrolController ctrl)
        {
            // GUIPointToWorldRay already accounts for the Scene view toolbar and Retina scaling.
            Ray ray = HandleUtility.GUIPointToWorldRay(guiMousePos);

            if (ctrl.movementMode == DemoFlyingPatrolController.MovementMode._2D)
            {
                // XY plane at the object's Z depth.
                float targetZ = ctrl.transform.position.z;
                Plane plane = new Plane(Vector3.forward, new Vector3(0f, 0f, targetZ));
                if (plane.Raycast(ray, out float enter))
                    return ray.GetPoint(enter);
            }
            else
            {
                // XZ plane at the object's Y height.
                float targetY = ctrl.transform.position.y;
                Plane plane = new Plane(Vector3.up, new Vector3(0f, targetY, 0f));
                if (plane.Raycast(ray, out float enter))
                    return ray.GetPoint(enter);
            }

            return ctrl.transform.position;
        }
    }
}
#endif
