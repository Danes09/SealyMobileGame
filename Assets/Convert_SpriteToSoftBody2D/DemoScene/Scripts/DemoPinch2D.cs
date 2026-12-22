using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Pinch / grab demo — no soft-body-specific API required.
    ///
    /// PINCH MODE
    /// Attaches TargetJoint2D springs to every Rigidbody2D node within a grab
    /// radius and pulls them toward the cursor, deforming the spring network
    /// locally.  Releasing the mouse removes all joints and the body springs back.
    /// An optional spread gesture (secondary mouse button) pushes grabbed nodes
    /// outward.  An optional pre-pinch implosion impulse draws nodes in visibly
    /// before the joints lock.
    ///
    /// MOVE BODY MODE
    /// A small pick-circle detects the first eligible soft-point node under the
    /// cursor (queried on the soft-point layer via affectedLayers).  While the
    /// mouse button is held, that node's Rigidbody2D.MovePosition() is called
    /// every FixedUpdate to follow the cursor.  Because only that one node is
    /// driven, the rest of the soft body's spring network must stretch to keep up,
    /// producing natural deformation.  On release the driven node is freed and the
    /// spring network immediately pulls everything back.
    ///
    /// Optional requireRigidbody2D / requireCollider filters let you further
    /// restrict which nodes are eligible (e.g. only dynamic non-trigger bodies).
    ///
    /// No SpriteSoftBody2D reference is ever needed — all interaction is through
    /// standard Unity physics (Rigidbody2D, Collider2D, and joints).
    /// </summary>
    public class DemoPinch2D : MonoBehaviour
    {
        // ── Grab Mode ─────────────────────────────────────────────────────────────

        /// <summary>Controls the interaction style when the grab button is pressed.</summary>
        public enum GrabMode
        {
            /// <summary>
            /// Attaches spring joints to nodes inside the grab radius, creating a
            /// localised deformation pinch effect.
            /// </summary>
            Pinch,

            /// <summary>
            /// Picks the object under the cursor and moves its root Transform
            /// directly with the mouse, like dragging in the Unity Scene View.
            /// Releasing lets the soft body's internal springs restore the shape.
            /// </summary>
            MoveBody
        }

        /// <summary>Which pointer button triggers the grab / spread actions.</summary>
        public enum PointerButton
        {
            Left = 0,
            Right = 1,
            Middle = 2
        }

        [Header("Grab Mode")]
        [Tooltip("Pinch — spring-joint deformation within the grab radius.\n" +
                 "MoveBody — moves the picked object's root Transform with the mouse pointer.")]
        public GrabMode grabMode = GrabMode.Pinch;

        // ── Move Body ─────────────────────────────────────────────────────────────

        [Header("Move Body")]
        [Tooltip("World-space radius of the pick circle used to find a soft-point node to move. " +
                 "Keep small so only the intended node is selected. " +
                 "Set affectedLayers to your soft-point layer for precise picking.")]
        public float pickRadius = 0.3f;

        [Tooltip("When enabled, only nodes that have a Rigidbody2D directly attached are eligible. " +
                 "Useful for excluding static trigger colliders.")]
        public bool requireRigidbody2D = false;

        [Tooltip("When enabled, only nodes that have a Collider2D directly attached are eligible. " +
                 "Soft-point nodes always satisfy this, so use it to exclude bare Rigidbody2D objects.")]
        public bool requireCollider = false;

        [Tooltip("When enabled, every soft-point node within pickRadius is moved together with the cursor. " +
                 "When disabled, only the single closest node under the cursor is picked.")]
        public bool moveAllInRadius = false;

        // ── Input ─────────────────────────────────────────────────────────────────

        [Header("Input")]
        [Tooltip("Mouse button used to grab. Choose Left, Right, or Middle.")]
        public PointerButton grabButton = PointerButton.Left;

        [Tooltip("Mouse button held to spread grabbed nodes outward from the grab centre. " +
                 "Pinch mode only. Choose Left, Right, or Middle.")]
        public PointerButton spreadButton = PointerButton.Right;

        // ── Grab (Pinch mode) ─────────────────────────────────────────────────────

        [Header("Grab")]
        [Tooltip("World-space radius of the pinch brush. Nodes inside this circle at the " +
                 "moment of press receive a TargetJoint2D. Pinch mode only.")]
        public float grabRadius = 0.6f;

        [Tooltip("Layer mask applied to all overlap queries.")]
        public LayerMask affectedLayers = ~0;

        // ── Grip Spring (Pinch mode) ───────────────────────────────────────────────

        [Header("Grip Spring")]
        [Tooltip("Spring frequency of the TargetJoint2D on each grabbed node. " +
                 "Higher = stiffer grip, more precise tracking, less elastic.")]
        public float gripFrequency = 12f;

        [Tooltip("Damping ratio of the grip spring. 1 = critically damped (no oscillation).")]
        [Range(0f, 1f)]
        public float gripDamping = 0.85f;

        [Tooltip("Maximum force the grip joint may exert per node.")]
        public float maxGripForce = 1000f;

        // ── Pre-Pinch Implosion ───────────────────────────────────────────────────

        [Header("Pre-Pinch Implosion")]
        [Tooltip("Fires an inward impulse at grab start to visibly draw nodes toward the " +
                 "cursor before the grip joints lock in. Works in both modes.")]
        public bool enablePrePinchImplosion = false;

        [Tooltip("World-space radius for the implosion query. Can exceed grabRadius to " +
                 "sweep in nodes from further out.")]
        public float implosionRadius = 1.2f;

        [Tooltip("Strength of the inward impulse.")]
        public float implosionForce = 12f;

        [Tooltip("When enabled, impulse is strongest at the edge of the implosion radius " +
                 "and fades to zero at the cursor, preventing nodes from overshooting.")]
        public bool implosionFalloff = true;

        [Tooltip("Seconds to wait after the implosion fires before attaching grip joints. " +
                 "Pinch mode only. 0 = attach in the same frame.")]
        [Range(0f, 0.5f)]
        public float attractDelay = 0.08f;

        // ── Spread (Pinch mode) ───────────────────────────────────────────────────

        [Header("Spread")]
        [Tooltip("How fast grabbed nodes' targets are pushed outward per second " +
                 "while the spread button is held. Pinch mode only.")]
        public float spreadSpeed = 2f;

        [Tooltip("Maximum outward spread distance per node from the grab centre.")]
        public float maxSpreadDistance = 2f;

        // ── Camera ────────────────────────────────────────────────────────────────

        [Header("Camera")]
        [Tooltip("Camera used to project mouse position to world space. Defaults to Camera.main.")]
        public Camera targetCamera;

        // ── Particle Effect ───────────────────────────────────────────────────────

        [Header("Particle Effect")]
        [Tooltip("Optional particle system played at the cursor while grabbing.")]
        public ParticleSystem grabParticle;

        // ── Audio ─────────────────────────────────────────────────────────────────

        [Header("Audio")]
        public AudioSource audioSource;

        [Tooltip("Short sound played when a grab begins.")]
        public AudioClip grabSound;

        [Tooltip("Short sound played when the grab is released.")]
        public AudioClip releaseSound;

        // ── Gizmo ─────────────────────────────────────────────────────────────────

        [Header("Gizmo")]
        public bool showGizmo = true;
        public Color grabGizmoColor   = new Color(0.4f, 0.8f, 1f,  0.35f);
        public Color moveGizmoColor   = new Color(0.3f, 1f,  0.4f, 0.35f);
        public Color spreadGizmoColor = new Color(1f,   0.5f, 0.1f, 0.35f);

        // ── Private — shared ──────────────────────────────────────────────────────

        // World-space cursor at grab start. Used by Pinch drag and gizmo.
        private Vector2 grabOrigin;

        // Reusable buffer — avoids per-frame allocation for overlap queries.
        private readonly Collider2D[] overlapBuffer = new Collider2D[64];

        private bool isGrabbing;
        private bool wasParticlePlaying;

        /// <summary>True while a grab or move-body gesture is active.</summary>
        public bool IsGrabbing => isGrabbing;

        private const float MinRadius = 0.01f;

        // ── Private — Pinch mode ──────────────────────────────────────────────────

        private readonly struct GrabbedNode
        {
            public readonly Rigidbody2D   Body;
            public readonly TargetJoint2D Joint;
            public readonly Vector2       LocalOffset; // rb.position - cursor at grab time

            public GrabbedNode(Rigidbody2D body, TargetJoint2D joint, Vector2 localOffset)
            {
                Body        = body;
                Joint       = joint;
                LocalOffset = localOffset;
            }
        }

        private readonly List<GrabbedNode> grabbedNodes = new List<GrabbedNode>();
        private float currentSpread;
        // True while the attractDelay coroutine is in flight.
        private bool isAttractPending;

        // ── Private — MoveBody mode ───────────────────────────────────────────────

        private readonly struct MovedNode
        {
            public readonly Rigidbody2D Body;
            public readonly Vector2     Offset; // body.position - cursor at pick time

            public MovedNode(Rigidbody2D body, Vector2 offset)
            {
                Body   = body;
                Offset = offset;
            }
        }

        private readonly List<MovedNode> movedNodes = new List<MovedNode>();

        // ─────────────────────────────────────────────────────────────────────────

        private void Start()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            if (grabParticle != null)
                grabParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            if (Mouse.current == null && Touchscreen.current == null) return;

            bool pressedThisFrame = GetButton(grabButton, pressed: true);
            bool heldThisFrame    = GetButton(grabButton, pressed: false);
            bool spreadHeld       = GetButton(spreadButton, pressed: false);

            Vector2 cursorWorld = GetCursorWorldPosition();

            // ── Start ────────────────────────────────────────────────────────────
            if (pressedThisFrame && !isGrabbing && !isAttractPending)
                StartGrab(cursorWorld);

            // ── Update ───────────────────────────────────────────────────────────
            if (isGrabbing)
            {
                if (heldThisFrame)
                {
                    if (grabMode == GrabMode.MoveBody)
                        UpdateMoveBody(cursorWorld);
                    else if (spreadHeld)
                        UpdateSpread();
                    else
                        UpdatePinchDrag(cursorWorld);
                }
                else
                {
                    ReleaseGrab();
                }
            }

            UpdateParticle(cursorWorld);
        }

        // ── Grab lifecycle ────────────────────────────────────────────────────────

        /// <summary>Entry point — routes to the appropriate start method for the current mode.</summary>
        private void StartGrab(Vector2 cursorWorld)
        {
            grabOrigin    = cursorWorld;
            currentSpread = 0f;

            if (grabMode == GrabMode.MoveBody)
            {
                // Implosion can still fire in MoveBody mode for visual flair.
                if (enablePrePinchImplosion)
                    FireImplosion(cursorWorld);

                StartMoveBody(cursorWorld);
            }
            else
            {
                // Pinch mode — optionally delay joint attachment after implosion.
                if (enablePrePinchImplosion)
                {
                    FireImplosion(cursorWorld);

                    if (attractDelay > 0f)
                        StartCoroutine(AttachPinchJointsAfterDelay(cursorWorld, attractDelay));
                    else
                        AttachPinchJoints(cursorWorld);
                }
                else
                {
                    AttachPinchJoints(cursorWorld);
                }
            }
        }

        // ── MoveBody ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Picks soft-point nodes within pickRadius and records each one's
        /// Rigidbody2D as a drive target.  When moveAllInRadius is false only the
        /// first eligible hit is recorded; otherwise every eligible node in the
        /// circle is collected.  No joints are created — nodes are repositioned
        /// directly via MovePosition() each physics step.
        /// </summary>
        private void StartMoveBody(Vector2 cursorWorld)
        {
            int hitCount = Physics2D.OverlapCircleNonAlloc(
                cursorWorld, Mathf.Max(pickRadius, MinRadius),
                overlapBuffer, affectedLayers);

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = overlapBuffer[i];

                // ── Optional filters ─────────────────────────────────────────────
                Rigidbody2D rb = col.attachedRigidbody;
                if (requireRigidbody2D && rb == null) continue;
                if (requireCollider && col.gameObject.GetComponent<Collider2D>() == null) continue;
                if (rb == null || rb.isKinematic) continue;

                movedNodes.Add(new MovedNode(rb, rb.position - cursorWorld));

                if (!moveAllInRadius) break; // single-pick — stop after first hit.
            }

            if (movedNodes.Count > 0)
            {
                isGrabbing = true;
                PlayOneShot(grabSound);
            }
        }

        /// <summary>
        /// Drives all picked soft-point nodes' Rigidbody2Ds to follow the cursor
        /// via MovePosition, preserving each node's original offset from the cursor.
        /// </summary>
        private void UpdateMoveBody(Vector2 cursorWorld)
        {
            if (movedNodes.Count == 0) { ReleaseGrab(); return; }

            foreach (MovedNode node in movedNodes)
            {
                if (node.Body == null) continue;
                node.Body.MovePosition(cursorWorld + node.Offset);
            }
        }

        // ── Pinch ─────────────────────────────────────────────────────────────────

        /// <summary>
        /// Finds all Rigidbody2Ds within grabRadius and attaches a TargetJoint2D
        /// to each one, targeting the cursor position with the node's local offset.
        /// </summary>
        private void AttachPinchJoints(Vector2 cursorWorld)
        {
            int hitCount = Physics2D.OverlapCircleNonAlloc(
                cursorWorld, Mathf.Max(grabRadius, MinRadius),
                overlapBuffer, affectedLayers);

            for (int i = 0; i < hitCount; i++)
            {
                Rigidbody2D rb = overlapBuffer[i].attachedRigidbody;
                if (rb == null || rb.isKinematic) continue;

                // Guard against duplicate joints on the same body.
                bool alreadyGrabbed = false;
                foreach (GrabbedNode n in grabbedNodes)
                    if (n.Body == rb) { alreadyGrabbed = true; break; }
                if (alreadyGrabbed) continue;

                Vector2 localOffset = rb.position - cursorWorld;

                TargetJoint2D joint = rb.gameObject.AddComponent<TargetJoint2D>();
                joint.target              = cursorWorld + localOffset;
                joint.frequency           = gripFrequency;
                joint.dampingRatio        = gripDamping;
                joint.maxForce            = maxGripForce;
                joint.autoConfigureTarget = false;

                grabbedNodes.Add(new GrabbedNode(rb, joint, localOffset));
            }

            if (grabbedNodes.Count > 0)
            {
                isGrabbing = true;
                PlayOneShot(grabSound);
            }
        }

        /// <summary>
        /// Waits for attractDelay seconds then attaches pinch joints, provided the
        /// grab button is still held. Cancelled automatically in OnDisable.
        /// </summary>
        private IEnumerator AttachPinchJointsAfterDelay(Vector2 cursorWorld, float delay)
        {
            isAttractPending = true;
            yield return new WaitForSeconds(delay);
            isAttractPending = false;

            if (!GetButton(grabButton, pressed: false)) yield break;

            AttachPinchJoints(cursorWorld);
        }

        /// <summary>
        /// Moves each pinch joint's target to the current cursor position, maintaining
        /// each node's original offset so the whole grabbed region translates together.
        /// </summary>
        private void UpdatePinchDrag(Vector2 cursorWorld)
        {
            Vector2 drag = cursorWorld - grabOrigin;

            foreach (GrabbedNode node in grabbedNodes)
            {
                if (node.Joint == null) continue;
                node.Joint.target = grabOrigin + drag + node.LocalOffset;
            }
        }

        /// <summary>
        /// Pushes each pinch joint's target outward from the grab centre,
        /// growing while the spread button is held.
        /// </summary>
        private void UpdateSpread()
        {
            currentSpread = Mathf.Min(currentSpread + spreadSpeed * Time.deltaTime, maxSpreadDistance);

            foreach (GrabbedNode node in grabbedNodes)
            {
                if (node.Joint == null) continue;

                Vector2 radial = node.LocalOffset.sqrMagnitude > 0.0001f
                    ? node.LocalOffset.normalized
                    : Vector2.up;

                node.Joint.target = grabOrigin + node.LocalOffset + radial * currentSpread;
            }
        }

        // ── Implosion ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Fires an inward impulse toward the cursor on every Rigidbody2D found
        /// within implosionRadius.  Falloff makes nodes near the centre receive a
        /// weaker push so they don't overshoot.
        /// </summary>
        private void FireImplosion(Vector2 cursorWorld)
        {
            float radius = Mathf.Max(implosionRadius, MinRadius);

            int hitCount = Physics2D.OverlapCircleNonAlloc(
                cursorWorld, radius, overlapBuffer, affectedLayers);

            for (int i = 0; i < hitCount; i++)
            {
                Rigidbody2D rb = overlapBuffer[i].attachedRigidbody;
                if (rb == null || rb.isKinematic) continue;

                Vector2 toCenter = cursorWorld - rb.position;
                float   distance = toCenter.magnitude;
                if (distance < 0.001f) continue;

                float strength = implosionForce;
                if (implosionFalloff && radius > 0f)
                {
                    float t = Mathf.Clamp01(distance / radius);
                    strength = Mathf.Lerp(0f, implosionForce, t);
                }

                rb.AddForce(toCenter.normalized * strength, ForceMode2D.Impulse);
            }
        }

        // ── Release ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Releases the current grab.  For Pinch mode, destroys all TargetJoint2Ds.
        /// For MoveBody mode, simply clears the reference — the root stops moving
        /// and the spring network restores the soft body shape naturally.
        /// </summary>
        private void ReleaseGrab()
        {
            // Pinch — destroy joints so the body's own springs restore shape.
            foreach (GrabbedNode node in grabbedNodes)
            {
                if (node.Joint != null)
                    Destroy(node.Joint);
            }
            grabbedNodes.Clear();
            currentSpread = 0f;

            // MoveBody — clear node list; the spring network takes over.
            movedNodes.Clear();

            isGrabbing = false;

            PlayOneShot(releaseSound);
        }

        /// <summary>
        /// Externally interrupts an active grab — destroys all grip joints and clears
        /// any driven nodes so the soft body's own springs can immediately restore shape.
        /// Call this before applying an external impulse (e.g. MouseDirectionalLaunch2D
        /// auto-fire) so the grip joints don't resist the launch force.
        /// </summary>
        public void ForceRelease() => ReleaseGrab();

        // ── Particle ──────────────────────────────────────────────────────────────

        private void UpdateParticle(Vector2 cursorWorld)
        {
            if (grabParticle == null) return;

            grabParticle.transform.position = new Vector3(
                cursorWorld.x, cursorWorld.y,
                grabParticle.transform.position.z);

            bool shouldPlay = isGrabbing;

            if (shouldPlay && !wasParticlePlaying)
                grabParticle.Play(true);
            else if (!shouldPlay && wasParticlePlaying)
                grabParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);

            wasParticlePlaying = shouldPlay;
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Projects the mouse/touch screen position to world space at the Z depth of this
        /// GameObject's transform, handling both orthographic and perspective cameras.
        /// On touch devices the first active touch finger is used; mouse is the fallback.
        /// </summary>
        private Vector2 GetCursorWorldPosition()
        {
            if (targetCamera == null) return Vector2.zero;

            Vector2 screenPos = GetPointerScreenPosition();
            float depth = Vector3.Dot(
                transform.position - targetCamera.transform.position,
                targetCamera.transform.forward);

            Vector3 world = targetCamera.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, depth));

            return new Vector2(world.x, world.y);
        }

        /// <summary>
        /// Returns the current pointer screen position.
        /// Touch finger 0 is read for all non-canceled phases, including Ended — this is
        /// critical on mobile: the release frame has phase=Ended but isInProgress=false,
        /// so reading only while isInProgress would return Vector2.zero and corrupt the
        /// grab position on release. Mouse is used as a fallback for desktop / PC web.
        /// </summary>
        private Vector2 GetPointerScreenPosition()
        {
            if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
            {
                var touch = Touchscreen.current.touches[0];
                var phase = touch.phase.ReadValue();
                // Accept any phase except None and Canceled so the lift-frame position is valid.
                if (phase != UnityEngine.InputSystem.TouchPhase.None &&
                    phase != UnityEngine.InputSystem.TouchPhase.Canceled)
                    return touch.position.ReadValue();
            }

            return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        }

        /// <summary>
        /// Returns whether the given pointer button is pressed or held.
        /// Mouse is checked first so that PC web browsers that register a touch device
        /// (even without real touch hardware) never block the mouse path. Touch is a true
        /// fallback, evaluated only when the mouse reports nothing.
        /// </summary>
        /// <param name="pressed">True = wasPressedThisFrame, false = isPressed.</param>
        private bool GetButton(PointerButton button, bool pressed)
        {
            // ── Mouse first (desktop, PC web, browser touch-emulation via mouse) ──────
            if (Mouse.current != null)
            {
                bool mouseResult = button switch
                {
                    PointerButton.Left => pressed ? Mouse.current.leftButton.wasPressedThisFrame : Mouse.current.leftButton.isPressed,
                    PointerButton.Right => pressed ? Mouse.current.rightButton.wasPressedThisFrame : Mouse.current.rightButton.isPressed,
                    PointerButton.Middle => pressed ? Mouse.current.middleButton.wasPressedThisFrame : Mouse.current.middleButton.isPressed,
                    _ => false
                };
                if (mouseResult) return true;
            }

            // ── Touch fallback (real mobile hardware / mobile web) ────────────────────
            if (Touchscreen.current != null && Touchscreen.current.touches.Count > 0)
            {
                var touch = Touchscreen.current.touches[0];

                if (button == grabButton)
                    return pressed
                        ? touch.phase.ReadValue() == UnityEngine.InputSystem.TouchPhase.Began
                        : touch.isInProgress;

                // Spread button has no single-touch mapping.
                if (button == spreadButton) return false;
            }

            return false;
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (audioSource != null && clip != null)
                audioSource.PlayOneShot(clip);
        }

        // ── Cleanup ───────────────────────────────────────────────────────────────

        private void OnDisable()
        {
            StopAllCoroutines();
            isAttractPending = false;

            if (isGrabbing)
                ReleaseGrab();
        }

        // ── Gizmos ────────────────────────────────────────────────────────────────

        private void OnDrawGizmosSelected()
        {
            if (!showGizmo) return;

            bool spreading = isGrabbing
                             && grabMode == GrabMode.Pinch
                             && GetButton(spreadButton, pressed: false);

            Vector3 gizmoPos = isGrabbing
                ? new Vector3(grabOrigin.x, grabOrigin.y, transform.position.z)
                : transform.position;

            if (grabMode == GrabMode.MoveBody)
            {
                // Green pick circle.
                Gizmos.color = new Color(moveGizmoColor.r, moveGizmoColor.g, moveGizmoColor.b, 1f);
                DrawCircleGizmo(gizmoPos, pickRadius);
                Gizmos.color = moveGizmoColor;
                Gizmos.DrawSphere(gizmoPos, pickRadius);

                // If actively moving, draw a line from the grab origin to the
                // node's current position so the driven offset is visible.
                if (isGrabbing && movedNodes.Count > 0)
                {
                    Gizmos.color = new Color(moveGizmoColor.r, moveGizmoColor.g, moveGizmoColor.b, 1f);
                    foreach (MovedNode node in movedNodes)
                    {
                        if (node.Body == null) continue;
                        Gizmos.DrawLine(gizmoPos, (Vector3)node.Body.position);
                    }
                }
            }
            else
            {
                // Pinch mode — blue (or orange when spreading) grab circle.
                Color col = spreading ? spreadGizmoColor : grabGizmoColor;

                Gizmos.color = new Color(col.r, col.g, col.b, 1f);
                DrawCircleGizmo(gizmoPos, grabRadius);
                Gizmos.color = col;
                Gizmos.DrawSphere(gizmoPos, grabRadius);

                // Lines to each grabbed node's joint target.
                if (isGrabbing)
                {
                    Gizmos.color = new Color(col.r, col.g, col.b, 1f);
                    foreach (GrabbedNode node in grabbedNodes)
                    {
                        if (node.Joint == null || node.Body == null) continue;
                        Gizmos.DrawLine(
                            gizmoPos,
                            new Vector3(node.Joint.target.x, node.Joint.target.y, transform.position.z));
                    }
                }
            }

            // Implosion radius — yellow outer ring when enabled (both modes).
            if (enablePrePinchImplosion)
            {
                float innerR = grabMode == GrabMode.MoveBody ? pickRadius : grabRadius;
                if (implosionRadius > innerR)
                {
                    Color impCol = new Color(1f, 0.85f, 0.2f, 0.25f);
                    Gizmos.color = new Color(impCol.r, impCol.g, impCol.b, 1f);
                    DrawCircleGizmo(gizmoPos, implosionRadius);
                    Gizmos.color = impCol;
                    Gizmos.DrawSphere(gizmoPos, implosionRadius);
                }
            }
        }

        private static void DrawCircleGizmo(Vector3 center, float radius)
        {
            const int segments = 36;
            float step = 360f / segments * Mathf.Deg2Rad;
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float   angle = i * step;
                Vector3 next  = center + new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius, 0f);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
