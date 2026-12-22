using UnityEngine;
using UnityEngine.InputSystem;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Demo vibrator — radiates an outward pulsing wave from the GameObject it is
    /// attached to, driving every nearby Rigidbody2D into a vibrating oscillation.
    ///
    /// Works by evaluating a travelling sine wave for each physics body within the
    /// influence radius every frame. Positive half-cycles push outward; negative
    /// half-cycles pull back inward — the alternation is what produces the vibration.
    /// A distance-based phase offset staggers each body's cycle so the pulse
    /// propagates as an expanding ring rather than snapping everything uniformly.
    ///
    /// Because it operates entirely through standard Rigidbody2D.AddForce, it
    /// works on any spring-connected physics network — soft bodies, cloth, jelly,
    /// or loose rigidbodies — with no knowledge of the underlying structure.
    /// </summary>
    public class DemoVibrator : MonoBehaviour
    {
        // ── Input ─────────────────────────────────────────────────────────────────

        [Header("Input")]
        [Tooltip("When enabled the vibrator is always active regardless of mouse input. " +
                 "Disable to gate activation on a mouse button.")]
        public bool alwaysActive = true;

        [Tooltip("Mouse button that activates the vibrator when Always Active is off. " +
                 "0 = left, 1 = right, 2 = middle.")]
        public int mouseButton = 0;

        // ── Pulse / Wave ──────────────────────────────────────────────────────────

        [Header("Pulse / Wave")]
        [Tooltip("Peak force magnitude at the wave crest. Positive half-cycles push outward; " +
                 "negative half-cycles pull inward, creating the oscillation.")]
        public float peakForce = 20f;

        [Tooltip("World-space radius within which physics bodies are affected.")]
        public float vibrateRadius = 3f;

        [Tooltip("Oscillation speed in Hz (cycles per second). " +
                 "Higher = faster vibration, lower = slow throb.")]
        [Range(0.1f, 30f)]
        public float frequency = 8f;

        [Tooltip("How much each world unit of distance shifts the wave phase. " +
                 "Higher values produce tighter expanding rings; 0 pulses everything uniformly.")]
        [Range(0f, 10f)]
        public float phaseSpread = 1.5f;

        [Tooltip("When enabled, force attenuates linearly from the centre to the edge of the radius.")]
        public bool falloffByDistance = true;

        // ── Layer Mask ────────────────────────────────────────────────────────────

        [Header("Layer Mask")]
        [Tooltip("Only Rigidbody2Ds on these layers receive vibration force.")]
        public LayerMask affectedLayers = ~0;

        // ── Particle Effect ───────────────────────────────────────────────────────

        [Header("Particle Effect")]
        [Tooltip("Optional particle system played at the vibrator origin while active. " +
                 "Stopped automatically on Start; played/stopped on activation transitions.")]
        public ParticleSystem pulseParticle;

        // ── Audio ─────────────────────────────────────────────────────────────────

        [Header("Audio")]
        public AudioSource audioSource;

        [Tooltip("Looping sound played while the vibrator is active.")]
        public AudioClip activeSound;

        // ── Gizmo ─────────────────────────────────────────────────────────────────

        [Header("Gizmo")]
        [Tooltip("Draw the influence radius and phase rings in the Scene view.")]
        public bool showGizmo = true;

        [Tooltip("Colour of the gizmo.")]
        public Color gizmoColor = new Color(1f, 0.4f, 0.8f, 0.35f);

        // ── Private ───────────────────────────────────────────────────────────────

        private bool isActive;
        private bool wasActive;
        private float accumulatedTime;

        // Reusable buffer — avoids per-frame allocation for the overlap query.
        private readonly Collider2D[] overlapBuffer = new Collider2D[64];

        private const float TwoPi = Mathf.PI * 2f;

        // ─────────────────────────────────────────────────────────────────────────

        private void Start()
        {
            if (pulseParticle != null)
                pulseParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }

        private void Update()
        {
            UpdateActiveState();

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

        // ── Input ─────────────────────────────────────────────────────────────────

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

            isActive = mouseButton switch
            {
                0 => Mouse.current.leftButton.isPressed,
                1 => Mouse.current.rightButton.isPressed,
                2 => Mouse.current.middleButton.isPressed,
                _ => false
            };
        }

        // ── Wave Physics ──────────────────────────────────────────────────────────

        /// <summary>
        /// Evaluates a radially expanding sine wave for every Rigidbody2D within
        /// vibrateRadius and applies the result as a force along the outward direction.
        ///
        /// Wave formula:  F = peakForce × sin( 2π × frequency × t  +  phaseSpread × d )
        ///
        ///   Positive half-cycle  →  outward push  (expansion)
        ///   Negative half-cycle  →  inward pull   (contraction)
        ///
        /// Adding the distance term shifts the phase forward with distance, so the
        /// wave crest propagates outward from the centre like an expanding ripple.
        /// </summary>
        private void ApplyWaveForces()
        {
            Vector2 origin = transform.position;

            int hitCount = Physics2D.OverlapCircleNonAlloc(
                origin, Mathf.Max(vibrateRadius, 0.01f),
                overlapBuffer, affectedLayers);

            for (int i = 0; i < hitCount; i++)
            {
                Rigidbody2D rb = overlapBuffer[i].attachedRigidbody;
                if (rb == null || rb.isKinematic) continue;

                Vector2 toBody  = rb.position - origin;
                float   distance = toBody.magnitude;
                Vector2 outDir  = distance > 0.001f ? toBody / distance : Vector2.up;

                float waveForce = EvaluateWave(distance);
                float falloff   = ComputeFalloff(distance);
                rb.AddForce(outDir * waveForce * falloff, ForceMode2D.Force);
            }
        }

        /// <summary>
        /// Returns the signed wave force for a body at <paramref name="distance"/> from
        /// the vibrator centre. Phase is advanced by distance so the pulse expands outward.
        /// </summary>
        private float EvaluateWave(float distance)
        {
            float phase = TwoPi * frequency * accumulatedTime + phaseSpread * distance;
            return peakForce * Mathf.Sin(phase);
        }

        /// <summary>Returns a [0,1] falloff multiplier based on distance from the centre.</summary>
        private float ComputeFalloff(float distance)
        {
            if (!falloffByDistance || vibrateRadius <= 0f)
                return 1f;

            return Mathf.Clamp01(1f - distance / vibrateRadius);
        }

        // ── Audio ─────────────────────────────────────────────────────────────────

        private void UpdateAudio()
        {
            if (audioSource == null || activeSound == null) return;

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
        /// Keeps the particle system pinned to the vibrator origin and plays or
        /// stops it on activation transitions only — not every frame.
        /// </summary>
        private void UpdateParticle()
        {
            if (pulseParticle == null) return;

            pulseParticle.transform.position = transform.position;

            if (isActive && !wasActive)
                pulseParticle.Play(true);
            else if (!isActive && wasActive)
                pulseParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // ── Gizmo ─────────────────────────────────────────────────────────────────

        private void OnDrawGizmosSelected()
        {
            if (!showGizmo) return;

            Vector3 origin = transform.position;

            // Outer radius ring.
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
            Gizmos.DrawWireSphere(origin, vibrateRadius);

            // Translucent fill.
            Gizmos.color = gizmoColor;
            Gizmos.DrawSphere(origin, vibrateRadius);

            // Phase rings — spaced one half-wavelength apart in world units.
            // ringSpacing = π / phaseSpread because a half-cycle spans π radians,
            // and phaseSpread converts radians to world-unit distance.
            if (phaseSpread > 0f)
            {
                float ringSpacing = Mathf.PI / phaseSpread;
                Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 0.6f);

                for (float r = ringSpacing; r < vibrateRadius; r += ringSpacing)
                    Gizmos.DrawWireSphere(origin, r);
            }
        }
    }
}
