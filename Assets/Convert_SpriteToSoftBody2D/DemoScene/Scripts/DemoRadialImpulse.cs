using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Demo utility that fires a radial force at the mouse click position.
    /// Supports explosive (outward) or implosive (inward) direction, and three
    /// trigger modes: once per click (Impulse), held continuous (Continuous),
    /// or a repeating burst on a timer (Periodic).
    /// </summary>
    public class DemoRadialImpulse : MonoBehaviour
    {
        public enum MovementMode { _2D, _3D }

        /// <summary>Direction the force is applied relative to the epicentre.</summary>
        public enum ForceDirection
        {
            Explosive, // outward — objects are pushed away from the click point
            Implosive  // inward  — objects are pulled toward the click point
        }

        /// <summary>How the force trigger is activated over time.</summary>
        public enum TriggerMode
        {
            /// <summary>Single burst fired once per click / button press.</summary>
            Impulse,

            /// <summary>Continuous force applied every frame while the button is held.</summary>
            Continuous,

            /// <summary>Repeating burst fired at a fixed interval while the button is held.</summary>
            Periodic
        }

        // ── Mode ──────────────────────────────────────────────────────────────────

        [Header("Mode")]
        public MovementMode movementMode = MovementMode._2D;

        // ── Force Direction ───────────────────────────────────────────────────────

        [Header("Force Direction")]
        [Tooltip("Explosive pushes objects outward from the click point. " +
                 "Implosive pulls objects inward toward it.")]
        public ForceDirection forceDirection = ForceDirection.Explosive;

        // ── Trigger ───────────────────────────────────────────────────────────────

        [Header("Trigger")]
        [Tooltip("Impulse  — single burst per click.\n" +
                 "Continuous — force every frame while held.\n" +
                 "Periodic — repeating burst at a set interval while held.")]
        public TriggerMode triggerMode = TriggerMode.Impulse;

        [Tooltip("Seconds between bursts when triggerMode is Periodic.")]
        public float periodicInterval = 0.5f;

        [Tooltip("Enable mouse button input. Disable to call TriggerAt() from another script.")]
        public bool triggerOnMouseButton = true;

        [Tooltip("Mouse button used for triggering. 0 = left, 1 = right, 2 = middle.")]
        public int mouseButton = 0;

        // ── Force ─────────────────────────────────────────────────────────────────

        [Header("Force")]
        [Tooltip("Maximum force applied at the epicentre. For Continuous mode this is force per second (ForceMode.Force); " +
                 "for Impulse and Periodic it is an instant impulse (ForceMode.Impulse).")]
        public float impulseForce = 20f;

        [Tooltip("World-space radius within which objects are affected.")]
        public float blastRadius = 5f;

        [Tooltip("When enabled, force falls off linearly from the centre to the edge of the radius.")]
        public bool falloffByDistance = true;

        // ── Delay (Impulse mode only) ─────────────────────────────────────────────

        [Header("Delay")]
        [Tooltip("Optional delay in seconds before the force is applied. Only used in Impulse mode.")]
        public float impulseDelay = 0f;

        // ── Camera ────────────────────────────────────────────────────────────────

        [Header("Camera")]
        [Tooltip("Camera used to project the mouse position to world space. Defaults to Camera.main.")]
        public Camera targetCamera;

        // ── Visual Feedback ───────────────────────────────────────────────────────

        [Header("Visual Feedback")]
        [Tooltip("Optional particle system played at the impulse origin.")]
        public ParticleSystem impactEffect;

        [Tooltip("Draw a wire sphere gizmo in the Scene view to visualise the blast radius.")]
        public bool showGizmo = true;

        [Tooltip("Colour of the blast radius gizmo.")]
        public Color gizmoColor = new Color(1f, 0.4f, 0f, 0.35f);

        // ── Audio ─────────────────────────────────────────────────────────────────

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip impactSound;

        // ── Private ───────────────────────────────────────────────────────────────

        private Vector3 lastImpulseOrigin;
        private float periodicTimer;

        // ─────────────────────────────────────────────────────────────────────────

        private void Start()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;
        }

        private void Update()
        {
            if (!triggerOnMouseButton || Mouse.current == null)
                return;

            bool pressedThisFrame = GetButtonDown();
            bool heldThisFrame    = GetButtonHeld();

            if (!pressedThisFrame && !heldThisFrame)
            {
                // Reset periodic timer when button is released so the next press
                // fires immediately rather than waiting out the remaining interval.
                periodicTimer = 0f;
                return;
            }

            Vector3 worldPoint = ScreenToWorld(Mouse.current.position.ReadValue());

            switch (triggerMode)
            {
                case TriggerMode.Impulse:
                    if (pressedThisFrame)
                        TriggerAt(worldPoint);
                    break;

                case TriggerMode.Continuous:
                    if (heldThisFrame)
                        ApplyRadialForce(worldPoint, continuous: true);
                    break;

                case TriggerMode.Periodic:
                    if (heldThisFrame)
                    {
                        periodicTimer -= Time.deltaTime;
                        if (periodicTimer <= 0f)
                        {
                            TriggerAt(worldPoint);
                            periodicTimer = periodicInterval;
                        }
                    }
                    break;
            }
        }

        /// <summary>Triggers the radial force at the given world-space position.</summary>
        public void TriggerAt(Vector3 worldPosition)
        {
            lastImpulseOrigin = worldPosition;

            if (impulseDelay > 0f && triggerMode == TriggerMode.Impulse)
                StartCoroutine(ForceAfterDelay(worldPosition, impulseDelay));
            else
                ApplyRadialForce(worldPosition, continuous: false);
        }

        // ── Internal ──────────────────────────────────────────────────────────────

        private IEnumerator ForceAfterDelay(Vector3 worldPosition, float delay)
        {
            yield return new WaitForSeconds(delay);
            ApplyRadialForce(worldPosition, continuous: false);
        }

        /// <summary>
        /// Finds all physics bodies inside the blast radius and applies force either
        /// as an instant impulse or as a continuous per-frame force.
        /// </summary>
        private void ApplyRadialForce(Vector3 origin, bool continuous)
        {
            lastImpulseOrigin = origin;
            PlayEffect(origin);
            PlaySound();

            if (movementMode == MovementMode._2D)
                Apply2D(origin, continuous);
            else
                Apply3D(origin, continuous);
        }

        private void Apply2D(Vector3 origin, bool continuous)
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll((Vector2)origin, blastRadius);

            foreach (Collider2D hit in hits)
            {
                Rigidbody2D rb = hit.attachedRigidbody;
                if (rb == null || rb.isKinematic)
                    continue;

                Vector2 direction = BuildDirection2D(hit.transform.position, origin);
                float force       = CalculateForce(Vector2.Distance(hit.transform.position, origin));

                if (continuous)
                {
                    // Continuous uses ForceMode2D.Force (per-second) so multiply by deltaTime
                    // to keep the force frame-rate independent.
                    rb.AddForce(direction * force * Time.deltaTime, ForceMode2D.Impulse);
                }
                else
                {
                    var playerController = rb.GetComponent<DemoPlayerController>();
                    if (playerController != null)
                        playerController.AddExternalVelocity(direction * force);
                    else
                        rb.AddForce(direction * force, ForceMode2D.Impulse);
                }
            }
        }

        private void Apply3D(Vector3 origin, bool continuous)
        {
            Collider[] hits = Physics.OverlapSphere(origin, blastRadius);

            foreach (Collider hit in hits)
            {
                Rigidbody rb = hit.attachedRigidbody;
                if (rb == null || rb.isKinematic)
                    continue;

                Vector3 direction = BuildDirection3D(hit.transform.position, origin);
                float force       = CalculateForce(Vector3.Distance(hit.transform.position, origin));

                if (continuous)
                    rb.AddForce(direction * force * Time.deltaTime, ForceMode.Impulse);
                else
                    rb.AddForce(direction * force, ForceMode.Impulse);
            }
        }

        /// <summary>
        /// Returns the normalised force direction in 2D, flipped when Implosive.
        /// Falls back to Vector2.up when the object is exactly at the epicentre.
        /// </summary>
        private Vector2 BuildDirection2D(Vector3 bodyPosition, Vector3 origin)
        {
            Vector2 outward = (Vector2)bodyPosition - (Vector2)origin;
            float distance  = outward.magnitude;

            if (distance < 0.001f)
                outward = Vector2.up;
            else
                outward /= distance;

            return forceDirection == ForceDirection.Explosive ? outward : -outward;
        }

        /// <summary>
        /// Returns the normalised force direction in 3D, flipped when Implosive.
        /// Falls back to Vector3.up when the object is exactly at the epicentre.
        /// </summary>
        private Vector3 BuildDirection3D(Vector3 bodyPosition, Vector3 origin)
        {
            Vector3 outward = bodyPosition - origin;
            float distance  = outward.magnitude;

            if (distance < 0.001f)
                outward = Vector3.up;
            else
                outward /= distance;

            return forceDirection == ForceDirection.Explosive ? outward : -outward;
        }

        /// <summary>Returns the force magnitude, optionally attenuated by distance.</summary>
        private float CalculateForce(float distance)
        {
            if (!falloffByDistance || blastRadius <= 0f)
                return impulseForce;

            // Explosive: strongest at centre, fades to edge.
            // Implosive: strongest at edge (objects farther away get pulled harder),
            //            fades to zero at the centre so things don't overshoot.
            float t = Mathf.Clamp01(distance / blastRadius);
            return forceDirection == ForceDirection.Explosive
                ? Mathf.Lerp(impulseForce, 0f, t)
                : Mathf.Lerp(0f, impulseForce, t);
        }

        /// <summary>
        /// Projects a screen-space point to world space at the depth of this GameObject,
        /// handling both orthographic and perspective cameras correctly.
        /// </summary>
        private Vector3 ScreenToWorld(Vector2 screenPoint)
        {
            if (targetCamera == null)
                return Vector3.zero;

            float depth = Vector3.Dot(
                transform.position - targetCamera.transform.position,
                targetCamera.transform.forward
            );

            return targetCamera.ScreenToWorldPoint(new Vector3(screenPoint.x, screenPoint.y, depth));
        }

        private bool GetButtonDown()
        {
            return mouseButton switch
            {
                0 => Mouse.current.leftButton.wasPressedThisFrame,
                1 => Mouse.current.rightButton.wasPressedThisFrame,
                2 => Mouse.current.middleButton.wasPressedThisFrame,
                _ => false
            };
        }

        private bool GetButtonHeld()
        {
            return mouseButton switch
            {
                0 => Mouse.current.leftButton.isPressed,
                1 => Mouse.current.rightButton.isPressed,
                2 => Mouse.current.middleButton.isPressed,
                _ => false
            };
        }

        private void PlayEffect(Vector3 position)
        {
            if (impactEffect == null)
                return;
            var effectInstance = Instantiate(impactEffect, position, Quaternion.identity);
            effectInstance.transform.position = position;
            effectInstance.Play();
        }

        private void PlaySound()
        {
            if (audioSource != null && impactSound != null)
                audioSource.PlayOneShot(impactSound);
        }

        // ── Gizmos ────────────────────────────────────────────────────────────────

        private void OnDrawGizmosSelected()
        {
            if (!showGizmo)
                return;

            Gizmos.color = gizmoColor;
            Gizmos.DrawSphere(lastImpulseOrigin, blastRadius);
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
            Gizmos.DrawWireSphere(lastImpulseOrigin, blastRadius);
        }
    }
}
