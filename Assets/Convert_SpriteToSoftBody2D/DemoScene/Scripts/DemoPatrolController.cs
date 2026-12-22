using System.Collections.Generic;
using UnityEngine;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Moves a GameObject back and forth between two world-space points (A and B).
    /// Supports both 2D and 3D modes, matching DemoPlayerController conventions.
    ///
    /// Movement Type:
    ///   Velocity   — sets linearVelocity directly each frame. Simple, but passengers
    ///                will not move with the platform because friction alone can't carry them.
    ///   Kinematic  — sets the Rigidbody to Kinematic and drives it with MovePosition.
    ///                Unity's solver pushes dynamic bodies resting on the surface, so
    ///                passengers ride along correctly. Use this for moving platforms.
    ///   Force      — applies AddForce each frame. The platform accelerates rather than
    ///                moving at a fixed speed; best for physics-driven objects.
    ///
    /// Passenger Carrying:
    ///   PositionDelta — offsets each passenger's position by the platform's exact
    ///                   per-frame displacement. Works correctly with DemoPlayerController
    ///                   because it runs after the player's velocity is already applied.
    ///   Force         — applies an AddForce impulse each FixedUpdate to push passengers
    ///                   toward the platform's velocity. More physics-driven but can slip
    ///                   when the passenger controller overrides velocity directly.
    /// </summary>
    public class DemoPatrolController : MonoBehaviour
    {
        public enum MovementMode { _2D, _3D }

        /// <summary>How the patrol object is moved each physics step.</summary>
        public enum MovementType
        {
            /// <summary>
            /// Assigns linearVelocity directly. Fast and predictable, but passengers
            /// (players standing on top) will not be carried along.
            /// </summary>
            Velocity,

            /// <summary>
            /// Switches the Rigidbody to Kinematic and uses MovePosition.
            /// The physics solver pushes dynamic bodies that are in contact, so
            /// passengers ride with the platform. Recommended for moving platforms.
            /// </summary>
            Kinematic,

            /// <summary>
            /// Applies AddForce every physics step. The object accelerates rather than
            /// holding a fixed speed. Best for physics-driven patrol objects.
            /// </summary>
            Force
        }

        /// <summary>
        /// How passengers are physically carried along with the platform.
        /// </summary>
        public enum PassengerCarryMode
        {
            /// <summary>
            /// After the platform moves, each passenger's position is offset by the exact
            /// same displacement. This is frame-rate independent and works correctly even
            /// when the passenger uses DemoPlayerController (which overrides linearVelocity
            /// directly), because MovePosition is applied after velocity integration.
            /// </summary>
            PositionDelta,

            /// <summary>
            /// Applies a per-frame AddForce impulse to push passengers toward the platform's
            /// current velocity. More physically natural but can slip if the passenger's own
            /// controller overrides velocity directly each frame.
            /// </summary>
            Force,

            /// <summary>
            /// Parents the passenger's transform to this platform while they are on top,
            /// then restores their original parent when they leave. The simplest and most
            /// reliable method — the passenger moves with the platform automatically.
            /// </summary>
            Parent
        }

        // ── Mode ──────────────────────────────────────────────────────────────────

        [Header("Mode")]
        public MovementMode movementMode = MovementMode._2D;

        [Tooltip("Velocity  — direct velocity set (simple, passengers don't ride).\n" +
                 "Kinematic — MovePosition-based; passengers ride along correctly.\n" +
                 "Force     — AddForce each frame; object accelerates to target speed.")]
        public MovementType movementType = MovementType.Velocity;

        // ── Movement ──────────────────────────────────────────────────────────────

        [Header("Movement")]
        public Transform pointA;
        public Transform pointB;
        public float moveSpeed = 3f;

        [Tooltip("How close the object must get to a point before turning around.")]
        public float arrivalThreshold = 0.1f;

        [Tooltip("Force multiplier used in Force movement type.")]
        public float forceMultiplier = 5f;

        [Tooltip("When enabled, the object flips its X scale to face the direction of travel (2D). " +
                 "Disable for objects that should not mirror when changing direction.")]
        public bool flipDirectionWithMovement = true;

        [Tooltip("When enabled, the object rotates to face the direction of travel (3D). " +
                 "Disable for objects that should keep their original orientation.")]
        public bool rotateDirectionWithMovement = true;

        // ── Pause at Ends ─────────────────────────────────────────────────────────

        [Header("Pause at Ends")]
        [Tooltip("Time in seconds to wait at each patrol point before turning around.")]
        public float pauseDuration = 0f;

        // ── Passenger Carrying ────────────────────────────────────────────────────

        [Header("Passenger Carrying")]
        [Tooltip("When enabled, Rigidbody2D / Rigidbody objects standing on top of this " +
                 "platform are detected and carried along as it moves.")]
        public bool carryPassengers = false;

        [Tooltip("PositionDelta — offsets each passenger by the platform's exact displacement per frame.\n" +
                 "               Recommended: works correctly with DemoPlayerController.\n\n" +
                 "Force         — applies an impulse force to push passengers toward the platform velocity.\n" +
                 "               More physics-driven; may slip with controllers that override velocity.")]
        public PassengerCarryMode passengerCarryMode = PassengerCarryMode.PositionDelta;

        [Tooltip("Strength of the force applied to each passenger per frame (Force mode only).")]
        public float passengerCarryForce = 30f;

        [Tooltip("Only objects on these layers are considered passengers. Defaults to Everything.")]
        public LayerMask passengerLayers = ~0;

        // ── Animation ─────────────────────────────────────────────────────────────

        [Header("Animation")]
        public Animator animator;
        public AnimationClip idleClip;
        public AnimationClip walkClip;
        [Tooltip("Multiplier applied to the playback speed of all animation clips.")]
        public float animationSpeed = 1f;

        // ── Private ───────────────────────────────────────────────────────────────

        private Rigidbody rb;
        private Rigidbody2D rb2D;
        private Vector3 originalScale;

        private Transform currentTarget;
        private bool isPausing;
        private float pauseTimer;

        // Tracks whether we put the rigidbody into kinematic mode ourselves
        // so we can restore it if the type is changed at runtime.
        private bool wasKinematic2D;
        private bool wasKinematic3D;

        // Passenger carrying — position before this FixedUpdate's move, used to
        // compute the exact displacement to apply to each passenger.
        private Vector2 preMovePosition2D;
        private Vector3 preMovePosition3D;

        // Sets of rigidbodies currently in top-contact with this platform.
        private readonly HashSet<Rigidbody2D> passengers2D = new HashSet<Rigidbody2D>();
        private readonly HashSet<Rigidbody>   passengers3D = new HashSet<Rigidbody>();

        // Parent mode — tracks which passengers we have parented and their original parents.
        private readonly HashSet<Transform>              parentedPassengers    = new HashSet<Transform>();
        private readonly Dictionary<Transform, Transform> originalParents       = new Dictionary<Transform, Transform>();

        // Animation
        private AnimatorOverrideController overrideController;
        private bool hasAnimator;

        private const string IdleStateName = "Idle";
        private const string WalkStateName = "Walk";

        private static readonly int IdleStateHash = Animator.StringToHash(IdleStateName);
        private static readonly int WalkStateHash = Animator.StringToHash(WalkStateName);

        private enum AnimState { None, Idle, Walk }
        private AnimState currentAnimState = AnimState.None;

        // ─────────────────────────────────────────────────────────────────────────

        void Start()
        {
            originalScale = transform.localScale;

            if (movementMode == MovementMode._3D)
            {
                rb = GetComponent<Rigidbody>();
                if (rb == null)
                    Debug.LogError("DemoPatrolController: No Rigidbody found for 3D mode.", this);
            }
            else
            {
                rb2D = GetComponent<Rigidbody2D>();
                if (rb2D == null)
                    Debug.LogError("DemoPatrolController: No Rigidbody2D found for 2D mode.", this);
            }

            if (pointA == null || pointB == null)
            {
                Debug.LogError("DemoPatrolController: Point A and Point B must both be assigned.", this);
                enabled = false;
                return;
            }

            ApplyKinematicSetting();
            currentTarget = pointB;
            SetupAnimator();
        }

        void OnDestroy()
        {
            RestoreKinematicSetting();

            // Deparent any passengers still attached when this platform is destroyed.
            foreach (Transform passenger in parentedPassengers)
            {
                if (passenger == null) continue;
                Transform original;
                originalParents.TryGetValue(passenger, out original);
                passenger.SetParent(original, true);
            }
            parentedPassengers.Clear();
            originalParents.Clear();
        }

        void Update()
        {
            if (isPausing)
            {
                pauseTimer -= Time.deltaTime;
                if (pauseTimer <= 0f)
                    isPausing = false;

                StopMovement();
                SetAnimState(AnimState.Idle);
                return;
            }

            CheckArrival();
            UpdateAnimatorSpeed();
        }

        void FixedUpdate()
        {
            if (carryPassengers)
            {
                // Detect passengers via overlap sweep rather than collision callbacks.
                // Collision callbacks are unreliable when the platform uses SpriteSoftBody2D
                // because contacts occur on child soft-body nodes, not the root collider.
                DetectPassengers();

                if (passengerCarryMode == PassengerCarryMode.Parent)
                {
                    // Parent mode: sync parenting BEFORE the platform moves so the
                    // parented children are carried along with the transform automatically.
                    SyncPassengerParenting();
                }
                else
                {
                    // Snapshot position before movement for PositionDelta / Force modes.
                    preMovePosition2D = rb2D != null ? rb2D.position  : (Vector2)transform.position;
                    preMovePosition3D = rb   != null ? rb.position     : transform.position;
                }
            }

            if (!isPausing)
            {
                MoveTowardsTarget();
                SetAnimState(AnimState.Walk);
            }

            // After moving, carry passengers (PositionDelta / Force only — Parent mode is automatic).
            if (carryPassengers && passengerCarryMode != PassengerCarryMode.Parent)
                CarryPassengers();
        }

        // ── Movement ──────────────────────────────────────────────────────────────

        /// <summary>Configures kinematic state on the Rigidbody to match the chosen movement type.</summary>
        private void ApplyKinematicSetting()
        {
            bool shouldBeKinematic = movementType == MovementType.Kinematic;

            if (movementMode == MovementMode._2D && rb2D != null)
            {
                wasKinematic2D = rb2D.isKinematic;
                rb2D.isKinematic = shouldBeKinematic;
            }
            else if (movementMode == MovementMode._3D && rb != null)
            {
                wasKinematic3D = rb.isKinematic;
                rb.isKinematic = shouldBeKinematic;
            }
        }

        private void RestoreKinematicSetting()
        {
            if (movementMode == MovementMode._2D && rb2D != null)
                rb2D.isKinematic = wasKinematic2D;
            else if (movementMode == MovementMode._3D && rb != null)
                rb.isKinematic = wasKinematic3D;
        }

        private void MoveTowardsTarget()
        {
            Vector3 direction = (currentTarget.position - transform.position).normalized;

            if (movementMode == MovementMode._2D)
                Move2D(direction);
            else
                Move3D(direction);
        }

        private void Move2D(Vector3 direction)
        {
            if (rb2D == null) return;

            switch (movementType)
            {
                case MovementType.Velocity:
                    rb2D.linearVelocity = new Vector2(direction.x * moveSpeed, rb2D.linearVelocity.y);
                    break;

                case MovementType.Kinematic:
                    // MovePosition tells the solver where we want to be next frame.
                    // Dynamic bodies resting on this surface are pushed by the solver,
                    // so the player rides along without any extra scripts.
                    Vector2 nextPos2D = rb2D.position + new Vector2(direction.x * moveSpeed * Time.fixedDeltaTime, 0f);
                    rb2D.MovePosition(nextPos2D);
                    break;

                case MovementType.Force:
                    // Only push in the travel direction; don't fight existing velocity.
                    Vector2 currentVel = rb2D.linearVelocity;
                    float speedDiff    = direction.x * moveSpeed - currentVel.x;
                    rb2D.AddForce(new Vector2(speedDiff * forceMultiplier, 0f), ForceMode2D.Force);
                    break;
            }

            if (flipDirectionWithMovement)
                FlipScale2D(direction.x);
        }

        private void Move3D(Vector3 direction)
        {
            if (rb == null) return;

            switch (movementType)
            {
                case MovementType.Velocity:
                    rb.linearVelocity = new Vector3(
                        direction.x * moveSpeed,
                        rb.linearVelocity.y,
                        direction.z * moveSpeed
                    );
                    break;

                case MovementType.Kinematic:
                    Vector3 flatDir  = new Vector3(direction.x, 0f, direction.z);
                    Vector3 nextPos3D = rb.position + flatDir * moveSpeed * Time.fixedDeltaTime;
                    rb.MovePosition(nextPos3D);
                    break;

                case MovementType.Force:
                    Vector3 targetVel = new Vector3(direction.x * moveSpeed, 0f, direction.z * moveSpeed);
                    Vector3 velDiff   = targetVel - new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
                    rb.AddForce(velDiff * forceMultiplier, ForceMode.Force);
                    break;
            }

            // Face direction of travel in 3D
            if (rotateDirectionWithMovement)
            {
                Vector3 flatDirection = new Vector3(direction.x, 0f, direction.z);
                if (flatDirection.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(flatDirection);
                    rb.rotation = Quaternion.Slerp(rb.rotation, targetRotation, Time.fixedDeltaTime * 10f);
                }
            }
        }

        private void CheckArrival()
        {
            float distanceToTarget = movementMode == MovementMode._2D
                ? Mathf.Abs(transform.position.x - currentTarget.position.x)
                : Vector3.Distance(transform.position, currentTarget.position);

            if (distanceToTarget <= arrivalThreshold)
            {
                currentTarget = currentTarget == pointB ? pointA : pointB;

                if (pauseDuration > 0f)
                {
                    isPausing   = true;
                    pauseTimer  = pauseDuration;
                }
            }
        }

        private void StopMovement()
        {
            if (movementType == MovementType.Kinematic)
                return; // kinematic bodies don't need velocity zeroed

            if (movementMode == MovementMode._2D && rb2D != null)
                rb2D.linearVelocity = new Vector2(0f, rb2D.linearVelocity.y);
            else if (movementMode == MovementMode._3D && rb != null)
                rb.linearVelocity = new Vector3(0f, rb.linearVelocity.y, 0f);
        }

        private void FlipScale2D(float directionX)
        {
            if (directionX == 0f) return;
            float xScale = Mathf.Abs(originalScale.x);
            transform.localScale = new Vector3(
                directionX > 0f ? xScale : -xScale,
                originalScale.y,
                originalScale.z
            );
        }

        // ── Passenger Carrying ────────────────────────────────────────────────────

        /// <summary>
        /// Applies the platform's per-frame displacement to all tracked passengers.
        /// Called in FixedUpdate after the platform has already moved, so the delta
        /// reflects the real position change regardless of movement type.
        /// </summary>
        private void CarryPassengers()
        {
            if (movementMode == MovementMode._2D)
            {
                Vector2 currentPos = rb2D != null ? rb2D.position : (Vector2)transform.position;
                Vector2 delta      = currentPos - preMovePosition2D;

                // Nothing moved — skip to avoid zero-displacement MovePosition calls.
                if (delta.sqrMagnitude < 0.000001f)
                    return;

                passengers2D.RemoveWhere(p => p == null);

                foreach (Rigidbody2D passenger in passengers2D)
                {
                    if (passenger == null || passenger.isKinematic)
                        continue;

                    switch (passengerCarryMode)
                    {
                        case PassengerCarryMode.PositionDelta:
                            // Offset the passenger by the same horizontal displacement.
                            // MovePosition is applied by the physics solver so it stacks
                            // correctly on top of any velocity the passenger already has,
                            // including DemoPlayerController's direct linearVelocity set.
                            passenger.MovePosition(passenger.position + new Vector2(delta.x, 0f));
                            break;

                        case PassengerCarryMode.Force:
                            // Apply an impulse each FixedUpdate proportional to the gap
                            // between the platform's velocity and the passenger's velocity.
                            float platformVelX = delta.x / Time.fixedDeltaTime;
                            float velDiff      = platformVelX - passenger.linearVelocity.x;
                            passenger.AddForce(
                                new Vector2(velDiff * passengerCarryForce, 0f),
                                ForceMode2D.Force
                            );
                            break;
                    }
                }
            }
            else
            {
                Vector3 currentPos3D = rb != null ? rb.position : transform.position;
                Vector3 delta3D      = currentPos3D - preMovePosition3D;

                if (delta3D.sqrMagnitude < 0.000001f)
                    return;

                passengers3D.RemoveWhere(p => p == null);

                foreach (Rigidbody passenger in passengers3D)
                {
                    if (passenger == null || passenger.isKinematic)
                        continue;

                    switch (passengerCarryMode)
                    {
                        case PassengerCarryMode.PositionDelta:
                            passenger.MovePosition(passenger.position + new Vector3(delta3D.x, 0f, delta3D.z));
                            break;

                        case PassengerCarryMode.Force:
                            Vector3 platformVel3D = new Vector3(delta3D.x, 0f, delta3D.z) / Time.fixedDeltaTime;
                            Vector3 velDiff3D     = platformVel3D - new Vector3(passenger.linearVelocity.x, 0f, passenger.linearVelocity.z);
                            passenger.AddForce(velDiff3D * passengerCarryForce, ForceMode.Force);
                            break;
                    }
                }
            }
        }

        /// <summary>
        /// Sweeps a thin overlap box just above the platform's world-space top surface
        /// to find any Rigidbody resting on it. Works regardless of platform rotation
        /// and regardless of whether SpriteSoftBody2D is present, because it does not
        /// rely on collision callbacks firing on the root GameObject.
        /// </summary>
        private void DetectPassengers()
        {
            if (movementMode == MovementMode._2D)
            {
                Collider2D col = GetComponent<Collider2D>();
                Bounds b = col != null ? col.bounds : new Bounds(transform.position, Vector3.one);

                // Thin horizontal strip just above the platform's highest world-space point.
                Vector2 checkCenter = new Vector2(b.center.x, b.max.y + PassengerDetectOffset);
                Vector2 checkSize   = new Vector2(b.size.x * PassengerDetectWidthScale, PassengerDetectHeight);

                Collider2D[] hits = Physics2D.OverlapBoxAll(checkCenter, checkSize, 0f, passengerLayers);

                passengers2D.Clear();
                foreach (Collider2D hit in hits)
                {
                    // Exclude any collider that belongs to this platform's own hierarchy
                    // or is already parented to us (Parent mode).
                    if (hit.transform.IsChildOf(transform) || hit.transform == transform) continue;

                    Rigidbody2D passengerRb = hit.attachedRigidbody;
                    if (passengerRb == null || passengerRb.isKinematic) continue;

                    passengers2D.Add(passengerRb);
                }
            }
            else
            {
                Collider col = GetComponent<Collider>();
                Bounds b = col != null ? col.bounds : new Bounds(transform.position, Vector3.one);

                Vector3 checkCenter = new Vector3(b.center.x, b.max.y + PassengerDetectOffset, b.center.z);
                Vector3 halfExtents = new Vector3(
                    b.size.x * PassengerDetectWidthScale * 0.5f,
                    PassengerDetectHeight * 0.5f,
                    b.size.z * PassengerDetectWidthScale * 0.5f);

                Collider[] hits = Physics.OverlapBox(checkCenter, halfExtents, Quaternion.identity, passengerLayers);

                passengers3D.Clear();
                foreach (Collider hit in hits)
                {
                    if (hit.transform.IsChildOf(transform) || hit.transform == transform) continue;

                    Rigidbody passengerRb = hit.attachedRigidbody;
                    if (passengerRb == null || passengerRb.isKinematic) continue;

                    passengers3D.Add(passengerRb);
                }
            }
        }

        // Gap above the collider bounds before the passenger sweep starts.
        private const float PassengerDetectOffset     = 0.05f;
        // Thickness of the sweep zone — tall enough to catch the player even with some bounce.
        private const float PassengerDetectHeight     = 0.5f;
        // Slight inset so objects grazing the platform edges are not registered.
        private const float PassengerDetectWidthScale = 0.9f;

        /// <summary>
        /// Parents newly detected passengers to this platform transform and restores the
        /// original parent for any that have left the detection zone. Called every FixedUpdate
        /// before the platform moves so parented children are carried automatically.
        /// </summary>
        private void SyncPassengerParenting()
        {
            // Collect current passenger transforms from the detected rigidbody sets.
            var currentTransforms = new HashSet<Transform>();
            if (movementMode == MovementMode._2D)
            {
                foreach (Rigidbody2D rb in passengers2D)
                    if (rb != null) currentTransforms.Add(rb.transform);
            }
            else
            {
                foreach (Rigidbody rb in passengers3D)
                    if (rb != null) currentTransforms.Add(rb.transform);
            }

            // Parent any newly detected passengers.
            foreach (Transform passenger in currentTransforms)
            {
                if (parentedPassengers.Contains(passenger)) continue;

                originalParents[passenger] = passenger.parent;
                // worldPositionStays = true so the passenger doesn't jump on attach.
                passenger.SetParent(transform, true);
                parentedPassengers.Add(passenger);
            }

            // Deparent passengers that are no longer detected.
            var toRemove = new List<Transform>();
            foreach (Transform passenger in parentedPassengers)
            {
                if (passenger == null || currentTransforms.Contains(passenger)) continue;

                Transform original;
                originalParents.TryGetValue(passenger, out original);
                passenger.SetParent(original, true);
                originalParents.Remove(passenger);
                toRemove.Add(passenger);
            }
            foreach (Transform t in toRemove)
                parentedPassengers.Remove(t);
        }

        private void OnCollisionEnter2D(Collision2D collision)  { }
        private void OnCollisionStay2D(Collision2D collision)   { }
        private void OnCollisionExit2D(Collision2D collision)   { }
        private void OnCollisionEnter(Collision collision)      { }
        private void OnCollisionStay(Collision collision)       { }
        private void OnCollisionExit(Collision collision)       { }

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

            var overrides = new System.Collections.Generic.List<
                System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            overrideController.GetOverrides(overrides);

            for (int i = 0; i < overrides.Count; i++)
            {
                string clipName = overrides[i].Key?.name;
                if (clipName == IdleStateName && idleClip != null)
                    overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, idleClip);
                else if (clipName == WalkStateName && walkClip != null)
                    overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, walkClip);
            }

            overrideController.ApplyOverrides(overrides);
        }

        void SetAnimState(AnimState target)
        {
            if (!hasAnimator) return;
            if (target == currentAnimState) return;
            currentAnimState = target;
            animator.Play(target == AnimState.Walk ? WalkStateHash : IdleStateHash, 0);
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
            if (animator.runtimeAnimatorController != null)
                return animator.runtimeAnimatorController;
            Debug.LogError("DemoPatrolController: No Animator Controller assigned.", this);
            return null;
#endif
        }

#if UNITY_EDITOR
        UnityEditor.Animations.AnimatorController BuildEditorController()
        {
            var controller = new UnityEditor.Animations.AnimatorController();
            controller.name = "DemoPatrolAnimator_Runtime";
            controller.AddLayer("Base Layer");

            var stateMachine = controller.layers[0].stateMachine;

            var idlePlaceholder = new AnimationClip { name = IdleStateName };
            var walkPlaceholder = new AnimationClip { name = WalkStateName };

            var idleState = stateMachine.AddState(IdleStateName);
            var walkState = stateMachine.AddState(WalkStateName);

            idleState.motion = idlePlaceholder;
            walkState.motion = walkPlaceholder;

            stateMachine.defaultState = idleState;
            return controller;
        }
#endif

        // ── Gizmos ────────────────────────────────────────────────────────────────

        void OnDrawGizmos()
        {
            if (pointA == null || pointB == null) return;

            Gizmos.color = Color.cyan;
            Gizmos.DrawSphere(pointA.position, 0.15f);
            Gizmos.DrawSphere(pointB.position, 0.15f);
            Gizmos.DrawLine(pointA.position, pointB.position);
        }
    }
}
