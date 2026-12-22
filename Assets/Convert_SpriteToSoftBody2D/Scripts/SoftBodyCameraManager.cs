using System.Collections.Generic;
using UnityEngine;

namespace RoundBoxGames.SpriteSoftBody2D
{
    /// <summary>
    /// Central camera-bounds authority for all SpriteSoftBody2D instances in the scene.
    ///
    /// Place this on any GameObject (does NOT need to be the camera itself).
    /// Tracks one or more cameras and computes world-space active bounds each frame,
    /// expanded by a configurable padding so soft bodies stay awake slightly beyond
    /// the literal screen edge — preventing the race condition where a body sleeps
    /// while a physics object is still actively pressing against its ring points.
    ///
    /// SpriteSoftBody2D automatically consults this manager when it is present.
    /// Falls back to its own OnBecameVisible / distance checks when no manager exists.
    /// </summary>
    public class SoftBodyCameraManager : MonoBehaviour
    {
        // ── Singleton ─────────────────────────────────────────────────────────────
        public static SoftBodyCameraManager Instance { get; private set; }

        // ── Inspector ─────────────────────────────────────────────────────────────

        [Tooltip(
            "Cameras to track. Leave empty to automatically use all active cameras " +
            "returned by Camera.allCameras each frame.")]
        [SerializeField] private Camera[] trackedCameras = System.Array.Empty<Camera>();

        [Tooltip(
            "Extra world-unit padding added to each camera's view bounds in all four " +
            "screen directions.\n\n" +
            "Soft bodies within this expanded zone are treated as active even if they " +
            "have left the literal camera frustum. This prevents sleep being triggered " +
            "while a physics object is still pressing against the body's ring points " +
            "near a screen edge.\n\n" +
            "Rule of thumb: set to the diameter of the largest object that could be " +
            "interacting with a soft body at the screen edge (typically 2–6 world units).")]
        [SerializeField, Range(0f, 50f)] private float worldPadding = 4f;

        [Tooltip(
            "Draw camera bounds + padding as wire rectangles in the Scene view. " +
            "Green = padded active zone. Useful during testing to verify the padding size.")]
        [SerializeField] private bool showGizmos = true;

        // ── Runtime state ─────────────────────────────────────────────────────────

        /// <summary>World-space active bounds for each tracked camera, expanded by padding.</summary>
        private Bounds[] _activeBounds = System.Array.Empty<Bounds>();

        // ── Lifecycle ─────────────────────────────────────────────────────────────

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[SoftBodyCameraManager] More than one instance found in the scene. " +
                                 $"Destroying the duplicate on '{gameObject.name}'.");
                Destroy(this);
                return;
            }
            Instance = this;
            RebuildBounds();
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void LateUpdate() => RebuildBounds();

        // ── Public API ────────────────────────────────────────────────────────────

        /// <summary>World-unit padding applied to all camera view edges.</summary>
        public float WorldPadding => worldPadding;

        /// <summary>
        /// Returns true when <paramref name="worldPos"/> falls inside at least one camera's
        /// active bounds (screen view + <see cref="worldPadding"/>).
        /// </summary>
        /// <param name="worldPos">Centre position of the soft body in world space.</param>
        public bool IsWithinActiveBounds(Vector2 worldPos)
        {
            for (int i = 0; i < _activeBounds.Length; i++)
            {
                Bounds b = _activeBounds[i];
                if (b.Contains(new Vector3(worldPos.x, worldPos.y, b.center.z)))
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Returns the number of active cameras currently being tracked.
        /// </summary>
        public int TrackedCameraCount => _activeBounds.Length;

        // ── Internals ─────────────────────────────────────────────────────────────

        private void RebuildBounds()
        {
            Camera[] sources = (trackedCameras != null && trackedCameras.Length > 0)
                ? trackedCameras
                : Camera.allCameras;

            // Resize array only when camera count changes.
            if (_activeBounds.Length != sources.Length)
                _activeBounds = new Bounds[sources.Length];

            for (int i = 0; i < sources.Length; i++)
            {
                Camera cam = sources[i];
                if (cam == null || !cam.isActiveAndEnabled)
                {
                    _activeBounds[i] = default;
                    continue;
                }

                _activeBounds[i] = ComputePaddedBounds(cam);
            }
        }

        /// <summary>
        /// Computes world-space bounds for a camera's view frustum at z = 0 (2D plane),
        /// then expands them by <see cref="worldPadding"/> on every side.
        /// Works correctly for both orthographic and perspective cameras.
        /// </summary>
        private Bounds ComputePaddedBounds(Camera cam)
        {
            // Sample the four screen corners in world space at the z = 0 plane.
            // ViewportToWorldPoint uses the near clip plane depth by default; for 2D we
            // project to the world-z = 0 plane by measuring depth from the camera.
            float depth = Mathf.Abs(cam.transform.position.z);

            Vector3 bl = cam.ViewportToWorldPoint(new Vector3(0f, 0f, depth));
            Vector3 tr = cam.ViewportToWorldPoint(new Vector3(1f, 1f, depth));

            Bounds b = new Bounds();
            b.SetMinMax(
                new Vector3(Mathf.Min(bl.x, tr.x), Mathf.Min(bl.y, tr.y), -1000f),
                new Vector3(Mathf.Max(bl.x, tr.x), Mathf.Max(bl.y, tr.y),  1000f));

            b.Expand(worldPadding * 2f);
            return b;
        }

        // ── Gizmos ────────────────────────────────────────────────────────────────

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;

#if UNITY_EDITOR
            // Draw each camera's padded active zone as a green wire rectangle.
            if (!Application.isPlaying)
            {
                // Edit-mode preview: compute on the fly from current camera state.
                Camera[] sources = (trackedCameras != null && trackedCameras.Length > 0)
                    ? trackedCameras
                    : Camera.allCameras;

                foreach (Camera cam in sources)
                {
                    if (cam == null || !cam.isActiveAndEnabled) continue;
                    DrawBoundsGizmo(ComputePaddedBounds(cam));
                }
            }
            else
            {
                // Play-mode: draw cached bounds.
                foreach (Bounds b in _activeBounds)
                {
                    if (b.size == Vector3.zero) continue;
                    DrawBoundsGizmo(b);
                }
            }
#endif
        }

        private static void DrawBoundsGizmo(Bounds b)
        {
#if UNITY_EDITOR
            // Filled semi-transparent rectangle.
            UnityEditor.Handles.color = new Color(0.2f, 1f, 0.3f, 0.06f);
            UnityEditor.Handles.DrawAAConvexPolygon(
                new Vector3(b.min.x, b.min.y, 0f),
                new Vector3(b.max.x, b.min.y, 0f),
                new Vector3(b.max.x, b.max.y, 0f),
                new Vector3(b.min.x, b.max.y, 0f));
#endif

            // Wire outline.
            Gizmos.color = new Color(0.2f, 1f, 0.3f, 0.7f);
            Vector3 centre = new Vector3(b.center.x, b.center.y, 0f);
            Vector3 size   = new Vector3(b.size.x, b.size.y, 0f);
            Gizmos.DrawWireCube(centre, size);
        }
    }
}
