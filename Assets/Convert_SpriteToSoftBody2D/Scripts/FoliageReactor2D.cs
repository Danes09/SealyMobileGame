using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Scripting.APIUpdating;

namespace RoundBoxGames.SpriteSoftBody2D
{
/// <summary>
/// Reacts to external objects overlapping the individual physics points of a soft-body
/// foliage, bush, or jello shape.
///
/// BURST (entry / exit):
///   Fires a local outward or inward impulse at each ring/lattice point the moment a new
///   collider first appears or disappears at that point.  Only the directly contacted point
///   and nearby neighbours within a spread radius are affected — never a global blast.
///   One burst per point per detection pass maximum, preventing impulse spam.
///   Approach mirrors BubbleFieldReactor2D.
///
/// CLING (while inside):
///   When an object's presence is confirmed over several frames, a TargetJoint2D is attached
///   to every nearby foliage point.  The joint target tracks the moving object each physics
///   step so points are elastically pulled along.  High damping removes oscillation entirely.
///   When the object exits, joints are destroyed and the spring network restores shape.
///   Approach mirrors DemoPinch2D.
///
/// Coordinates directly with SpriteSoftBody2D so detection and temporary joints stop while
/// the owning soft body is removed from physics simulation.
/// </summary>
[MovedFrom(true, sourceNamespace: "")]
[DefaultExecutionOrder(100)]
[AddComponentMenu("Soft Body 2D/Foliage Reactor 2D")]
public class FoliageReactor2D : MonoBehaviour
{
    private const int MinimumDetectionIntervalSteps = 1;
    private const int MaximumDetectionIntervalSteps = 8;
    private const int DefaultDetectionIntervalSteps = 2;
    private const string OuterPointsContainerName = "SoftBody_Points";
    private const string InnerPointsContainerName = "SoftBody_Lattice";
    private const string RestAnchorsContainerName = "SoftBody_RestAnchors";
    private const string LatticeRestContainerName = "SoftBody_LatticeRest";
    private const string ChainLinksContainerName = "SoftBody_ChainLinks";

    // ⚡ PERF FIX: single shared static buffer for the broad-phase gate. Never allocates.
    private static readonly Collider2D[] _broadPhaseBuf = new Collider2D[8];

    // ═══════════════════════════════════════════════════════════════════════════
    // Point Discovery
    // ═══════════════════════════════════════════════════════════════════════════

    [Header("Point Discovery")]
    [Tooltip("Auto-discover all Rigidbody2D children of this GameObject as foliage points.")]
    [SerializeField] private bool autoDiscoverChildren = true;

    [Tooltip("Explicit parent whose Rigidbody2D children are outer (outline) points. " +
             "Used whenever Prefer Explicit Point Parents is enabled, even if Auto Discover is also enabled.")]
    [SerializeField] private Transform outerPointsParent;

    [Tooltip("Explicit parent whose Rigidbody2D children are inner (lattice) points. " +
             "Used whenever Prefer Explicit Point Parents is enabled, even if Auto Discover is also enabled.")]
    [SerializeField] private Transform innerPointsParent;

    [Tooltip("Tag that marks a child as an outer point. " +
             "Classification by tag is only active when Outer Tag and Inner Tag are different. " +
             "If both tags are equal the parent hierarchy is used instead.")]
    [SerializeField] private string outerPointTag = string.Empty;

    [Tooltip("Tag that marks a child as an inner point. " +
             "Classification by tag is only active when Outer Tag and Inner Tag are different.")]
    [SerializeField] private string innerPointTag = string.Empty;

    // ═══════════════════════════════════════════════════════════════════════════
    // Bush Centre
    // ═══════════════════════════════════════════════════════════════════════════

    [Header("Bush Centre")]
    [Tooltip("Transform used as the bush centre for outward / inward burst direction. " +
             "Leave empty to use this object's own position.")]
    [SerializeField] private Transform bushCentre;

    // ═══════════════════════════════════════════════════════════════════════════
    // Per-Point Detection
    // ═══════════════════════════════════════════════════════════════════════════

    [Header("Per-Point Detection")]
    [Tooltip("World-space radius polled around every foliage point each physics step. " +
             "Set this to match (or slightly exceed) the CircleCollider2D radius of your physics points.")]
    [SerializeField] private float pointDetectionRadius = 0.3f;

    [Tooltip("Only objects on these layers trigger a reaction.")]
    [SerializeField] private LayerMask reactionLayers = ~0;

    [Tooltip("Ignore trigger colliders to avoid false reactions from sensors or gravity zones.")]
    [SerializeField] private bool ignoreTriggers = true;

    // ⚡ PERF FIX: broad-phase gate radius. Any collider within this radius of the
    // body's current centroid will trigger the per-point pass. Tune to bodyRadius + 1.
    [Tooltip("One broad-phase OverlapCircle runs at the body's live centroid before the " +
             "per-point loop. If nothing is within this radius, the per-point loop is skipped " +
             "entirely for that detection step. Set to roughly your soft-body radius + 1u.")]
    [SerializeField, Min(0.1f)] private float broadPhaseRadius = 3f;

    [Header("Performance Coordination")]
    [Tooltip("Associated SpriteSoftBody2D. Leave empty to find one on this GameObject automatically.")]
    [SerializeField] private SpriteSoftBody2D softBody;

    [Tooltip("Suspend all overlap queries, tracking, audio, and temporary cling joints while the associated soft body has put its physics to sleep.")]
    [SerializeField] private bool suspendWithSoftBodyOptimization = true;

    [Tooltip("Run point detection once every N physics steps while active. Two halves the query count with only a small interaction delay.")]
    [SerializeField, Range(MinimumDetectionIntervalSteps, MaximumDetectionIntervalSteps)]
    private int detectionIntervalSteps = DefaultDetectionIntervalSteps;

    [Tooltip("When explicit outer or inner point parents are assigned, use them even if Auto Discover Children is enabled. This prevents rest anchors and helper bodies from being polled.")]
    [SerializeField] private bool preferExplicitPointParents = true;

    [Tooltip("Consecutive physics frames an object must overlap at least one point before " +
             "cling joints are attached. Burst fires immediately on first contact per-point — " +
             "this only gates the cling.")]
    [SerializeField, Range(1, 10)] private int entryConfirmFrames = 2;

    [Tooltip("Consecutive physics frames an object must be absent from all points before " +
             "its cling joints are removed. Prevents spurious releases from micro-jitter.")]
    [SerializeField, Range(1, 10)] private int exitConfirmFrames = 3;

    // ═══════════════════════════════════════════════════════════════════════════
    // Entry Burst
    // ═══════════════════════════════════════════════════════════════════════════

    [Header("On Enter")]
    [Tooltip("Fire an outward impulse at each contacted point when a new collider first " +
             "touches it. Direction is away from the bush centre — exactly like BubbleFieldReactor2D.")]
    [SerializeField] private bool enableEntryEffect = true;

    [Tooltip("Peak impulse magnitude (N·s) at the directly contacted point. " +
             "Only the touched point and close neighbours are affected — not a global blast.")]
    [SerializeField] private float entryBurstForce = 0.8f;

    [Tooltip("World-space radius around the contacted point within which other foliage points " +
             "also receive a tapered version of the entry burst.")]
    [SerializeField] private float entrySpreadRadius = 0.5f;

    [Tooltip("Impulse multiplier for outer (ring/outline) points on entry.")]
    [SerializeField, Range(0f, 1f)] private float outerEntryStrength = 1f;

    [Tooltip("Impulse multiplier for inner (lattice) points on entry. " +
             "Usually weaker — the outline should part visibly, not the whole body.")]
    [SerializeField, Range(0f, 1f)] private float innerEntryStrength = 0.3f;

    // ═══════════════════════════════════════════════════════════════════════════
    // Exit Burst
    // ═══════════════════════════════════════════════════════════════════════════

    [Header("On Exit")]
    [Tooltip("Fire an inward snap-back impulse at each contacted point when the collider " +
             "first leaves it.")]
    [SerializeField] private bool enableExitEffect = true;

    [Tooltip("Peak impulse magnitude (N·s) at the snap-back point.")]
    [SerializeField] private float exitBurstForce = 0.5f;

    [Tooltip("World-space spread radius for the exit burst.")]
    [SerializeField] private float exitSpreadRadius = 0.5f;

    [Tooltip("Impulse multiplier for outer points on exit.")]
    [SerializeField, Range(0f, 1f)] private float outerExitStrength = 0.8f;

    [Tooltip("Impulse multiplier for inner points on exit.")]
    [SerializeField, Range(0f, 1f)] private float innerExitStrength = 0.15f;

    // ═══════════════════════════════════════════════════════════════════════════
    // Cling — While Inside
    // ═══════════════════════════════════════════════════════════════════════════

    [Header("Cling — While Inside")]
    [Tooltip("Attach TargetJoint2D springs to nearby foliage points once an object's presence " +
             "is confirmed. Joint targets follow the moving object so points elastically cling " +
             "to it. Removing the joints on exit lets the spring network restore shape cleanly " +
             "with no oscillation — same technique as DemoPinch2D.")]
    [SerializeField] private bool enableCling = true;

    [Tooltip("World-space radius from the entering object's position within which foliage " +
             "points receive a cling joint.")]
    [SerializeField] private float clingRadius = 0.8f;

    [Tooltip("Spring frequency of the TargetJoint2D. Lower = softer, more elastic foliage. " +
             "Higher = stiffer, more direct follow.")]
    [SerializeField] private float clingFrequency = 5f;

    [Tooltip("Damping ratio of the cling spring. Values near 1 = critically damped — " +
             "no oscillation or vibration.")]
    [SerializeField, Range(0f, 1f)] private float clingDamping = 0.9f;

    [Tooltip("Maximum force (N) the cling joint may exert per point. Caps how hard a " +
             "stiff spring can pull without destabilising the soft body.")]
    [SerializeField] private float maxClingForce = 40f;

    [Tooltip("A foliage point already displaced this far from its rest position will not " +
             "receive a new cling joint — prevents compounding deformation.")]
    [SerializeField] private float maxDisplacementFromRest = 0.5f;

    [Tooltip("When enabled, cling joints are only attached to inner (lattice) points. " +
             "Outer (ring/outline) points are left free so the bush silhouette can part " +
             "naturally while the interior drags along with the object.")]
    [SerializeField] private bool clingInnerPointsOnly = false;

    // ═══════════════════════════════════════════════════════════════════════════
    // Audio
    // ═══════════════════════════════════════════════════════════════════════════

    [Header("Audio")]
    [SerializeField] private AudioSource foliageAudioSource;
    [SerializeField] private AudioClip movementRustleLoop;
    [SerializeField, Range(0f, 1f)] private float movementRustleVolume = 1f;
    [SerializeField, Min(0f)] private float minimumRustleSpeed = 0.2f;
    [SerializeField] private AudioClip entrySound;
    [SerializeField, Range(0f, 1f)] private float entrySoundVolume = 1f;
    [SerializeField] private AudioClip exitSound;
    [SerializeField, Range(0f, 1f)] private float exitSoundVolume = 1f;
    [SerializeField, Min(0f)] private float oneShotCooldown = 0.1f;

    // ═══════════════════════════════════════════════════════════════════════════
    // Gizmos
    // ═══════════════════════════════════════════════════════════════════════════

    [Header("Gizmos")]
    [SerializeField] private bool showGizmos = true;

    // ═══════════════════════════════════════════════════════════════════════════
    // Internal Types
    // ═══════════════════════════════════════════════════════════════════════════

    private sealed class FoliagePoint
    {
        public Rigidbody2D Rb;
        public Vector2 RestPosition;
        public bool IsOuter;

        public HashSet<EntityId> PrevOverlap = new();
        public HashSet<EntityId> CurrOverlap = new();

        public Dictionary<EntityId, TargetJoint2D> ClingJoints = new();
        public Dictionary<EntityId, Vector2> ClingOffsets = new();
    }

    private sealed class TrackedObject
    {
        public Rigidbody2D Rb;
        public Vector2 LastKnownPos;
        public int FramesOverlapping;
        public int FramesAbsent;
        public bool EntryConfirmed;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // State
    // ═══════════════════════════════════════════════════════════════════════════

    private readonly List<FoliagePoint> _points = new();
    private readonly HashSet<Rigidbody2D> _ownRbs = new();
    private readonly Dictionary<EntityId, TrackedObject> _tracked = new();
    private readonly HashSet<EntityId> _seenNow = new();
    private readonly List<EntityId> _toRemove = new();
    private readonly Collider2D[] _overlapBuf = new Collider2D[32];

    private Transform _centre;
    private bool _movementRustlePlaying;
    private bool _isSuspendedBySoftBody;
    private int _detectionStepCounter;
    private float _originalFoliageAudioVolume = 1f;
    private bool _hasCapturedFoliageAudioVolume;
    private float _nextOneShotTime;

    // ⚡ PERF FIX: last computed centroid of live foliage points, refreshed on detection
    // steps. Used as the broad-phase query centre.
    private Vector2 _bodyCentroid;
    private bool _hasBodyCentroid;

    // ═══════════════════════════════════════════════════════════════════════════
    // Lifecycle
    // ═══════════════════════════════════════════════════════════════════════════

    private void Start()
    {
        _centre = bushCentre != null ? bushCentre : transform;
        if (softBody == null)
        {
            softBody = GetComponent<SpriteSoftBody2D>();
            if (softBody == null)
                softBody = GetComponentInParent<SpriteSoftBody2D>();
        }
        if (foliageAudioSource == null)
            foliageAudioSource = GetComponent<AudioSource>();
        RefreshPoints();
    }

    private void OnDisable()
    {
        ClearInteractionState();
        _isSuspendedBySoftBody = false;
        _detectionStepCounter = 0;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Public API
    // ═══════════════════════════════════════════════════════════════════════════

    public void RefreshPoints()
    {
        ClearInteractionState();
        _points.Clear();
        _ownRbs.Clear();
        _detectionStepCounter = 0;
        _hasBodyCentroid = false;

        bool hasExplicitPointParents = outerPointsParent != null || innerPointsParent != null;
        if (hasExplicitPointParents && preferExplicitPointParents)
        {
            AddFromParent(outerPointsParent, parentIsOuter: true);
            AddFromParent(innerPointsParent, parentIsOuter: false);
            return;
        }

        if (autoDiscoverChildren)
        {
            foreach (Rigidbody2D rb in GetComponentsInChildren<Rigidbody2D>(includeInactive: true))
            {
                if (!TryClassifyGeneratedSimulationPoint(rb, out bool isOuter)) continue;
                AddPoint(rb, isOuter);
            }
            return;
        }

        AddFromParent(outerPointsParent, parentIsOuter: true);
        AddFromParent(innerPointsParent, parentIsOuter: false);
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // FixedUpdate
    // ═══════════════════════════════════════════════════════════════════════════

    private void FixedUpdate()
    {
        bool shouldSuspend = suspendWithSoftBodyOptimization &&
                             softBody != null &&
                             softBody.IsPhysicsSleeping;
        if (shouldSuspend)
        {
            if (!_isSuspendedBySoftBody)
            {
                ClearInteractionState();
                _isSuspendedBySoftBody = true;
            }
            return;
        }

        if (_isSuspendedBySoftBody)
        {
            _isSuspendedBySoftBody = false;
            _detectionStepCounter = 0;
            ClearOverlapHistory();
        }

        if (_points.Count == 0) return;

        _detectionStepCounter++;
        int activeDetectionInterval = Mathf.Max(MinimumDetectionIntervalSteps, detectionIntervalSteps);
        if (_detectionStepCounter < activeDetectionInterval) return;
        _detectionStepCounter = 0;

        // ⚡ PERF FIX: refresh body centroid + run the broad-phase gate.
        // If nothing is nearby, skip the entire per-point OverlapCircle pass.
        if (!IsSomethingNearBody())
        {
            // Nothing nearby — but we still need to age existing tracked objects
            // so exit bursts and cling detach still fire when an object leaves.
            _toRemove.Clear();
            _seenNow.Clear();
            UpdateObjectTracking();
            foreach (EntityId key in _toRemove) _tracked.Remove(key);
            if (enableCling) UpdateClingJoints();
            return;
        }

        _seenNow.Clear();
        PollAndReact();

        _toRemove.Clear();
        UpdateMovementAudio();
        UpdateObjectTracking();
        foreach (EntityId key in _toRemove) _tracked.Remove(key);

        if (enableCling) UpdateClingJoints();
    }

    /// <summary>
    /// ⚡ PERF FIX: single OverlapCircle at the body's live centroid. Returns true when
    /// at least one external collider is inside the widened body radius. If false, the
    /// whole per-point query pass is skipped for this detection step.
    /// </summary>
    private bool IsSomethingNearBody()
    {
        // Refresh centroid from live point positions.
        Vector2 sum = Vector2.zero;
        int counted = 0;
        for (int i = 0; i < _points.Count; i++)
        {
            Rigidbody2D rb = _points[i].Rb;
            if (rb == null) continue;
            sum += rb.position;
            counted++;
        }
        if (counted == 0) return false;
        _bodyCentroid = sum / counted;
        _hasBodyCentroid = true;

        int hitCount = Physics2D.OverlapCircleNonAlloc(
            _bodyCentroid, broadPhaseRadius, _broadPhaseBuf, reactionLayers);

        for (int i = 0; i < hitCount; i++)
        {
            Collider2D col = _broadPhaseBuf[i];
            if (col == null) continue;
            if (ignoreTriggers && col.isTrigger) continue;
            Rigidbody2D colRb = col.attachedRigidbody;
            if (colRb != null && _ownRbs.Contains(colRb)) continue;
            return true;
        }
        return false;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Step 1 — Per-Point Detection + Local Burst
    // ═══════════════════════════════════════════════════════════════════════════

    private void PollAndReact()
    {
        foreach (FoliagePoint pt in _points)
        {
            if (pt.Rb == null || !pt.Rb.simulated || !pt.Rb.gameObject.activeInHierarchy)
            {
                pt.PrevOverlap.Clear();
                pt.CurrOverlap.Clear();
                continue;
            }

            pt.CurrOverlap.Clear();

            int hitCount = Physics2D.OverlapCircleNonAlloc(
                pt.Rb.position, pointDetectionRadius, _overlapBuf, reactionLayers);

            for (int i = 0; i < hitCount; i++)
            {
                Collider2D col = _overlapBuf[i];
                if (col == null) continue;
                if (ignoreTriggers && col.isTrigger) continue;

                Rigidbody2D colRb = col.attachedRigidbody;
                if (colRb != null && _ownRbs.Contains(colRb)) continue;

                EntityId id = GetId(col);
                pt.CurrOverlap.Add(id);
                _seenNow.Add(id);

                if (!_tracked.ContainsKey(id))
                {
                    Vector2 pos = colRb != null ? colRb.position : (Vector2)col.bounds.center;
                    _tracked[id] = new TrackedObject { Rb = colRb, LastKnownPos = pos };
                }
            }

            if (enableEntryEffect)
            {
                foreach (EntityId id in pt.CurrOverlap)
                {
                    if (!pt.PrevOverlap.Contains(id))
                    {
                        FireLocalBurst(pt, outward: true,
                                       entryBurstForce, entrySpreadRadius,
                                       outerEntryStrength, innerEntryStrength);
                        break;
                    }
                }
            }

            if (enableExitEffect)
            {
                foreach (EntityId id in pt.PrevOverlap)
                {
                    if (!pt.CurrOverlap.Contains(id))
                    {
                        FireLocalBurst(pt, outward: false,
                                       exitBurstForce, exitSpreadRadius,
                                       outerExitStrength, innerExitStrength);
                        break;
                    }
                }
            }

            (pt.PrevOverlap, pt.CurrOverlap) = (pt.CurrOverlap, pt.PrevOverlap);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Step 2 — Global Object Tracking
    // ═══════════════════════════════════════════════════════════════════════════

    private void UpdateObjectTracking()
    {
        foreach (KeyValuePair<EntityId, TrackedObject> kvp in _tracked)
        {
            TrackedObject obj = kvp.Value;

            if (_seenNow.Contains(kvp.Key))
            {
                obj.FramesAbsent = 0;
                obj.FramesOverlapping++;

                if (obj.Rb != null)
                    obj.LastKnownPos = obj.Rb.position;

                if (!obj.EntryConfirmed && obj.FramesOverlapping >= entryConfirmFrames)
                {
                    obj.EntryConfirmed = true;
                    PlayReactionOneShot(entrySound, entrySoundVolume);
                    if (enableCling && obj.Rb != null)
                        AttachClingJoints(kvp.Key, obj.LastKnownPos);
                }
            }
            else
            {
                obj.FramesOverlapping = 0;
                obj.FramesAbsent++;

                if (obj.FramesAbsent >= exitConfirmFrames)
                {
                    if (obj.EntryConfirmed)
                        PlayReactionOneShot(exitSound, exitSoundVolume);
                    DetachClingJoints(kvp.Key);
                    _toRemove.Add(kvp.Key);
                }
            }
        }
    }

    private void UpdateMovementAudio()
    {
        if (foliageAudioSource == null || movementRustleLoop == null)
        {
            StopMovementRustle();
            return;
        }

        float minimumSpeedSquared = minimumRustleSpeed * minimumRustleSpeed;
        bool hasMovingObject = false;
        foreach (KeyValuePair<EntityId, TrackedObject> kvp in _tracked)
        {
            TrackedObject trackedObject = kvp.Value;
            if (!trackedObject.EntryConfirmed || !_seenNow.Contains(kvp.Key) || trackedObject.Rb == null)
                continue;

            if (trackedObject.Rb.linearVelocity.sqrMagnitude < minimumSpeedSquared) continue;
            hasMovingObject = true;
            break;
        }

        if (hasMovingObject)
            StartMovementRustle();
        else
            StopMovementRustle();
    }

    private void StartMovementRustle()
    {
        if (_movementRustlePlaying || foliageAudioSource == null || movementRustleLoop == null) return;

        if (!_hasCapturedFoliageAudioVolume)
        {
            _originalFoliageAudioVolume = foliageAudioSource.volume;
            _hasCapturedFoliageAudioVolume = true;
        }

        foliageAudioSource.clip = movementRustleLoop;
        foliageAudioSource.loop = true;
        foliageAudioSource.volume = movementRustleVolume;
        foliageAudioSource.Play();
        _movementRustlePlaying = true;
    }

    private void StopMovementRustle()
    {
        if (!_movementRustlePlaying) return;

        if (foliageAudioSource != null)
        {
            foliageAudioSource.Stop();
            foliageAudioSource.loop = false;
            foliageAudioSource.clip = null;
            if (_hasCapturedFoliageAudioVolume)
                foliageAudioSource.volume = _originalFoliageAudioVolume;
        }
        _movementRustlePlaying = false;
    }

    private void PlayReactionOneShot(AudioClip clip, float volume)
    {
        if (foliageAudioSource == null || clip == null || Time.time < _nextOneShotTime) return;

        foliageAudioSource.PlayOneShot(clip, volume);
        _nextOneShotTime = Time.time + oneShotCooldown;
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Step 3 — TargetJoint2D Cling
    // ═══════════════════════════════════════════════════════════════════════════

    private void AttachClingJoints(EntityId objectId, Vector2 objectPos)
    {
        foreach (FoliagePoint pt in _points)
        {
            if (pt.Rb == null || !pt.Rb.simulated || pt.Rb.bodyType != RigidbodyType2D.Dynamic) continue;
            if (pt.ClingJoints.ContainsKey(objectId)) continue;
            if (clingInnerPointsOnly && pt.IsOuter) continue;

            float dist = Vector2.Distance(pt.Rb.position, objectPos);
            if (dist > clingRadius) continue;

            if (Vector2.Distance(pt.Rb.position, pt.RestPosition) >= maxDisplacementFromRest) continue;

            Vector2 offset = pt.Rb.position - objectPos;

            TargetJoint2D joint = pt.Rb.gameObject.AddComponent<TargetJoint2D>();
            joint.autoConfigureTarget = false;
            joint.target = pt.Rb.position;
            joint.frequency = clingFrequency;
            joint.dampingRatio = clingDamping;
            joint.maxForce = maxClingForce;

            pt.ClingJoints[objectId] = joint;
            pt.ClingOffsets[objectId] = offset;
        }
    }

    /// <summary>
    /// ⚡ PERF FIX: iterate points and their cling-joint dictionaries instead of the
    /// full tracked × points cross-product. Most points have zero cling joints, so
    /// this is O(active cling joints) instead of O(tracked × points).
    /// </summary>
    private void UpdateClingJoints()
    {
        for (int pi = 0; pi < _points.Count; pi++)
        {
            FoliagePoint pt = _points[pi];
            if (pt.ClingJoints.Count == 0) continue;

            // Snapshot keys into a reusable list to avoid modifying the dictionary
            // while iterating if a joint ends up null.
            _toRemove.Clear();
            foreach (var kvp in pt.ClingJoints)
            {
                EntityId objectId = kvp.Key;
                TargetJoint2D joint = kvp.Value;

                if (joint == null)
                {
                    _toRemove.Add(objectId);
                    continue;
                }

                if (!_tracked.TryGetValue(objectId, out TrackedObject obj)) continue;
                if (obj.Rb == null || !obj.EntryConfirmed) continue;

                joint.target = obj.Rb.position + pt.ClingOffsets[objectId];
            }

            for (int r = 0; r < _toRemove.Count; r++)
            {
                pt.ClingJoints.Remove(_toRemove[r]);
                pt.ClingOffsets.Remove(_toRemove[r]);
            }
        }
    }

    private void DetachClingJoints(EntityId objectId)
    {
        foreach (FoliagePoint pt in _points)
        {
            if (pt.ClingJoints.TryGetValue(objectId, out TargetJoint2D joint))
            {
                if (joint != null) Destroy(joint);
                pt.ClingJoints.Remove(objectId);
                pt.ClingOffsets.Remove(objectId);
            }
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Burst Helper — LOCAL
    // ═══════════════════════════════════════════════════════════════════════════

    private void FireLocalBurst(FoliagePoint sourcePt, bool outward,
                                 float force, float spreadRadius,
                                 float outerMult, float innerMult)
    {
        Vector2 centrePos = (Vector2)_centre.position;
        Vector2 sourcePos = sourcePt.Rb.position;

        foreach (FoliagePoint pt in _points)
        {
            if (pt.Rb == null || !pt.Rb.simulated || pt.Rb.bodyType != RigidbodyType2D.Dynamic) continue;

            float distFromSource = Vector2.Distance(pt.Rb.position, sourcePos);

            bool isSource = pt == sourcePt;
            if (!isSource && distFromSource > spreadRadius) continue;

            Vector2 radial = pt.Rb.position - centrePos;
            Vector2 dir = radial.sqrMagnitude > 0.0001f
                ? radial.normalized
                : Vector2.up;
            if (!outward) dir = -dir;

            float falloff = isSource ? 1f : (1f - distFromSource / spreadRadius);
            float mult = pt.IsOuter ? outerMult : innerMult;

            pt.Rb.AddForce(dir * (force * falloff * mult), ForceMode2D.Impulse);
        }
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Discovery Helpers
    // ═══════════════════════════════════════════════════════════════════════════

    private void ClearInteractionState()
    {
        foreach (FoliagePoint point in _points)
        {
            foreach (TargetJoint2D joint in point.ClingJoints.Values)
            {
                if (joint != null) Destroy(joint);
            }

            point.ClingJoints.Clear();
            point.ClingOffsets.Clear();
            point.PrevOverlap.Clear();
            point.CurrOverlap.Clear();
        }

        _tracked.Clear();
        _seenNow.Clear();
        _toRemove.Clear();
        StopMovementRustle();
    }

    private void ClearOverlapHistory()
    {
        foreach (FoliagePoint point in _points)
        {
            point.PrevOverlap.Clear();
            point.CurrOverlap.Clear();
        }

        _seenNow.Clear();
    }

    private FoliagePoint BuildPoint(Rigidbody2D rb, bool parentIsOuter)
    {
        return new FoliagePoint
        {
            Rb = rb,
            RestPosition = rb.position,
            IsOuter = ClassifyPoint(rb.gameObject, parentIsOuter),
        };
    }

    private void AddFromParent(Transform parent, bool parentIsOuter)
    {
        if (parent == null) return;
        foreach (Rigidbody2D rb in parent.GetComponentsInChildren<Rigidbody2D>(includeInactive: true))
            AddPoint(rb, parentIsOuter);
    }

    private void AddPoint(Rigidbody2D rb, bool parentIsOuter)
    {
        if (rb == null || !_ownRbs.Add(rb)) return;
        _points.Add(BuildPoint(rb, parentIsOuter));
    }

    private bool TryClassifyGeneratedSimulationPoint(Rigidbody2D rb, out bool isOuter)
    {
        isOuter = false;
        if (rb == null) return false;

        if (softBody != null && softBody.PhysicsPoints != null)
        {
            GameObject[] physicsPoints = softBody.PhysicsPoints;
            for (int i = 0; i < physicsPoints.Length; i++)
            {
                if (physicsPoints[i] != rb.gameObject) continue;
                isOuter = true;
                return true;
            }
        }

        Transform current = rb.transform.parent;
        while (current != null && current != transform)
        {
            if (current.name == OuterPointsContainerName)
            {
                isOuter = true;
                return true;
            }

            if (current.name == InnerPointsContainerName)
            {
                isOuter = false;
                return true;
            }

            if (current.name == RestAnchorsContainerName ||
                current.name == LatticeRestContainerName ||
                current.name == ChainLinksContainerName)
            {
                return false;
            }

            current = current.parent;
        }

        return false;
    }

    private bool ClassifyPoint(GameObject go, bool parentIsOuter)
    {
        bool outerSet = !string.IsNullOrEmpty(outerPointTag);
        bool innerSet = !string.IsNullOrEmpty(innerPointTag);
        bool distinct = outerSet && innerSet && outerPointTag != innerPointTag;

        if (distinct)
        {
            if (go.CompareTag(outerPointTag)) return true;
            if (go.CompareTag(innerPointTag)) return false;
        }
        else if (outerSet && !innerSet && go.CompareTag(outerPointTag))
        {
            return true;
        }
        else if (innerSet && !outerSet && go.CompareTag(innerPointTag))
        {
            return false;
        }

        return parentIsOuter;
    }

    private static EntityId GetId(Collider2D col)
    {
        Rigidbody2D rb = col.attachedRigidbody;
        return rb != null ? rb.GetEntityId() : col.GetEntityId();
    }

    // ═══════════════════════════════════════════════════════════════════════════
    // Gizmos
    // ═══════════════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
    private void OnDrawGizmosSelected()
    {
        if (!showGizmos) return;

        if (_points.Count > 0)
        {
            foreach (FoliagePoint pt in _points)
            {
                if (pt.Rb == null) continue;

                Gizmos.color = pt.IsOuter
                    ? new Color(1f, 0.5f, 0.1f, 0.6f)
                    : new Color(0.3f, 0.7f, 1f, 0.5f);

                Gizmos.DrawWireSphere(pt.Rb.position, pointDetectionRadius);

                Gizmos.color = new Color(1f, 1f, 1f, 0.2f);
                Gizmos.DrawWireSphere(pt.RestPosition, 0.04f);
            }

            // Broad-phase gate visualization
            if (_hasBodyCentroid)
            {
                Gizmos.color = new Color(0.3f, 1f, 0.6f, 0.35f);
                Gizmos.DrawWireSphere(_bodyCentroid, broadPhaseRadius);
            }
            return;
        }

        Gizmos.color = new Color(1f, 0.85f, 0.2f, 0.5f);
        foreach (Rigidbody2D rb in GetComponentsInChildren<Rigidbody2D>(includeInactive: true))
        {
            if (rb == null) continue;
            Gizmos.DrawWireSphere(rb.position, pointDetectionRadius);
        }
    }
#endif
}
}