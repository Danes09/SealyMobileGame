using System.Collections;
using UnityEngine;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Simple bounce pad for demo scenes. Launches any Rigidbody2D that touches it
    /// in a set direction with a set force. Works as both a collider and a trigger.
    /// Supports an optional delay before the impulse is applied.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class DemoBouncePad2D : MonoBehaviour
    {
        public enum BounceDirectionMode
        {
            Fixed,
            Reflected
        }

        [Header("Bounce")]
        [Tooltip("Fixed uses Bounce Direction. Reflected mirrors the incoming relative velocity across the contact surface normal.")]
        public BounceDirectionMode directionMode = BounceDirectionMode.Fixed;
        [Tooltip("Local launch direction used in Fixed mode. Rotates with the bounce pad.")]
        public Vector2 bounceDirection = Vector2.up;
        public float bounceForce = 20f;
        [Tooltip("Seconds to wait before applying the bounce impulse. Set to 0 for immediate.")]
        public float bounceDelay = 0f;

        [Header("Impact Speed Boost")]
        [Tooltip("Adds extra bounce impulse based on how quickly the player is moving into the pad at contact.")]
        public bool useImpactSpeedBoost;
        [Min(0f)]
        [Tooltip("Additional impulse per unit/second of incoming contact speed.")]
        public float impactSpeedMultiplier = 1f;
        [Tooltip("Limits the final combined bounce impulse to Maximum Bounce Force.")]
        public bool useBounceForceCap;
        [Min(0f)]
        [Tooltip("Maximum combined impulse after adding the fixed force and impact-speed boost.")]
        public float maximumBounceForce = 30f;


        [Header("Pad Contact Radial Impulse")]
        [Tooltip("Applies a small outward impulse to this bounce pad's soft-body points around the player contact point, in addition to launching the player.")]
        public bool enableContactRadialImpulse;
        [Min(0f)]
        [Tooltip("Impulse applied to nearby soft-point Rigidbody2Ds belonging to this bounce pad.")]
        public float contactRadialImpulseForce = 1f;
        [Min(0.01f)]
        [Tooltip("World-space radius around the player contact point that affects this pad's soft points.")]
        public float contactRadialImpulseRadius = 0.75f;
        [Tooltip("Reduces the impulse toward the outside of the radius.")]
        public bool useContactRadialImpulseFalloff = true;

        [Header("Filtering")]
        [Tooltip("Only bounce objects with this tag. Leave empty to bounce everything.")]
        public string targetTag = "";

        [Header("Audio")]
        public AudioSource audioSource;
        public AudioClip bounceSound;

        private const int RadialOverlapCapacity = 64;
        private const float MinimumRadialDirectionSqrMagnitude = 0.0001f;

        private readonly Collider2D[] _radialOverlapResults = new Collider2D[RadialOverlapCapacity];
        private readonly System.Collections.Generic.HashSet<Rigidbody2D> _radialBodies = new System.Collections.Generic.HashSet<Rigidbody2D>();
        private Vector2 _lastContactPoint;
        private Vector2 _lastAppliedBounceDirection = Vector2.up;

        private void OnCollisionEnter2D(Collision2D collision)
        {
            ContactPoint2D contact = collision.contactCount > 0
                ? collision.GetContact(0)
                : default;
            Vector2 contactPoint = collision.contactCount > 0
                ? contact.point
                : collision.rigidbody != null
                    ? collision.rigidbody.position
                    : (Vector2)collision.transform.position;
            Vector2 contactNormal = GetOutwardContactNormal(
                collision.rigidbody,
                contactPoint,
                collision.contactCount > 0 ? contact.normal : (Vector2)transform.up);
            Vector2 incomingRelativeVelocity = GetRelativeVelocity(collision.rigidbody, contactPoint);
            TryBounce(
                collision.gameObject,
                collision.rigidbody,
                contactPoint,
                contactNormal,
                incomingRelativeVelocity);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            Rigidbody2D targetBody = other.attachedRigidbody;
            Vector2 contactPoint = other.ClosestPoint(transform.position);
            Vector2 approximateNormal = targetBody != null
                ? targetBody.worldCenterOfMass - contactPoint
                : (Vector2)transform.up;
            Vector2 contactNormal = GetOutwardContactNormal(targetBody, contactPoint, approximateNormal);
            Vector2 incomingRelativeVelocity = GetRelativeVelocity(targetBody, contactPoint);
            TryBounce(other.gameObject, targetBody, contactPoint, contactNormal, incomingRelativeVelocity);
        }

        /// <summary>Applies the configured bounce to a valid target, including optional impact scaling and pad deformation.</summary>
        private void TryBounce(
            GameObject target,
            Rigidbody2D rb,
            Vector2 contactPoint,
            Vector2 contactNormal,
            Vector2 incomingRelativeVelocity)
        {
            Transform targetRoot = ResolveTaggedTarget(target.transform);
            if (targetRoot == null || rb == null)
                return;

            _lastContactPoint = contactPoint;
            float impactSpeed = CalculateImpactSpeed(incomingRelativeVelocity, contactNormal);

            if (bounceDelay > 0f)
            {
                StartCoroutine(BounceAfterDelay(
                    rb,
                    targetRoot,
                    contactPoint,
                    contactNormal,
                    incomingRelativeVelocity,
                    impactSpeed));
            }
            else
            {
                ApplyBounce(
                    rb,
                    targetRoot,
                    contactPoint,
                    contactNormal,
                    incomingRelativeVelocity,
                    impactSpeed);
            }
        }

        private Transform ResolveTaggedTarget(Transform target)
        {
            if (string.IsNullOrEmpty(targetTag))
                return target.root;

            Transform current = target;
            while (current != null)
            {
                if (current.CompareTag(targetTag))
                    return current;

                current = current.parent;
            }

            return null;
        }

        private IEnumerator BounceAfterDelay(
            Rigidbody2D rb,
            Transform targetRoot,
            Vector2 contactPoint,
            Vector2 contactNormal,
            Vector2 incomingRelativeVelocity,
            float impactSpeed)
        {
            yield return new WaitForSeconds(bounceDelay);

            if (rb == null || targetRoot == null)
                yield break;

            ApplyBounce(
                rb,
                targetRoot,
                contactPoint,
                contactNormal,
                incomingRelativeVelocity,
                impactSpeed);
        }

        /// <summary>Applies the combined fixed and impact-scaled bounce, then optionally deforms the pad.</summary>
        private void ApplyBounce(
            Rigidbody2D rb,
            Transform targetRoot,
            Vector2 contactPoint,
            Vector2 contactNormal,
            Vector2 incomingRelativeVelocity,
            float impactSpeed)
        {
            Vector2 worldBounceDirection = GetSelectedBounceDirection(incomingRelativeVelocity, contactNormal);
            _lastAppliedBounceDirection = worldBounceDirection;
            float finalBounceForce = bounceForce;

            if (useImpactSpeedBoost)
                finalBounceForce += impactSpeed * impactSpeedMultiplier;

            if (useBounceForceCap)
                finalBounceForce = Mathf.Min(finalBounceForce, maximumBounceForce);

            rb.linearVelocity = new Vector2(rb.linearVelocity.x, 0f);
            rb.AddForce(worldBounceDirection * finalBounceForce, ForceMode2D.Impulse);

            if (enableContactRadialImpulse)
                ApplyPadContactRadialImpulse(contactPoint);

            if (audioSource != null && bounceSound != null)
                audioSource.PlayOneShot(bounceSound);
        }

        private float CalculateImpactSpeed(Vector2 relativeVelocity, Vector2 contactNormal)
        {
            Vector2 impactAxis = directionMode == BounceDirectionMode.Reflected
                ? contactNormal
                : GetWorldFixedBounceDirection();
            return Mathf.Max(0f, -Vector2.Dot(relativeVelocity, impactAxis));
        }

        private Vector2 GetRelativeVelocity(Rigidbody2D targetBody, Vector2 contactPoint)
        {
            if (targetBody == null)
                return Vector2.zero;

            Vector2 relativeVelocity = targetBody.GetPointVelocity(contactPoint);
            Rigidbody2D padBody = GetComponent<Rigidbody2D>();
            if (padBody != null)
                relativeVelocity -= padBody.GetPointVelocity(contactPoint);

            return relativeVelocity;
        }

        private Vector2 GetOutwardContactNormal(
            Rigidbody2D targetBody,
            Vector2 contactPoint,
            Vector2 candidateNormal)
        {
            Vector2 fallbackNormal = (Vector2)transform.up;
            Vector2 normal = candidateNormal.sqrMagnitude > MinimumRadialDirectionSqrMagnitude
                ? candidateNormal.normalized
                : fallbackNormal;

            if (targetBody != null)
            {
                Vector2 towardTarget = targetBody.worldCenterOfMass - contactPoint;
                if (towardTarget.sqrMagnitude > MinimumRadialDirectionSqrMagnitude &&
                    Vector2.Dot(normal, towardTarget) < 0f)
                {
                    normal = -normal;
                }
            }

            return normal;
        }

        private Vector2 GetSelectedBounceDirection(Vector2 incomingRelativeVelocity, Vector2 contactNormal)
        {
            if (directionMode == BounceDirectionMode.Fixed ||
                incomingRelativeVelocity.sqrMagnitude < MinimumRadialDirectionSqrMagnitude)
            {
                return directionMode == BounceDirectionMode.Reflected
                    ? contactNormal
                    : GetWorldFixedBounceDirection();
            }

            Vector2 reflectedDirection = Vector2.Reflect(
                incomingRelativeVelocity.normalized,
                contactNormal);
            return Vector2.Dot(reflectedDirection, contactNormal) > 0f
                ? reflectedDirection.normalized
                : contactNormal;
        }

        private Vector2 GetWorldFixedBounceDirection()
        {
            Vector2 worldDirection = transform.TransformDirection(bounceDirection);
            return worldDirection.sqrMagnitude > MinimumRadialDirectionSqrMagnitude
                ? worldDirection.normalized
                : (Vector2)transform.up;
        }

        private void ApplyPadContactRadialImpulse(Vector2 contactPoint)
        {
            ContactFilter2D contactFilter = ContactFilter2D.noFilter;
            int overlapCount = Physics2D.OverlapCircle(
                contactPoint,
                contactRadialImpulseRadius,
                contactFilter,
                _radialOverlapResults);

            Rigidbody2D padRootBody = GetComponent<Rigidbody2D>();
            _radialBodies.Clear();
            for (int overlapIndex = 0; overlapIndex < overlapCount; overlapIndex++)
            {
                Collider2D nearbyCollider = _radialOverlapResults[overlapIndex];
                if (nearbyCollider == null || !nearbyCollider.transform.IsChildOf(transform))
                    continue;

                Rigidbody2D softPointBody = nearbyCollider.attachedRigidbody;
                if (softPointBody == null ||
                    softPointBody == padRootBody ||
                    softPointBody.bodyType != RigidbodyType2D.Dynamic ||
                    !_radialBodies.Add(softPointBody))
                {
                    continue;
                }

                Vector2 fromContact = softPointBody.worldCenterOfMass - contactPoint;
                if (fromContact.sqrMagnitude < MinimumRadialDirectionSqrMagnitude)
                    fromContact = -(Vector2)transform.up;

                float distance = fromContact.magnitude;
                float falloff = useContactRadialImpulseFalloff
                    ? 1f - Mathf.Clamp01(distance / contactRadialImpulseRadius)
                    : 1f;
                softPointBody.AddForce(
                    fromContact.normalized * contactRadialImpulseForce * falloff,
                    ForceMode2D.Impulse);
            }
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = Color.yellow;
            Vector3 origin = transform.position;
            Vector2 previewDirection = Application.isPlaying && directionMode == BounceDirectionMode.Reflected
                ? _lastAppliedBounceDirection
                : GetWorldFixedBounceDirection();
            Vector3 direction = (Vector3)previewDirection * 1.5f;

            Gizmos.DrawLine(origin, origin + direction);
            Gizmos.DrawSphere(origin + direction, 0.12f);

            if (!enableContactRadialImpulse)
                return;

            Vector3 radialOrigin = Application.isPlaying
                ? (Vector3)_lastContactPoint
                : origin;
            Gizmos.color = new Color(1f, 0.45f, 0f, 0.8f);
            Gizmos.DrawWireSphere(radialOrigin, contactRadialImpulseRadius);
        }

        private void OnValidate()
        {
            bounceForce = Mathf.Max(0f, bounceForce);
            bounceDelay = Mathf.Max(0f, bounceDelay);
            impactSpeedMultiplier = Mathf.Max(0f, impactSpeedMultiplier);
            maximumBounceForce = Mathf.Max(0f, maximumBounceForce);
            contactRadialImpulseForce = Mathf.Max(0f, contactRadialImpulseForce);
            contactRadialImpulseRadius = Mathf.Max(0.01f, contactRadialImpulseRadius);
        }
    }
}
