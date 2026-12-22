using UnityEngine;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Attach to a projectile. On collision with anything, applies an explosive
    /// radial impulse at the contact point and then destroys this GameObject.
    /// Pairs naturally with DemoShooter's spawned projectiles.
    /// </summary>
    public class DemoProjectileExplode : MonoBehaviour
    {
        public enum MovementMode { _2D, _3D }

        // ── Mode ──────────────────────────────────────────────────────────────────

        [Header("Mode")]
        public MovementMode movementMode = MovementMode._2D;

        // ── Explosion Force ───────────────────────────────────────────────────────

        [Header("Explosion Force")]
        [Tooltip("Peak impulse force applied at the epicentre of the explosion.")]
        public float explosionForce = 20f;

        [Tooltip("World-space radius within which Rigidbodies are affected.")]
        public float blastRadius = 3f;

        [Tooltip("When enabled, force falls off linearly from the epicentre to the edge of the radius.")]
        public bool falloffByDistance = true;

        [Tooltip("When enabled, objects are pulled inward (implosive) rather than pushed outward (explosive).")]
        public bool implosive = false;

        // ── Collision Filter ──────────────────────────────────────────────────────

        [Header("Collision Filter")]
        [Tooltip("Tags to ignore on impact. Leave empty to collide with everything.")]
        public string[] ignoreTags = System.Array.Empty<string>();

        // ── Visual Feedback ───────────────────────────────────────────────────────

        [Header("Visual Feedback")]
        [Tooltip("Optional particle effect spawned at the explosion point.")]
        public ParticleSystem explosionEffect;

        [Tooltip("When true, the explosion effect is detached and not destroyed with the projectile.")]
        public bool detachEffect = true;

        // ── Audio ─────────────────────────────────────────────────────────────────

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip explosionSound;

        // ── Gizmos ────────────────────────────────────────────────────────────────

        [Header("Gizmos")]
        [Tooltip("Show blast radius as a wire sphere in the Scene view.")]
        public bool showGizmo = true;
        public Color gizmoColor = new Color(1f, 0.3f, 0f, 0.4f);

        // ── Private ───────────────────────────────────────────────────────────────

        private bool hasExploded;

        // ─────────────────────────────────────────────────────────────────────────

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (movementMode != MovementMode._2D) return;
            if (ShouldIgnore(collision.gameObject)) return;

            // Use the first contact point as the explosion epicentre.
            Vector3 contactPoint = collision.contacts.Length > 0
                ? (Vector3)collision.contacts[0].point
                : transform.position;

            Explode(contactPoint);
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (movementMode != MovementMode._3D) return;
            if (ShouldIgnore(collision.gameObject)) return;

            Vector3 contactPoint = collision.contacts.Length > 0
                ? collision.contacts[0].point
                : transform.position;

            Explode(contactPoint);
        }

        // ── Explosion ─────────────────────────────────────────────────────────────

        /// <summary>
        /// Applies a radial impulse at the given world-space point, plays effects,
        /// and destroys the projectile. Safe to call directly from other scripts.
        /// </summary>
        public void Explode(Vector3 worldPoint)
        {
            if (hasExploded) return;
            hasExploded = true;

            ApplyRadialForce(worldPoint);
            InstantiateEffect(worldPoint);
            PlaySound();

            Destroy(gameObject);
        }

        private void ApplyRadialForce(Vector3 origin)
        {
            if (movementMode == MovementMode._2D)
            {
                Collider2D[] hits = Physics2D.OverlapCircleAll((Vector2)origin, blastRadius);
                foreach (Collider2D hit in hits)
                {
                    Rigidbody2D rb = hit.attachedRigidbody;
                    if (rb == null || rb.isKinematic) continue;

                    Vector2 direction = BuildDirection2D(hit.transform.position, origin);
                    float   force     = CalculateForce(Vector2.Distance(hit.transform.position, origin));

                    // Route through DemoPlayerController when present so the impulse
                    // isn't immediately cancelled by its direct linearVelocity assignment.
                    var playerController = rb.GetComponent<DemoPlayerController>();
                    if (playerController != null)
                        playerController.AddExternalVelocity(direction * force);
                    else
                        rb.AddForce(direction * force, ForceMode2D.Impulse);
                }
            }
            else
            {
                Collider[] hits = Physics.OverlapSphere(origin, blastRadius);
                foreach (Collider hit in hits)
                {
                    Rigidbody rb = hit.attachedRigidbody;
                    if (rb == null || rb.isKinematic) continue;

                    Vector3 direction = BuildDirection3D(hit.transform.position, origin);
                    float   force     = CalculateForce(Vector3.Distance(hit.transform.position, origin));

                    rb.AddForce(direction * force, ForceMode.Impulse);
                }
            }
        }

        // ── Helpers ───────────────────────────────────────────────────────────────

        private Vector2 BuildDirection2D(Vector3 bodyPosition, Vector3 origin)
        {
            Vector2 outward = (Vector2)bodyPosition - (Vector2)origin;
            if (outward.sqrMagnitude < 0.0001f) outward = Vector2.up;
            else outward.Normalize();
            return implosive ? -outward : outward;
        }

        private Vector3 BuildDirection3D(Vector3 bodyPosition, Vector3 origin)
        {
            Vector3 outward = bodyPosition - origin;
            if (outward.sqrMagnitude < 0.0001f) outward = Vector3.up;
            else outward.Normalize();
            return implosive ? -outward : outward;
        }

        private float CalculateForce(float distance)
        {
            if (!falloffByDistance || blastRadius <= 0f)
                return explosionForce;

            float t = Mathf.Clamp01(distance / blastRadius);
            // Explosive: strongest at centre. Implosive: strongest at edge.
            return implosive
                ? Mathf.Lerp(0f, explosionForce, t)
                : Mathf.Lerp(explosionForce, 0f, t);
        }

        private bool ShouldIgnore(GameObject other)
        {
            foreach (string tag in ignoreTags)
                if (!string.IsNullOrEmpty(tag) && other.CompareTag(tag))
                    return true;
            return false;
        }

        private void InstantiateEffect(Vector3 point)
        {
            if (explosionEffect == null) return;
            var effectInstance = Instantiate(explosionEffect, point, Quaternion.identity);
            effectInstance.transform.position = point;

           // if (detachEffect)
           //     effectInstance.transform.SetParent(null, true); 
            effectInstance.Play();
        }

        private void PlaySound()
        {
            if (audioSource == null || explosionSound == null) return;

            if (detachEffect)
            {
                // Detach the audio source so it finishes playing after the projectile is gone.
                audioSource.transform.SetParent(null, true);
                Destroy(audioSource.gameObject, explosionSound.length + 0.1f);
            }

            audioSource.PlayOneShot(explosionSound);
        }

        // ── Gizmos ────────────────────────────────────────────────────────────────

        private void OnDrawGizmosSelected()
        {
            if (!showGizmo) return;
            Gizmos.color = gizmoColor;
            Gizmos.DrawSphere(transform.position, blastRadius);
            Gizmos.color = new Color(gizmoColor.r, gizmoColor.g, gizmoColor.b, 1f);
            Gizmos.DrawWireSphere(transform.position, blastRadius);
        }
    }
}
