using UnityEngine;
using UnityEngine.UI;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Moves a target Transform between two world-space points (A and B) using a
    /// UI Scrollbar as the control. The scrollbar value (0–1) is mapped linearly to
    /// the position along the A→B segment. Interpolation can be either immediate
    /// (direct lerp) or smoothed (SmoothDamp). Works with both 2D and 3D transforms.
    /// </summary>
    public class DemoScrollbarMover : MonoBehaviour
    {
        // ── Target ────────────────────────────────────────────────────────────────

        [Header("Target")]
        [Tooltip("The Transform to move between Point A and Point B. " +
                 "Defaults to this GameObject's own transform if left empty.")]
        public Transform targetObject;

        // ── Points ────────────────────────────────────────────────────────────────

        [Header("Points")]
        [Tooltip("World-space position of Point A (scrollbar = 0).")]
        public Transform pointA;

        [Tooltip("World-space position of Point B (scrollbar = 1).")]
        public Transform pointB;

        // ── Scrollbar ─────────────────────────────────────────────────────────────

        [Header("Scrollbar")]
        [Tooltip("The UI Scrollbar whose value drives the position.")]
        public Scrollbar scrollbar;

        [Tooltip("When enabled the scrollbar value is read every frame instead of only " +
                 "via the onValueChanged event. Useful when the scrollbar is driven " +
                 "externally or animated.")]
        public bool pollEveryFrame = true;

        // ── Smoothing ─────────────────────────────────────────────────────────────

        [Header("Smoothing")]
        [Tooltip("When enabled the object glides toward the target position using SmoothDamp " +
                 "instead of snapping directly.")]
        public bool useSmoothing = false;

        [Tooltip("Approximate time in seconds to reach the target position. " +
                 "Only used when Use Smoothing is enabled.")]
        [Range(0.01f, 2f)]
        public float smoothTime = 0.15f;

        [Tooltip("Maximum speed cap applied by SmoothDamp. " +
                 "Only used when Use Smoothing is enabled.")]
        public float maxSpeed = 100f;

        // ── Axis Lock ─────────────────────────────────────────────────────────────

        [Header("Axis Lock")]
        [Tooltip("Lock X axis — the target keeps its own X position.")]
        public bool lockX = false;

        [Tooltip("Lock Y axis — the target keeps its own Y position.")]
        public bool lockY = false;

        [Tooltip("Lock Z axis — the target keeps its own Z position.")]
        public bool lockZ = false;

        // ── Gizmo ─────────────────────────────────────────────────────────────────

        [Header("Gizmo")]
        [Tooltip("Draw the A→B path in the Scene view.")]
        public bool showGizmo = true;

        [Tooltip("Colour of the path gizmo.")]
        public Color gizmoColor = new Color(0.2f, 1f, 0.4f, 0.8f);

        // ── Private ───────────────────────────────────────────────────────────────

        private float currentValue;
        private Vector3 smoothVelocity;

        // ─────────────────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (targetObject == null)
                targetObject = transform;
        }

        private void Start()
        {
            if (scrollbar == null)
            {
                Debug.LogWarning($"[DemoScrollbarMover] No Scrollbar assigned on '{gameObject.name}'.", this);
                return;
            }

            // Seed the current value so the object starts at the correct position.
            currentValue = scrollbar.value;
            ApplyPosition(currentValue, snap: true);

            if (!pollEveryFrame)
                scrollbar.onValueChanged.AddListener(OnScrollbarValueChanged);
        }

        private void OnDestroy()
        {
            if (scrollbar != null && !pollEveryFrame)
                scrollbar.onValueChanged.RemoveListener(OnScrollbarValueChanged);
        }

        private void Update()
        {
            if (scrollbar == null || targetObject == null || pointA == null || pointB == null)
                return;

            if (pollEveryFrame)
                currentValue = scrollbar.value;

            ApplyPosition(currentValue, snap: !useSmoothing);
        }

        // ── Scrollbar Listener ────────────────────────────────────────────────────

        /// <summary>
        /// Receives the scrollbar value when <see cref="pollEveryFrame"/> is disabled.
        /// </summary>
        private void OnScrollbarValueChanged(float value)
        {
            currentValue = value;
        }

        // ── Position Application ──────────────────────────────────────────────────

        /// <summary>
        /// Computes the world-space target position by lerping between Point A and Point B,
        /// applies axis locks, then either snaps or SmoothDamps to that position.
        /// </summary>
        private void ApplyPosition(float t, bool snap)
        {
            Vector3 desiredPosition = Vector3.Lerp(pointA.position, pointB.position, t);

            // Honour axis locks — keep the target's own value on locked axes.
            Vector3 current = targetObject.position;
            if (lockX) desiredPosition.x = current.x;
            if (lockY) desiredPosition.y = current.y;
            if (lockZ) desiredPosition.z = current.z;

            if (snap)
            {
                targetObject.position = desiredPosition;
            }
            else
            {
                targetObject.position = Vector3.SmoothDamp(
                    current,
                    desiredPosition,
                    ref smoothVelocity,
                    smoothTime,
                    maxSpeed,
                    Time.deltaTime
                );
            }
        }

        // ── Gizmos ────────────────────────────────────────────────────────────────

        private void OnDrawGizmosSelected()
        {
            if (!showGizmo || pointA == null || pointB == null)
                return;

            // Path line
            Gizmos.color = gizmoColor;
            Gizmos.DrawLine(pointA.position, pointB.position);

            // Endpoint markers
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
            Gizmos.DrawWireSphere(pointA.position, 0.15f);
            Gizmos.DrawWireSphere(pointB.position, 0.15f);

            // Current position marker along the path
            if (Application.isPlaying && targetObject != null)
            {
                Gizmos.color = Color.white;
                Gizmos.DrawLine(targetObject.position, pointA.position);
            }
        }
    }
}
