using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Procedural puppet animation for the enemy penguin.
/// Replaces sprite-frame throw animation with bone/part rotations and (optionally)
/// an IK target drive for the throwing arm. Keeps the same public throw API as
/// EnemyThrowArmIK2D so it can be used by EnemyRangedAttack or by ObjectSpawner.
/// </summary>
[DisallowMultipleComponent]
public class PenguinPuppetManager : MonoBehaviour
{
    public enum SolverMode { DirectBoneRotation, DriveIKTargets }
    public enum ThrowPoseMode { FixedOffsets, AimBased }
    public enum FacingSource { LocalScaleX, FixedRight, FixedLeft, ExplicitSign }
    public enum MidCurveFrame { WorldUp, ThrowPerp, None }

    private enum ThrowState { Idle, Windup, WindupHold, Release, Return }

    private struct BodyPose
    {
        public float arm, shield, bodyLean, headTilt, legShift, tail;

        public static BodyPose Lerp(BodyPose a, BodyPose b, float t)
        {
            return new BodyPose
            {
                arm = Mathf.LerpUnclamped(a.arm, b.arm, t),
                shield = Mathf.LerpUnclamped(a.shield, b.shield, t),
                bodyLean = Mathf.LerpUnclamped(a.bodyLean, b.bodyLean, t),
                headTilt = Mathf.LerpUnclamped(a.headTilt, b.headTilt, t),
                legShift = Mathf.LerpUnclamped(a.legShift, b.legShift, t),
                tail = Mathf.LerpUnclamped(a.tail, b.tail, t),
            };
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Rig references
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Rig References")]
    [Tooltip("Stable body transform used for facing/aim math. Defaults to this transform.")]
    public Transform throwAnchor;

    [Tooltip("Optional purely-visual root (e.g. 'Puppet Sprite Manager') that leans and can be used " +
             "for global squash. Do NOT assign a transform that also holds health bars or colliders " +
             "unless you are sure you want them to rotate/scale.")]
    public Transform bodyRoot;

    [Tooltip("Main torso sprite (Penguin_Short_Full_Body). Used for lean/breathing when bodyRoot is not set.")]
    public Transform body;

    public Transform head;
    [Tooltip("Throwing arm (Penguin_Short_LeftWing).")]
    public Transform leftWing;
    [Tooltip("Shield arm (Penguin_Short_RightWing).")]
    public Transform rightWing;
    public Transform leftLeg;
    public Transform rightLeg;
    public Transform tailFin;
    public Transform foot;

    [Tooltip("IK target driving the throw arm via LimbSolver2D. Used in DriveIKTargets mode.")]
    public Transform throwArmIKTarget;

    [Tooltip("Optional visual root for squash & stretch. If null, the torso sprite is used.")]
    public Transform squashRoot;

    // ─────────────────────────────────────────────────────────────────────────
    //  Integration
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Throw Trigger Integration (optional)")]
    [Tooltip("Optional ObjectSpawner that throws crates. Auto-found under the root if left empty.")]
    public ObjectSpawner crateSpawner;

    [Tooltip("When enabled, the crate spawner is asked to spawn a crate at the release snap.")]
    public bool autoTriggerCrateSpawnerOnRelease = false;

    [Tooltip("Optional visual of the crate held in the hand (the 'Crate' child). " +
             "Hidden during release/return if hideHeldCrateDuringRelease is enabled.")]
    public Transform heldCrateVisual;
    public bool hideHeldCrateDuringRelease = true;

    [Tooltip("Optional: reparent the held crate to the carry point at Start so it follows the hand.")]
    public bool reparentHeldCrateToCarryPoint = false;
    public Transform heldCrateCarryPoint;

    [Header("Auto Throw Cycle (optional, replaces Animator timing)")]
    [Tooltip("When enabled, the puppet manager drives the whole throw rhythm itself. " +
             "Disable the ObjectSpawner component so its own coroutine does not double-throw.")]
    public bool autoDriveThrowCycle = false;
    public float minThrowInterval = 1.5f;
    public float maxThrowInterval = 3.0f;
    public float autoWindupDuration = 0.4f;

    // ─────────────────────────────────────────────────────────────────────────
    //  Solver / facing
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Solver Mode")]
    [Tooltip("DirectBoneRotation: rotate the wing sprite directly. Disable any LimbSolver2D on the arm.\n" +
             "DriveIKTargets: move throwArmIKTarget and let an IK solver move the arm.")]
    public SolverMode solverMode = SolverMode.DirectBoneRotation;

    [Header("Facing")]
    public FacingSource facingSource = FacingSource.LocalScaleX;
    public int explicitFacingSign = 1;

    // ─────────────────────────────────────────────────────────────────────────
    //  Direct bone throw poses
    // ─────────────────────────────────────────────────────────────────────────

    [Header("DirectBoneRotation — Throw Arm Angles (local Z degrees)")]
    public float windupArmAngle = -75f;
    public float releaseArmAngle = 35f;

    [Header("Body Pose Offsets (local Z degrees)")]
    public float windupBodyLean = -10f;
    public float releaseBodyLean = 12f;
    public float windupHeadTilt = -12f;
    public float releaseHeadTilt = 14f;
    public float windupShieldAngle = 16f;
    public float releaseShieldAngle = -20f;
    public float windupLegShift = -5f;
    public float releaseLegShift = 7f;
    public float windupTailAngle = 10f;
    public float releaseTailAngle = -12f;

    // ─────────────────────────────────────────────────────────────────────────
    //  IK throw poses (reference style)
    // ─────────────────────────────────────────────────────────────────────────

    [Header("IK Throw Poses (DriveIKTargets)")]
    public ThrowPoseMode ikThrowPoseMode = ThrowPoseMode.AimBased;
    public bool useFacingForAim = false;
    public Vector2 fixedWindupOffset = new Vector2(-0.35f, 0.55f);
    public Vector2 fixedReleaseOffset = new Vector2(0.55f, 0.15f);
    public Vector2 aimCentreOffset = Vector2.zero;
    [Min(0f)] public float aimWindupBackDistance = 0.45f;
    public float aimWindupPerpOffset = 0.25f;
    [Min(0f)] public float aimReleaseForwardDistance = 0.55f;
    public float aimReleasePerpOffset = 0.05f;
    public Vector2 aimMidControlOffset = new Vector2(0f, 0.35f);
    public MidCurveFrame aimMidCurveFrame = MidCurveFrame.WorldUp;
    [Min(0f)] public float aimMaxReachRadius = 1.2f;
    public bool useBezierRelease = true;

    // ─────────────────────────────────────────────────────────────────────────
    //  Timing
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Timing")]
    [Min(0.01f)] public float defaultWindupDuration = 0.4f;
    public AnimationCurve windupCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [Range(0.02f, 0.4f)] public float releaseSnapDuration = 0.08f;
    public AnimationCurve releaseCurve = new AnimationCurve(
        new Keyframe(0f, 0f, 0f, 3f),
        new Keyframe(1f, 1f, 0f, 0f));
    public float returnDuration = 0.35f;
    public AnimationCurve returnCurve = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Rest Pose")]
    public bool maintainRestWhenIdle = true;
    [Range(1, 10)] public int restCaptureDelayFrames = 1;

    // ─────────────────────────────────────────────────────────────────────────
    //  Idle / waddle
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Idle Animation")]
    public bool enableIdle = true;
    public float idleBreathFrequency = 1.6f;
    public float idleBreathScale = 0.02f;
    public float idleHeadSwayAngle = 3f;
    public float idleHeadSwayFrequency = 1.2f;
    public float idleWingSwayAngle = 4f;
    public float idleWingSwayFrequency = 1.5f;
    public float idleLegShiftAngle = 1.5f;
    public float idleLegShiftFrequency = 1.1f;
    public float idleTailSwayAngle = 4f;
    public float idleTailSwayFrequency = 1.3f;

    [Header("Walk / Waddle (position-detected)")]
    public bool enableWaddle = true;
    public float waddleSpeedThreshold = 0.15f;
    public float waddleFrequency = 7f;
    public float waddleBobScale = 0.05f;
    public float waddleBodyRoll = 7f;
    public float waddleLegSwing = 18f;
    public float waddleWingFlap = 12f;

    // ─────────────────────────────────────────────────────────────────────────
    //  Hit / stun / squash
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Hit Reaction")]
    public float hitRecoilAngle = 14f;
    public float hitRecoilDecay = 9f;
    public float hitSquashAmount = 0.12f;

    [Header("Stun / Exhaustion")]
    public float stunHeadDroop = -22f;
    public float stunWingDroop = 30f;
    public float stunBodySlump = -8f;
    public float stunTailDroop = 12f;
    public float stunTwitchAmplitude = 2.5f;

    [Header("Squash & Stretch")]
    public float squashStiffness = 150f;
    public float squashDamping = 16f;
    public float maxSquash = 0.35f;
    public float releaseStretchImpulse = -0.14f;

    // ─────────────────────────────────────────────────────────────────────────
    //  Events
    // ─────────────────────────────────────────────────────────────────────────

    [Header("Events")]
    public UnityEvent OnWindupStarted;
    public UnityEvent OnReleaseSnap;
    public UnityEvent OnThrowFinished;
    public UnityEvent OnHit;

    // ─────────────────────────────────────────────────────────────────────────
    //  Runtime state
    // ─────────────────────────────────────────────────────────────────────────

    private ThrowState _state = ThrowState.Idle;
    private float _stateTimer;
    private float _stateDuration;
    private BodyPose _poseStart;
    private BodyPose _poseEnd;
    private BodyPose _currentPose;
    private Vector3 _ikStart;
    private bool _autoReleaseAfterWindup;
    private bool _throwDirectionLocked;
    private Vector2 _throwDirection = Vector2.right;

    // Saved, so that a copy of a penguin that is moving (waves, crowds) keeps the calm pose and not the pose of that moment.
    [SerializeField, HideInInspector] private bool _localRestCaptured;
    [SerializeField, HideInInspector] private Quaternion _headRest, _leftWingRest, _rightWingRest, _leftLegRest, _rightLegRest, _tailRest, _footRest;
    [SerializeField, HideInInspector] private Quaternion _leanRest;
    [SerializeField, HideInInspector] private Vector3 _squashRestScale, _squashRestPos;

    private bool _ikRestCaptured;
    private int _ikRestFramesRemaining;
    private Vector3 _ikRestLocalOffset;

    private float _idleWeight = 1f;
    private float _stunTimeLeft;
    private float _stunWeight;
    private float _hitOffset;
    private float _squash;
    private float _squashVelocity;

    private Vector3 _lastPos;
    private float _smoothedSpeed;
    private float _walkWeight;
    private float _waddlePhase;
    private float _waddleRoll, _waddleLegL, _waddleLegR, _waddleWing, _waddleBob;

    private float _autoCycleTimer;

    // ─────────────────────────────────────────────────────────────────────────
    //  Public state
    // ─────────────────────────────────────────────────────────────────────────

    public bool IsThrowing => _state != ThrowState.Idle;
    public bool IsStunned => _stunTimeLeft > 0f;
    public bool RestCaptured => _localRestCaptured && _ikRestCaptured;
    public float DefaultWindupDuration => Mathf.Max(0.01f, defaultWindupDuration);
    public float ReleaseSnapDuration => Mathf.Max(0.02f, releaseSnapDuration);
    public float ReturnDuration => Mathf.Max(0.01f, returnDuration);
    public Vector2 CurrentThrowDirection => _throwDirection;

    private Transform LeanTarget => bodyRoot != null ? bodyRoot : body;
    private Transform SquashTarget => squashRoot != null ? squashRoot : body;

    private Vector2 EffectiveDirection
    {
        get
        {
            if (useFacingForAim) return new Vector2(GetFacingSign(), 0f);
            if (_throwDirectionLocked) return _throwDirection;
            return new Vector2(GetFacingSign(), 0f);
        }
    }

    private BodyPose WindupPose => new BodyPose
    {
        arm = windupArmAngle,
        shield = windupShieldAngle,
        bodyLean = windupBodyLean,
        headTilt = windupHeadTilt,
        legShift = windupLegShift,
        tail = windupTailAngle
    };

    private BodyPose ReleasePose => new BodyPose
    {
        arm = releaseArmAngle,
        shield = releaseShieldAngle,
        bodyLean = releaseBodyLean,
        headTilt = releaseHeadTilt,
        legShift = releaseLegShift,
        tail = releaseTailAngle
    };

    // ─────────────────────────────────────────────────────────────────────────
    //  Lifecycle
    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (throwAnchor == null) throwAnchor = transform;

        if (crateSpawner == null && transform.root != null)
            crateSpawner = transform.root.GetComponentInChildren<ObjectSpawner>();

        CaptureLocalRest();
        _ikRestFramesRemaining = Mathf.Max(1, restCaptureDelayFrames);
    }

    private void OnEnable()
    {
        _lastPos = transform.position;
        _smoothedSpeed = 0f;
        _walkWeight = 0f;
        _stunTimeLeft = 0f;
        _stunWeight = 0f;
        _hitOffset = 0f;
        _squash = 0f;
        _squashVelocity = 0f;
        _state = ThrowState.Idle;
        _currentPose = default;
        _throwDirectionLocked = false;
        _autoReleaseAfterWindup = false;
        _autoCycleTimer = Random.Range(minThrowInterval, maxThrowInterval);
        SetHeldCrateVisible(true);
    }

    private void Start()
    {
        _lastPos = transform.position;

        if (autoDriveThrowCycle)
            _autoCycleTimer = Random.Range(minThrowInterval, maxThrowInterval);

        if (reparentHeldCrateToCarryPoint && heldCrateVisual != null && heldCrateCarryPoint != null)
            ReparentHeldCrate();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        if (_stunTimeLeft > 0f) _stunTimeLeft -= dt;
        _stunWeight = Mathf.MoveTowards(_stunWeight, _stunTimeLeft > 0f ? 1f : 0f, dt * 5f);
        _idleWeight = Mathf.MoveTowards(_idleWeight, (_state == ThrowState.Idle && _stunTimeLeft <= 0f) ? 1f : 0f, dt * 5f);
        _hitOffset = Mathf.Lerp(_hitOffset, 0f, 1f - Mathf.Exp(-hitRecoilDecay * dt));

        UpdateSquashSpring(dt);
        UpdateWaddle(dt);
        UpdateAutoCycle(dt);
        UpdateThrowState(dt);
        UpdateIKTargetPosition();
    }

    private void LateUpdate()
    {
        if (_ikRestFramesRemaining > 0)
        {
            _ikRestFramesRemaining--;
            if (_ikRestFramesRemaining == 0)
                CaptureIKRest();
        }

        if (!_localRestCaptured) return;
        ApplyPose();
    }

    private void OnDisable()
    {
        if (!_localRestCaptured) return;

        SnapToRest();
        ResetTransformsToRest();
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Public API (mirrors EnemyThrowArmIK2D + extras)
    // ─────────────────────────────────────────────────────────────────────────

    public void SetThrowDirection(Vector2 worldDirection, bool force = false)
    {
        if (_throwDirectionLocked && !force) return;
        if (worldDirection.sqrMagnitude < 0.0001f) return;
        _throwDirection = worldDirection.normalized;
    }

    public void SetFacingSign(int sign)
    {
        facingSource = FacingSource.ExplicitSign;
        explicitFacingSign = sign >= 0 ? 1 : -1;
    }

    public void PlayWindup(float duration)
    {
        EnsureIKRestCaptured();

        _state = ThrowState.Windup;
        _stateTimer = 0f;
        _stateDuration = duration > 0f ? duration : DefaultWindupDuration;
        _poseStart = _currentPose;
        _poseEnd = WindupPose;
        _ikStart = throwArmIKTarget != null ? throwArmIKTarget.position : Vector3.zero;
        _throwDirectionLocked = true;
        _autoReleaseAfterWindup = false;

        SetHeldCrateVisible(true);
        OnWindupStarted?.Invoke();
    }

    /// <summary>Plays wind-up and automatically snaps to release when the wind-up ends.</summary>
    public void PlayWindupAndRelease(float windupDuration)
    {
        PlayWindup(windupDuration);
        _autoReleaseAfterWindup = true;
    }

    public void PlayRelease()
    {
        EnsureIKRestCaptured();
        _autoReleaseAfterWindup = false;
        _throwDirectionLocked = true;
        BeginRelease();
    }

    public void ResetPose()
    {
        BeginReturn(releaseJustFinished: false);
    }

    public void SnapToRest()
    {
        _state = ThrowState.Idle;
        _stateTimer = 0f;
        _currentPose = default;
        _throwDirectionLocked = false;
        _autoReleaseAfterWindup = false;

        if (solverMode == SolverMode.DriveIKTargets && throwArmIKTarget != null && _ikRestCaptured)
            throwArmIKTarget.position = GetRestWorldPosition();

        SetHeldCrateVisible(true);
    }

    /// <summary>Local X component of the incoming hit direction. Positive = from local right.</summary>
    public void PlayHitReaction(float localHitDirX)
    {
        float dir = Mathf.Abs(localHitDirX) < 0.0001f ? 1f : Mathf.Sign(localHitDirX);
        _hitOffset += -dir * hitRecoilAngle;
        _squashVelocity += hitSquashAmount * 12f;
        OnHit?.Invoke();
    }

    /// <summary>World-space direction the hit is travelling in.</summary>
    public void PlayHitReactionWorld(Vector2 worldHitDirection)
    {
        Transform t = throwAnchor != null ? throwAnchor : transform;
        float localX = Vector2.Dot(worldHitDirection.normalized, t.right);
        PlayHitReaction(localX);
    }

    public void PlayStun(float duration)
    {
        _stunTimeLeft = Mathf.Max(_stunTimeLeft, duration);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  State machine
    // ─────────────────────────────────────────────────────────────────────────

    private void BeginRelease()
    {
        ThrowState prev = _state;

        _state = ThrowState.Release;
        _stateTimer = 0f;
        _stateDuration = ReleaseSnapDuration;
        _poseStart = _currentPose;
        _poseEnd = ReleasePose;

        if (throwArmIKTarget != null)
        {
            _ikStart = (prev == ThrowState.Windup || prev == ThrowState.WindupHold)
                ? GetWindupWorldPosition()
                : throwArmIKTarget.position;
        }
    }

    private void BeginReturn(bool releaseJustFinished)
    {
        ThrowState prev = _state;

        _state = ThrowState.Return;
        _stateTimer = 0f;
        _stateDuration = ReturnDuration;
        _poseStart = _currentPose;
        _poseEnd = default;

        if (throwArmIKTarget != null)
        {
            _ikStart = (releaseJustFinished && prev == ThrowState.Release)
                ? GetReleaseWorldPosition()
                : throwArmIKTarget.position;
        }
    }

    private void UpdateThrowState(float dt)
    {
        switch (_state)
        {
            case ThrowState.Windup:
                {
                    _stateTimer += dt;
                    float k = windupCurve.Evaluate(_stateDuration > 0f
                        ? Mathf.Clamp01(_stateTimer / _stateDuration) : 1f);
                    _currentPose = BodyPose.Lerp(_poseStart, _poseEnd, k);

                    if (_stateTimer >= _stateDuration)
                    {
                        _currentPose = _poseEnd;

                        if (solverMode == SolverMode.DriveIKTargets && throwArmIKTarget != null && _ikRestCaptured)
                            throwArmIKTarget.position = GetWindupWorldPosition();

                        if (_autoReleaseAfterWindup)
                        {
                            _autoReleaseAfterWindup = false;
                            BeginRelease();
                        }
                        else
                        {
                            _state = ThrowState.WindupHold;
                        }
                    }
                    break;
                }

            case ThrowState.WindupHold:
                _currentPose = _poseEnd;
                break;

            case ThrowState.Release:
                {
                    _stateTimer += dt;
                    float k = releaseCurve.Evaluate(_stateDuration > 0f
                        ? Mathf.Clamp01(_stateTimer / _stateDuration) : 1f);
                    _currentPose = BodyPose.Lerp(_poseStart, _poseEnd, k);

                    if (_stateTimer >= _stateDuration)
                    {
                        _currentPose = _poseEnd;

                        if (solverMode == SolverMode.DriveIKTargets && throwArmIKTarget != null && _ikRestCaptured)
                            throwArmIKTarget.position = GetReleaseWorldPosition();

                        OnReleaseSnap?.Invoke();

                        if (autoTriggerCrateSpawnerOnRelease && crateSpawner != null)
                            crateSpawner.ThrowCrates();

                        SetHeldCrateVisible(false);
                        _squashVelocity += releaseStretchImpulse * 12f;

                        BeginReturn(releaseJustFinished: true);
                    }
                    break;
                }

            case ThrowState.Return:
                {
                    _stateTimer += dt;
                    float k = returnCurve.Evaluate(_stateDuration > 0f
                        ? Mathf.Clamp01(_stateTimer / _stateDuration) : 1f);
                    _currentPose = BodyPose.Lerp(_poseStart, _poseEnd, k);

                    if (_stateTimer >= _stateDuration)
                    {
                        _currentPose = default;
                        _state = ThrowState.Idle;
                        _throwDirectionLocked = false;
                        SetHeldCrateVisible(true);
                        OnThrowFinished?.Invoke();
                    }
                    break;
                }

            default:
                _currentPose = default;
                break;
        }
    }

    private void UpdateIKTargetPosition()
    {
        if (solverMode != SolverMode.DriveIKTargets || throwArmIKTarget == null || !_ikRestCaptured)
            return;

        switch (_state)
        {
            case ThrowState.Windup:
                {
                    float k = windupCurve.Evaluate(_stateDuration > 0f
                        ? Mathf.Clamp01(_stateTimer / _stateDuration) : 1f);
                    throwArmIKTarget.position = Vector3.LerpUnclamped(_ikStart, GetWindupWorldPosition(), k);
                    break;
                }

            case ThrowState.WindupHold:
                throwArmIKTarget.position = GetWindupWorldPosition();
                break;

            case ThrowState.Release:
                {
                    float k = releaseCurve.Evaluate(_stateDuration > 0f
                        ? Mathf.Clamp01(_stateTimer / _stateDuration) : 1f);
                    Vector3 snapTo = GetReleaseWorldPosition();
                    bool bez = useBezierRelease && ikThrowPoseMode == ThrowPoseMode.AimBased;

                    if (bez)
                    {
                        Vector3 control = GetMidControlWorldPosition(_ikStart, snapTo);
                        throwArmIKTarget.position = QuadraticBezier(_ikStart, control, snapTo, k);
                    }
                    else
                    {
                        throwArmIKTarget.position = Vector3.LerpUnclamped(_ikStart, snapTo, k);
                    }
                    break;
                }

            case ThrowState.Return:
                {
                    float k = returnCurve.Evaluate(_stateDuration > 0f
                        ? Mathf.Clamp01(_stateTimer / _stateDuration) : 1f);
                    throwArmIKTarget.position = Vector3.LerpUnclamped(_ikStart, GetRestWorldPosition(), k);
                    break;
                }

            default:
                if (maintainRestWhenIdle)
                    throwArmIKTarget.position = GetRestWorldPosition();
                break;
        }
    }

    private void UpdateAutoCycle(float dt)
    {
        if (!autoDriveThrowCycle) return;
        if (_state != ThrowState.Idle || _stunTimeLeft > 0f) return;

        _autoCycleTimer -= dt;
        if (_autoCycleTimer <= 0f)
        {
            _autoCycleTimer = Random.Range(minThrowInterval, maxThrowInterval);
            PlayWindupAndRelease(autoWindupDuration);
        }
    }

    private void UpdateSquashSpring(float dt)
    {
        float force = -_squash * squashStiffness - _squashVelocity * squashDamping;
        _squashVelocity += force * dt;
        _squash += _squashVelocity * dt;
        _squash = Mathf.Clamp(_squash, -maxSquash, maxSquash);
    }

    private void UpdateWaddle(float dt)
    {
        Vector3 pos = transform.position;
        float speed = (pos - _lastPos).magnitude / Mathf.Max(dt, 0.0001f);
        _lastPos = pos;

        _smoothedSpeed = Mathf.Lerp(_smoothedSpeed, speed, 1f - Mathf.Exp(-8f * dt));

        float target = (enableWaddle
                        && _smoothedSpeed > waddleSpeedThreshold
                        && _state == ThrowState.Idle
                        && _stunTimeLeft <= 0f) ? 1f : 0f;
        _walkWeight = Mathf.MoveTowards(_walkWeight, target, dt * 4f);

        if (_walkWeight > 0.001f)
        {
            _waddlePhase += dt * waddleFrequency * Mathf.PI * 2f;
            if (_waddlePhase > 1000f) _waddlePhase -= 1000f;

            float s = Mathf.Sin(_waddlePhase);
            float c = Mathf.Cos(_waddlePhase);

            _waddleRoll = s * waddleBodyRoll * _walkWeight;
            _waddleLegL = s * waddleLegSwing * _walkWeight;
            _waddleLegR = -s * waddleLegSwing * _walkWeight;
            _waddleWing = c * waddleWingFlap * _walkWeight;
            _waddleBob = Mathf.Abs(s) * waddleBobScale * _walkWeight;
        }
        else
        {
            _waddleRoll = _waddleLegL = _waddleLegR = _waddleWing = _waddleBob = 0f;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Pose application
    // ─────────────────────────────────────────────────────────────────────────

    private void ApplyPose()
    {
        float t = Time.time;
        float idleHead = enableIdle ? Mathf.Sin(t * idleHeadSwayFrequency * Mathf.PI * 2f) * idleHeadSwayAngle * _idleWeight : 0f;
        float idleWing = enableIdle ? Mathf.Sin(t * idleWingSwayFrequency * Mathf.PI * 2f) * idleWingSwayAngle * _idleWeight : 0f;
        float idleLeg = enableIdle ? Mathf.Sin(t * idleLegShiftFrequency * Mathf.PI * 2f) * idleLegShiftAngle * _idleWeight : 0f;
        float idleTail = enableIdle ? Mathf.Sin(t * idleTailSwayFrequency * Mathf.PI * 2f) * idleTailSwayAngle * _idleWeight : 0f;
        float breath = enableIdle ? Mathf.Sin(t * idleBreathFrequency * Mathf.PI * 2f) * idleBreathScale * _idleWeight : 0f;
        float twitch = _stunWeight * Mathf.Sin(t * 28f) * stunTwitchAmplitude;

        Transform lt = LeanTarget;
        if (lt != null)
        {
            float lean = _currentPose.bodyLean + _waddleRoll + _hitOffset * 0.7f + _stunWeight * stunBodySlump;
            lt.localRotation = _leanRest * Quaternion.Euler(0f, 0f, lean);
        }

        if (head != null)
        {
            float angle = _currentPose.headTilt + idleHead + _hitOffset * 0.5f
                          + _stunWeight * stunHeadDroop + twitch;
            head.localRotation = _headRest * Quaternion.Euler(0f, 0f, angle);
        }

        if (rightWing != null)
        {
            float angle = _currentPose.shield + idleWing + _waddleWing
                          + _stunWeight * stunWingDroop + twitch * 0.7f;
            rightWing.localRotation = _rightWingRest * Quaternion.Euler(0f, 0f, angle);
        }

        bool directArm = solverMode == SolverMode.DirectBoneRotation || throwArmIKTarget == null;
        if (leftWing != null && directArm)
        {
            float angle = _currentPose.arm + idleWing * 0.5f + _waddleWing * 0.5f
                          + _stunWeight * stunWingDroop * 0.6f + twitch;
            leftWing.localRotation = _leftWingRest * Quaternion.Euler(0f, 0f, angle);
        }

        if (leftLeg != null)
        {
            float angle = _currentPose.legShift + idleLeg + _waddleLegL;
            leftLeg.localRotation = _leftLegRest * Quaternion.Euler(0f, 0f, angle);
        }

        if (rightLeg != null)
        {
            float angle = _currentPose.legShift - idleLeg + _waddleLegR;
            rightLeg.localRotation = _rightLegRest * Quaternion.Euler(0f, 0f, angle);
        }

        if (tailFin != null)
        {
            float angle = _currentPose.tail + idleTail + _stunWeight * stunTailDroop;
            tailFin.localRotation = _tailRest * Quaternion.Euler(0f, 0f, angle);
        }

        if (foot != null)
        {
            float angle = idleLeg * 0.5f + _waddleLegL * 0.5f;
            foot.localRotation = _footRest * Quaternion.Euler(0f, 0f, angle);
        }

        Transform st = SquashTarget;
        if (st != null)
        {
            float sx = 1f + _squash * 0.5f + breath * 0.5f;
            float sy = 1f - _squash + breath;
            st.localScale = new Vector3(
                _squashRestScale.x * sx,
                _squashRestScale.y * sy,
                _squashRestScale.z);
            st.localPosition = _squashRestPos + new Vector3(0f, _waddleBob, 0f);
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Rest capture / reset
    // ─────────────────────────────────────────────────────────────────────────

    private void CaptureLocalRest()
    {
        if (_localRestCaptured) return;
        _headRest = head != null ? head.localRotation : Quaternion.identity;
        _leftWingRest = leftWing != null ? leftWing.localRotation : Quaternion.identity;
        _rightWingRest = rightWing != null ? rightWing.localRotation : Quaternion.identity;
        _leftLegRest = leftLeg != null ? leftLeg.localRotation : Quaternion.identity;
        _rightLegRest = rightLeg != null ? rightLeg.localRotation : Quaternion.identity;
        _tailRest = tailFin != null ? tailFin.localRotation : Quaternion.identity;
        _footRest = foot != null ? foot.localRotation : Quaternion.identity;

        Transform lt = LeanTarget;
        _leanRest = lt != null ? lt.localRotation : Quaternion.identity;

        Transform st = SquashTarget;
        _squashRestScale = st != null ? st.localScale : Vector3.one;
        _squashRestPos = st != null ? st.localPosition : Vector3.zero;

        _localRestCaptured = true;
    }

    private void EnsureIKRestCaptured()
    {
        if (_ikRestCaptured || throwArmIKTarget == null) return;
        CaptureIKRest();
        _ikRestFramesRemaining = 0;
    }

    private void CaptureIKRest()
    {
        if (throwArmIKTarget == null) return;

        Transform anchor = throwAnchor != null ? throwAnchor : transform;
        _ikRestLocalOffset = anchor.InverseTransformPoint(throwArmIKTarget.position);
        _ikRestCaptured = true;
    }

    private Vector3 GetRestWorldPosition()
    {
        if (throwArmIKTarget == null) return Vector3.zero;
        Transform anchor = throwAnchor != null ? throwAnchor : transform;
        return anchor.TransformPoint(_ikRestLocalOffset);
    }

    private void ResetTransformsToRest()
    {
        if (head != null) head.localRotation = _headRest;
        if (leftWing != null) leftWing.localRotation = _leftWingRest;
        if (rightWing != null) rightWing.localRotation = _rightWingRest;
        if (leftLeg != null) leftLeg.localRotation = _leftLegRest;
        if (rightLeg != null) rightLeg.localRotation = _rightLegRest;
        if (tailFin != null) tailFin.localRotation = _tailRest;
        if (foot != null) foot.localRotation = _footRest;

        Transform lt = LeanTarget;
        if (lt != null) lt.localRotation = _leanRest;

        Transform st = SquashTarget;
        if (st != null)
        {
            st.localScale = _squashRestScale;
            st.localPosition = _squashRestPos;
        }
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Facing / aim math
    // ─────────────────────────────────────────────────────────────────────────

    private int GetFacingSign()
    {
        switch (facingSource)
        {
            case FacingSource.FixedRight: return 1;
            case FacingSource.FixedLeft: return -1;
            case FacingSource.ExplicitSign: return explicitFacingSign >= 0 ? 1 : -1;
            case FacingSource.LocalScaleX:
            default:
                {
                    Transform t = throwAnchor != null ? throwAnchor : transform;
                    return t.lossyScale.x < 0f ? -1 : 1;
                }
        }
    }

    private Vector2 ResolveWorldOffset(Vector2 authored)
    {
        int sign = GetFacingSign();
        return new Vector2(authored.x * sign, authored.y);
    }

    private Vector2 ResolveThrowFrameOffset(Vector2 local)
    {
        Vector2 dir = EffectiveDirection;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        dir.Normalize();

        Vector2 perp = new Vector2(-dir.y, dir.x);
        return dir * local.x + perp * local.y;
    }

    private Vector2 ResolveArcOffset(Vector2 local)
    {
        Vector2 dir = EffectiveDirection;
        if (dir.sqrMagnitude < 0.0001f) dir = Vector2.right;
        dir.Normalize();

        switch (aimMidCurveFrame)
        {
            case MidCurveFrame.None:
                return Vector2.zero;

            case MidCurveFrame.ThrowPerp:
                {
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    return dir * local.x + perp * local.y;
                }

            case MidCurveFrame.WorldUp:
            default:
                return new Vector2(dir.x * local.x, dir.y * local.x + local.y);
        }
    }

    private Vector2 ClampToReach(Vector2 offset)
    {
        if (aimMaxReachRadius <= 0f) return offset;
        float sqr = offset.sqrMagnitude;
        if (sqr <= aimMaxReachRadius * aimMaxReachRadius) return offset;
        return offset.normalized * aimMaxReachRadius;
    }

    private Vector3 GetWindupWorldPosition()
    {
        Vector3 rest = GetRestWorldPosition();

        if (ikThrowPoseMode == ThrowPoseMode.FixedOffsets)
            return rest + (Vector3)ResolveWorldOffset(fixedWindupOffset);

        Vector2 offset = ResolveThrowFrameOffset(new Vector2(-aimWindupBackDistance, aimWindupPerpOffset));
        offset += ResolveThrowFrameOffset(aimCentreOffset);
        return rest + (Vector3)ClampToReach(offset);
    }

    private Vector3 GetReleaseWorldPosition()
    {
        Vector3 rest = GetRestWorldPosition();

        if (ikThrowPoseMode == ThrowPoseMode.FixedOffsets)
            return rest + (Vector3)ResolveWorldOffset(fixedReleaseOffset);

        Vector2 offset = ResolveThrowFrameOffset(new Vector2(aimReleaseForwardDistance, aimReleasePerpOffset));
        offset += ResolveThrowFrameOffset(aimCentreOffset);
        return rest + (Vector3)ClampToReach(offset);
    }

    private Vector3 GetMidControlWorldPosition(Vector3 start, Vector3 end)
    {
        if (ikThrowPoseMode != ThrowPoseMode.AimBased)
            return (start + end) * 0.5f;

        Vector3 mid = (start + end) * 0.5f;
        return mid + (Vector3)ResolveArcOffset(aimMidControlOffset);
    }

    private static Vector3 QuadraticBezier(Vector3 p0, Vector3 control, Vector3 p1, float t)
    {
        float u = 1f - t;
        return (u * u) * p0 + (2f * u * t) * control + (t * t) * p1;
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Held crate visual
    // ─────────────────────────────────────────────────────────────────────────

    private void SetHeldCrateVisible(bool visible)
    {
        if (!hideHeldCrateDuringRelease || heldCrateVisual == null) return;
        if (heldCrateVisual.gameObject.activeSelf != visible)
            heldCrateVisual.gameObject.SetActive(visible);
    }

    private void ReparentHeldCrate()
    {
        Vector3 worldScale = heldCrateVisual.lossyScale;
        heldCrateVisual.SetParent(heldCrateCarryPoint, true);

        Vector3 parentLossy = heldCrateCarryPoint.lossyScale;
        heldCrateVisual.localScale = new Vector3(
            parentLossy.x != 0f ? worldScale.x / parentLossy.x : worldScale.x,
            parentLossy.y != 0f ? worldScale.y / parentLossy.y : worldScale.y,
            parentLossy.z != 0f ? worldScale.z / parentLossy.z : worldScale.z);
    }

    // ─────────────────────────────────────────────────────────────────────────
    //  Gizmos
    // ─────────────────────────────────────────────────────────────────────────

    private void OnDrawGizmosSelected()
    {
        if (throwArmIKTarget == null || solverMode != SolverMode.DriveIKTargets) return;
        if (!Application.isPlaying || !_ikRestCaptured) return;

        Vector3 rest = GetRestWorldPosition();
        Vector3 w = GetWindupWorldPosition();
        Vector3 r = GetReleaseWorldPosition();

        Gizmos.color = new Color(0.3f, 0.5f, 1f, 0.9f);
        Gizmos.DrawWireSphere(rest, 0.06f);

        Gizmos.color = new Color(1f, 0.75f, 0.1f, 0.9f);
        Gizmos.DrawWireSphere(w, 0.06f);
        Gizmos.DrawLine(rest, w);

        Gizmos.color = new Color(0.2f, 1f, 0.4f, 0.9f);
        Gizmos.DrawWireSphere(r, 0.06f);
        Gizmos.DrawLine(rest, r);
    }
}