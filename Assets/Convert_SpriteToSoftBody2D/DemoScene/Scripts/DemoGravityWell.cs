using UnityEngine;
using UnityEngine.InputSystem;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Demo gravity-well that pulls nearby physics bodies toward the mouse cursor while
    /// a button is held (or the mouse is dragged). The attraction is not constant:
    /// force is modulated by a travelling sine wave whose phase is offset by each
    /// object's distance from the pointer, so the wave ripples inward rather than
    /// pulsing everything uniformly. Positive half-cycles pull in; negative half-cycles
    /// give a gentle rebound, creating an organic rhythmic attraction.
    /// </summary>
    public class DemoGravityWell : MonoBehaviour
    {
        public enum MovementMode { _2D, _3D }

        // ── Mode ──────────────────────────────────────────────────────────────────

        [Header("Mode")]
        public MovementMode movementMode = MovementMode._2D;

        // ── Input ─────────────────────────────────────────────────────────────────

        [Header("Input")]
        [Tooltip("Mouse button to hold to activate the well. 0 = left, 1 = right, 2 = middle.")]
        public int mouseButton = 0;

        [Tooltip("When enabled the well only activates while the mouse is physically moving (drag mode).")]
        public bool requireDragMotion = false;

        [Tooltip("Minimum mouse delta (pixels/frame) required to count as a drag.")]
        public float dragThreshold = 2f;

        [Tooltip("When enabled the well is always active regardless of mouse input. " +
                 "Useful when attached to a moving GameObject as a persistent attractor.")]
        public bool alwaysActive = false;

        // ── Pull / Wave ───────────────────────────────────────────────────────────

        [Header("Pull / Wave")]
        [Tooltip("Peak force magnitude at the wave crest. Negative half-cycles push outward for rebound.")]
        public float peakForce = 15f;

        [Tooltip("World-space radius within which objects are affected.")]
        public float wellRadius = 5f;

        [Tooltip("Wave oscillation speed in Hz (cycles per second). Higher = faster ripple.")]
        [Range(0.1f, 10f)]
        public float waveFrequency = 1.5f;

        [Tooltip("How much each world unit of distance shifts the wave phase. " +
                 "Higher values create tighter, faster-travelling ripple rings.")]
        [Range(0f, 10f)]
        public float wavePhaseSpread = 2f;

        [Tooltip("When enabled, force attenuates linearly from the pointer to the edge of the radius.")]
        public bool falloffByDistance = true;

        // ── Camera ────────────────────────────────────────────────────────────────

        [Header("Camera")]
        [Tooltip("Camera used to project the mouse position to world space. Defaults to Camera.main.")]
        public Camera targetCamera;

        // ── Gizmo ─────────────────────────────────────────────────────────────────

        [Header("Gizmo")]
        [Tooltip("Draw the well radius and phase rings in the Scene view.")]
        public bool showGizmo = true;

        [Tooltip("Colour of the gizmo.")]
        public Color gizmoColor = new Color(0.2f, 0.6f, 1f, 0.35f);

        // ── Audio ─────────────────────────────────────────────────────────────────

        [Header("Audio")]
        public AudioSource audioSource;

        [Tooltip("Looping sound played while the well is active.")]
        public AudioClip activeSound;

        // ── Particle Effect ───────────────────────────────────────────────────────

        [Header("Particle Effect")]
        [Tooltip("Particle system to move to the well origin and play while the well is active. " +
                 "It is paused automatically on Start and stopped when the well deactivates.")]
        public ParticleSystem pulseParticle;

        // ── Private ───────────────────────────────────────────────────────────────

        private bool isActive;
        private bool wasActive;
        private Vector3 wellOrigin;
        private float accumulatedTime;

        private const float TwoPi = Mathf.PI * 2f;

        // ─────────────────────────────────────────────────────────────────────────

        private void Start()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            // Pause the particle immediately so it is ready but not emitting.
            if (pulseParticle != null)
            {
                pulseParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }
        }

        private void Update()
        {
            UpdateActiveState();
            UpdateWellOrigin();

            if (isActive)
            {
                accumulatedTime += Time.deltaTime;
                ApplyWaveForces();
            }
            else
            {
                accumulatedTime = 0f;
            }

            UpdateAudio();
            UpdateParticle();
            wasActive = isActive;
        }

        // ── Input & Origin ────────────────────────────────────────────────────────

        private void UpdateActiveState()
        {
            if (alwaysActive)
            {
                isActive = true;
                return;
            }

            if (Mouse.current == null)
            {
                isActive = false;
                return;
            }

            bool buttonHeld = mouseButton switch
            {
                0 => Mouse.current.leftButton.isPressed,
                1 => Mouse.current.rightButton.isPressed,
                2 => Mouse.current.middleButton.isPressed,
                _ => false
            };

            if (!buttonHeld)
            {
                isActive = false;
                return;
            }

            if (requireDragMotion)
            {
                Vector2 delta = Mouse.current.delta.ReadValue();
                isActive = delta.magnitude >= dragThreshold;
            }
            else
            {
                isActive = true;
            }
        }

        /// <summary>
        /// Projects the mouse cursor to world space each frame, using this GameObject's
        /// depth as the reference plane — works correctly for both orthographic and
        /// perspective cameras. When alwaysActive is set the well is locked to this
        /// transform's position instead.
        /// </summary>
        private void UpdateWellOrigin()
        {
            if (alwaysActive)
            {
                wellOrigin = transform.position;
                return;
            }

            if (targetCamera == null || Mouse.current == null)
                return;

            Vector2 screenPos = Mouse.current.position.ReadValue();
            float depth = Vector3.Dot(
                transform.position - targetCamera.transform.position,
                targetCamera.transform.forward
            );

            wellOrigin = targetCamera.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, depth)
            );
        }

        // ── Wave Physics ──────────────────────────────────────────────────────────

        /// <summary>
        /// Evaluates a travelling sine wave for every physics body within the well radius.
        ///
        /// Wave formula:  F = peakForce × sin( 2π × frequency × t  −  phaseSpread × d )
        ///
        ///   Positive half-cycle  →  inward pull   (attraction toward pointer)
        ///   Negative half-cycle  →  outward push  (gentle rebound between pulses)
        ///
        /// Because the phase term is negatively offset by distance d, objects farther
        /// from the pointer lag behind the wave crest — so the ripple visually
        /// travels inward over time, like water being sucked down a drain.
        /// </summary>
        private void ApplyWaveForces()
        {
            if (movementMode == MovementMode._2D)
                ApplyWaveForces2D();
            else
                ApplyWaveForces3D();
        }

        private void ApplyWaveForces2D()
        {
            Collider2D[] hits = Physics2D.OverlapCircleAll((Vector2)wellOrigin, wellRadius);

            foreach (Collider2D hit in hits)
            {
                Rigidbody2D rb = hit.attachedRigidbody;
                if (rb == null || rb.isKinematic)
                    continue;

                Vector2 toPointer = (Vector2)wellOrigin - (Vector2)hit.transform.position;
                float distance    = toPointer.magnitude;
                Vector2 inwardDir = distance > 0.001f ? toPointer / distance : Vector2.up;

                float waveForce = EvaluateWave(distance);
                float falloff   = ComputeFalloff(distance);
                Vector2 force   = inwardDir * waveForce * falloff;

                // Route through DemoPlayerController when present so external forces
                // are not immediately cancelled by the controller's direct velocity set.
                DemoPlayerController playerCtrl = rb.GetComponent<DemoPlayerController>();
                if (playerCtrl != null)
                    playerCtrl.AddExternalVelocity(force * Time.deltaTime);
                else
                    rb.AddForce(force, ForceMode2D.Force);
            }
        }

        private void ApplyWaveForces3D()
        {
            Collider[] hits = Physics.OverlapSphere(wellOrigin, wellRadius);

            foreach (Collider hit in hits)
            {
                Rigidbody rb = hit.attachedRigidbody;
                if (rb == null || rb.isKinematic)
                    continue;

                Vector3 toPointer = wellOrigin - hit.transform.position;
                float distance    = toPointer.magnitude;
                Vector3 inwardDir = distance > 0.001f ? toPointer / distance : Vector3.up;

                float waveForce = EvaluateWave(distance);
                float falloff   = ComputeFalloff(distance);

                rb.AddForce(inwardDir * waveForce * falloff, ForceMode.Force);
            }
        }

        /// <summary>
        /// Returns the signed wave force for a body at <paramref name="distance"/> from
        /// the well centre. Phase is offset by distance so the wave ripples inward.
        /// </summary>
        private float EvaluateWave(float distance)
        {
            // Subtracting the distance term shifts phase so outer objects lag behind —
            // the wave crest propagates from the edge inward toward the pointer.
            float phase = TwoPi * waveFrequency * accumulatedTime - wavePhaseSpread * distance;
            return peakForce * Mathf.Sin(phase);
        }

        /// <summary>Returns a [0,1] falloff multiplier based on distance from the well.</summary>
        private float ComputeFalloff(float distance)
        {
            if (!falloffByDistance || wellRadius <= 0f)
                return 1f;

            return Mathf.Clamp01(1f - distance / wellRadius);
        }

        // ── Audio ─────────────────────────────────────────────────────────────────

        private void UpdateAudio()
        {
            if (audioSource == null || activeSound == null)
                return;

            if (isActive && !audioSource.isPlaying)
            {
                audioSource.clip = activeSound;
                audioSource.loop = true;
                audioSource.Play();
            }
            else if (!isActive && audioSource.isPlaying)
            {
                audioSource.Stop();
            }
        }

        // ── Particle ──────────────────────────────────────────────────────────────

        /// <summary>
        /// Moves the particle system to the current well origin and plays or stops it
        /// based on the active state. Only calls Play/Stop on state transitions to avoid
        /// restarting the effect every frame.
        /// </summary>
        private void UpdateParticle()
        {
            if (pulseParticle == null) return;

            if (isActive)
            {
                // Keep the particle positioned at the well origin every frame so it
                // follows the mouse cursor while active.
                pulseParticle.transform.position = wellOrigin;

                if (!wasActive)
                    pulseParticle.Play(true);
            }
            else
            {
                if (wasActive)
                    pulseParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }
        }

        // ── Gizmos ────────────────────────────────────────────────────────────────

        private void OnDrawGizmosSelected()
        {
            if (!showGizmo)
                return;

            // Outer radius ring
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
            Gizmos.DrawWireSphere(wellOrigin, wellRadius);

            // Translucent fill
            Gizmos.color = gizmoColor;
            Gizmos.DrawSphere(wellOrigin, wellRadius);

            // Phase rings — spaced one half-wavelength apart, hinting at the ripple structure.
            // ringSpacing = π / phaseSpread because a half-cycle covers π radians of phase,
            // and phaseSpread converts that to world-unit distance.
            if (wavePhaseSpread > 0f)
            {
                float ringSpacing = Mathf.PI / wavePhaseSpread;
                Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.6f);

                for (float r = ringSpacing; r < wellRadius; r += ringSpacing)
                    Gizmos.DrawWireSphere(wellOrigin, r);
            }
        }
    }
}
