using UnityEngine;
using UnityEngine.InputSystem;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Caress / pet demo script — no soft-body-specific API required.
    ///
    /// Works by overlapping a brush circle at the mouse world position each
    /// FixedUpdate and applying a gentle force to every Rigidbody2D found in
    /// that area in the direction the mouse is moving. Because the soft body's
    /// outer ring is made of standard Rigidbody2D physics nodes connected by
    /// springs, the force propagates through the network naturally, creating
    /// a fleshy stroke / ripple with zero knowledge of the underlying soft body.
    ///
    /// This means it works on any physics object — you can pet rigidbody-based
    /// characters, cloth, jelly, or anything else in the scene the same way.
    /// </summary>
    public class DemoSoftBodyCaress : MonoBehaviour
    {
        // ── Input ─────────────────────────────────────────────────────────────────

        [Header("Input")]
        [Tooltip("When enabled the caress only activates while this mouse button is held. " +
                 "Disable to make it always active on hover.")]
        public bool requireMouseButton = true;

        [Tooltip("Mouse button to hold (0 = left, 1 = right, 2 = middle).")]
        public int mouseButton = 0;

        // ── Brush ─────────────────────────────────────────────────────────────────

        [Header("Brush")]
        [Tooltip("World-space radius of the influence circle around the mouse cursor.")]
        public float brushRadius = 0.4f;

        [Tooltip("Layer mask — only Rigidbody2Ds on these layers are affected. " +
                 "Set to Everything to affect all layers.")]
        public LayerMask affectedLayers = ~0;

        // ── Stroke Force ──────────────────────────────────────────────────────────

        [Header("Stroke Force")]
        [Tooltip("Base force multiplier applied in the direction the mouse is moving.")]
        public float strokeForce = 18f;

        [Tooltip("Maximum force that can be applied in a single fixed frame, " +
                 "regardless of how fast the mouse moves.")]
        public float maxStrokeForce = 60f;

        [Tooltip("When enabled, force scales linearly with mouse speed so a fast " +
                 "swipe hits harder than a slow pet.")]
        public bool scaleForceWithSpeed = true;

        // ── Entry Impulse ─────────────────────────────────────────────────────────

        [Header("Entry Impulse")]
        [Tooltip("Small impulse applied inward (toward the brush centre) the frame " +
                 "the cursor first touches a physics body. Simulates the initial press.")]
        public float entryImpulse = 5f;

        [Tooltip("Seconds to wait before another entry impulse can be triggered " +
                 "on the same body. Prevents spam when hovering in place.")]
        public float entryImpulseCooldown = 0.4f;

        // ── Camera ────────────────────────────────────────────────────────────────

        [Header("Camera")]
        [Tooltip("Camera used to project the mouse position to world space. " +
                 "Defaults to Camera.main.")]
        public Camera targetCamera;

        // ── Particle Effect ───────────────────────────────────────────────────────

        [Header("Particle Effect")]
        [Tooltip("Particle system placed at the brush position while caressing. " +
                 "Paused on Start; played while the brush is active and overlapping something.")]
        public ParticleSystem caressParticle;

        // ── Trail Object ──────────────────────────────────────────────────────────

        [Header("Trail Object")]
        [Tooltip("When enabled, the trail object is activated and follows the mouse pointer " +
                 "while caressing, and deactivated when the brush is inactive.")]
        public bool enableTrailObject = true;

        [Tooltip("GameObject (typically carrying a TrailRenderer) that follows the mouse cursor " +
                 "while the caress is active. Deactivated automatically when not caressing.")]
        public GameObject trailObject;

        // ── Audio ─────────────────────────────────────────────────────────────────

        [Header("Audio")]
        [Tooltip("AudioSource used for both the entry sound and the loop sound.")]
        public AudioSource audioSource;

        [Tooltip("Short sound played when the brush first touches a physics body.")]
        public AudioClip touchSound;

        [Tooltip("Looping sound played continuously while the brush is active " +
                 "and overlapping at least one body.")]
        public AudioClip caressLoopSound;

        // ── Gizmo ─────────────────────────────────────────────────────────────────

        [Header("Gizmo")]
        public bool showGizmo = true;
        public Color gizmoColor = new Color(1f, 0.6f, 0.8f, 0.4f);

        // ── Private ───────────────────────────────────────────────────────────────

        private Vector3 brushWorldPos;
        private Vector3 previousBrushWorldPos;
        private bool isActive;

        // Tracks whether the particle was playing last frame to avoid
        // calling Play/Stop every frame (same pattern as DemoGravityWell).
        private bool wasOverlappingLastFrame;

        // Per-body cooldown so entry impulse doesn't fire every frame.
        // Key = Rigidbody2D entity ID, Value = time cooldown expires.
        private readonly System.Collections.Generic.Dictionary<EntityId, float> entryCooldowns
            = new System.Collections.Generic.Dictionary<EntityId, float>();

        // Reusable buffer — avoids per-frame allocation for the overlap query.
        private readonly Collider2D[] overlapBuffer = new Collider2D[64];

        private const float MinBrushRadius = 0.01f;

        // ─────────────────────────────────────────────────────────────────────────

        private void Start()
        {
            if (targetCamera == null)
                targetCamera = Camera.main;

            if (caressParticle != null)
                caressParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            if (trailObject != null)
                trailObject.SetActive(false);
        }

        private void Update()
        {
            UpdateActiveState();
            UpdateBrushPosition();
            UpdateTrailObject();
        }

        private void FixedUpdate()
        {
            if (!isActive) return;

            Vector3 dragDelta    = brushWorldPos - previousBrushWorldPos;
            Vector2 dragDir      = new Vector2(dragDelta.x, dragDelta.y);
            float   dragSpeed    = dragDir.magnitude / Time.fixedDeltaTime;

            int hitCount = Physics2D.OverlapCircleNonAlloc(
                (Vector2)brushWorldPos, Mathf.Max(brushRadius, MinBrushRadius),
                overlapBuffer, affectedLayers);

            bool overlappingThisFrame = hitCount > 0;

            for (int i = 0; i < hitCount; i++)
            {
                Rigidbody2D rb = overlapBuffer[i].attachedRigidbody;
                if (rb == null || rb.isKinematic) continue;

                ApplyStrokeForce(rb, dragDir, dragSpeed);
                TryApplyEntryImpulse(rb);
            }

            UpdateParticle(overlappingThisFrame);
            UpdateAudio(overlappingThisFrame);

            wasOverlappingLastFrame = overlappingThisFrame;

            // Store brush position after physics so next frame's delta is correct.
            previousBrushWorldPos = brushWorldPos;
        }

        // ── Trail Object ──────────────────────────────────────────────────────────

        /// <summary>
        /// Activates the trail object and moves it to the brush world position while
        /// the caress is active. Deactivates it the frame the caress stops.
        /// The object's Z position is preserved so it stays on its own render plane.
        /// </summary>
        private void UpdateTrailObject()
        {
            if (!enableTrailObject || trailObject == null) return;

            bool shouldBeActive = isActive;

            if (shouldBeActive)
            {
                if (!trailObject.activeSelf)
                    trailObject.SetActive(true);

                Vector3 pos = brushWorldPos;
                pos.z = trailObject.transform.position.z;
                trailObject.transform.position = pos;
            }
            else if (trailObject.activeSelf)
            {
                trailObject.SetActive(false);
            }
        }

        // ── Input & Position ──────────────────────────────────────────────────────

        private void UpdateActiveState()
        {
            if (!requireMouseButton)
            {
                isActive = Mouse.current != null;
                return;
            }

            if (Mouse.current == null) { isActive = false; return; }

            isActive = mouseButton switch
            {
                0 => Mouse.current.leftButton.isPressed,
                1 => Mouse.current.rightButton.isPressed,
                2 => Mouse.current.middleButton.isPressed,
                _ => false
            };
        }

        /// <summary>
        /// Projects the mouse screen position onto the world plane at this
        /// GameObject's Z depth. Works correctly for both orthographic and
        /// perspective cameras.
        /// </summary>
        private void UpdateBrushPosition()
        {
            if (targetCamera == null || Mouse.current == null) return;

            Vector2 screenPos = Mouse.current.position.ReadValue();

            float depth = Vector3.Dot(
                transform.position - targetCamera.transform.position,
                targetCamera.transform.forward);

            brushWorldPos = targetCamera.ScreenToWorldPoint(
                new Vector3(screenPos.x, screenPos.y, depth));
        }

        // ── Force Application ─────────────────────────────────────────────────────

        /// <summary>
        /// Applies a stroke force to a single Rigidbody2D in the direction the
        /// mouse is moving. Force is proportional to drag speed when
        /// scaleForceWithSpeed is enabled, and always clamped to maxStrokeForce.
        /// </summary>
        private void ApplyStrokeForce(Rigidbody2D rb, Vector2 dragDir, float dragSpeed)
        {
            if (dragDir.sqrMagnitude < 0.0001f) return;

            float magnitude = scaleForceWithSpeed
                ? Mathf.Min(strokeForce * dragSpeed, maxStrokeForce)
                : strokeForce;

            Vector2 force = dragDir.normalized * magnitude;
            rb.AddForce(force, ForceMode2D.Force);
        }

        /// <summary>
        /// Fires a small inward impulse on the frame the brush first touches
        /// a body, subject to a per-body cooldown so it doesn't repeat while
        /// the cursor lingers in one spot.
        /// </summary>
        private void TryApplyEntryImpulse(Rigidbody2D rb)
        {
            if (entryImpulse <= 0f) return;

            EntityId id = rb.GetEntityId();

            if (entryCooldowns.TryGetValue(id, out float cooldownExpiry))
            {
                if (Time.time < cooldownExpiry) return;
            }

            // Direction: from the body toward the brush centre (inward press).
            Vector2 toCenter = (Vector2)brushWorldPos - rb.position;
            if (toCenter.sqrMagnitude > 0.0001f)
                rb.AddForce(toCenter.normalized * entryImpulse, ForceMode2D.Impulse);

            entryCooldowns[id] = Time.time + entryImpulseCooldown;

            PlayTouchSound();
        }

        // ── Audio ─────────────────────────────────────────────────────────────────

        private void PlayTouchSound()
        {
            if (audioSource == null || touchSound == null) return;
            audioSource.PlayOneShot(touchSound);
        }

        private void UpdateAudio(bool overlapping)
        {
            if (audioSource == null || caressLoopSound == null) return;

            bool shouldLoop = isActive && overlapping;

            if (shouldLoop && (!audioSource.isPlaying || audioSource.clip != caressLoopSound))
            {
                audioSource.clip = caressLoopSound;
                audioSource.loop = true;
                audioSource.Play();
            }
            else if (!shouldLoop && audioSource.isPlaying && audioSource.clip == caressLoopSound)
            {
                audioSource.Stop();
            }
        }

        // ── Particle ──────────────────────────────────────────────────────────────

        private void UpdateParticle(bool overlapping)
        {
            if (caressParticle == null) return;

            // Always track the brush position so the particle follows the cursor.
            caressParticle.transform.position = brushWorldPos;

            bool shouldPlay = isActive && overlapping;

            if (shouldPlay && !wasOverlappingLastFrame)
                caressParticle.Play(true);
            else if (!shouldPlay && wasOverlappingLastFrame)
                caressParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
        }

        // ── Gizmo ─────────────────────────────────────────────────────────────────

        private void OnDrawGizmosSelected()
        {
            if (!showGizmo) return;

            Vector3 pos = Application.isPlaying ? brushWorldPos : transform.position;

            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
            DrawCircleGizmo(pos, brushRadius);

            Gizmos.color = gizmoColor;
            Gizmos.DrawSphere(pos, brushRadius);
        }

        private static void DrawCircleGizmo(Vector3 center, float radius)
        {
            const int segments = 36;
            float step = 360f / segments * Mathf.Deg2Rad;
            Vector3 prev = center + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * step;
                Vector3 next = center + new Vector3(
                    Mathf.Cos(angle) * radius,
                    Mathf.Sin(angle) * radius, 0f);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }
}
