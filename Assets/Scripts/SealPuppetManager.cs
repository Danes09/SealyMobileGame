using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Procedural puppet animation for Sealy.
/// Works with PlayerMovement's root rotation (local +Y = forward/head, -Y = tail, ±X = flippers).
/// Animates swimming undulation, flipper paddling, floating idle, air/leap posture,
/// dash/body-slam pose, stun droop, squash & stretch, and ball-hit reactions.
/// </summary>
public class SealPuppetManager : MonoBehaviour
{
    public static SealPuppetManager Instance { get; private set; }

    public enum SolverMode
    {
        DirectBoneRotation, // Disable/zero out CCD & Limb solvers; script rotates bones directly.
        DriveIKTargets      // Keep solvers active; script moves Tail/Flipper target transforms.
    }

    [Header("References")]
    [SerializeField] private PlayerMovement movement;
    [SerializeField] private PlayerManagerScript stats;
    [SerializeField] private Transform visualRoot; // Optional child for squash/stretch without scaling colliders

    [Header("Solver Configuration")]
    [SerializeField] private SolverMode solverMode = SolverMode.DirectBoneRotation;

    [Header("Spine / Tail Bones (Head to Tail order)")]
    [SerializeField] private Transform head;
    [SerializeField] private Transform[] backbones; // Backbone_1, Backbone_2, Backbone_3
    [SerializeField] private Transform tailBone;
    [SerializeField] private Transform tailFinLeft;
    [SerializeField] private Transform tailFinRight;
    [SerializeField] private Transform tailCcdTarget;

    [Header("Flipper Bones / IK Targets")]
    [SerializeField] private Transform flipperLeftRoot;   // Flipper_L_1
    [SerializeField] private Transform flipperLeftTip;    // Flipper_L_2
    [SerializeField] private Transform flipperLeftTarget; // F_L_Target
    [SerializeField] private Transform flipperRightRoot;  // Flipper_R_1
    [SerializeField] private Transform flipperRightTip;   // Flipper_R_2
    [SerializeField] private Transform flipperRightTarget;// F_R_Target

    [Header("Swimming Undulation")]
    [SerializeField] private float swimWaveFrequency = 7.5f;
    [SerializeField] private float swimWaveAmplitude = 14f;
    [SerializeField] private float backbonePhaseLag = 0.55f;
    [SerializeField] private float tailExtraAmplitude = 10f;
    [SerializeField] private float tailFinAmplitude = 12f;
    [SerializeField] private float swimStretch = 0.08f; // Slight stretch along local Y at full speed

    [Header("Idle / Floating")]
    [SerializeField] private float idleWaveFrequency = 2.2f;
    [SerializeField] private float idleWaveAmplitude = 4.5f;
    [SerializeField] private float idleFlipperAmplitude = 10f;
    [SerializeField] private float idleBobTilt = 4f;

    [Header("Flipper Paddling")]
    [SerializeField] private float flipperPaddleFrequency = 6f;
    [SerializeField] private float flipperPaddleAmplitude = 22f;
    [SerializeField] private float flipperGlideTuckAngle = -28f;
    [SerializeField] private float flipperTurnSpreadAngle = 14f;

    [Header("Air / Leap / Dive Posture")]
    [SerializeField] private float airArchAngle = 16f;
    [SerializeField] private float airDiveCurlAngle = 24f;
    [SerializeField] private float airFlipperSweepAngle = -35f;

    [Header("Dash / Body Slam")]
    [SerializeField] private float dashStreamlineAngle = 4f;
    [SerializeField] private float dashFlatScaleX = 1.15f;
    [SerializeField] private float dashFlatScaleY = 0.88f;

    [Header("Stun / Exhaustion")]
    [SerializeField] private float stunHeadDroopAngle = -18f;
    [SerializeField] private float stunTailDroopAngle = 12f;
    [SerializeField] private float lowEnergyWaveScale = 0.65f;

    [Header("Squash & Stretch Spring")]
    [SerializeField] private float squashStiffness = 140f;
    [SerializeField] private float squashDamping = 14f;
    [SerializeField] private float maxSquash = 0.45f;

    [Header("Ball Interaction")]
    [SerializeField] private Transform ballTransform; // Optional: assigned at runtime or in scene
    [SerializeField] private float ballAimRadius = 3.5f;
    [SerializeField] private float ballReachAngle = 18f;
    [SerializeField] private float ballSwatImpulse = 0.22f;

    // Runtime state
    private float wavePhase;
    private float flipperPhase;
    private float turnVelocity;
    private float lastRootAngle;
    private float swatTimer;
    private Vector2 swatDirection;

    private Vector2 squashVelocity;
    private Vector2 currentSquash; // x = side scale offset, y = length scale offset

    private struct BoneBase
    {
        public Transform t;
        public Quaternion restLocalRot;
        public Vector3 restLocalPos;
    }

    private readonly List<BoneBase> spineBases = new List<BoneBase>();
    private BoneBase headBase, tailBase, tailFinLBase, tailFinRBase;
    private BoneBase flipperLRootBase, flipperLTipBase, flipperRRootBase, flipperRTipBase;
    private Vector3 visualBaseScale = Vector3.one;
    private Vector3 tailTargetRestLocal;
    private Vector3 leftTargetRestLocal;
    private Vector3 rightTargetRestLocal;
    private bool hasTailTargetRest, hasLeftTargetRest, hasRightTargetRest;

    private void Awake()
    {
        Instance = this;

        if (movement == null) movement = GetComponent<PlayerMovement>();
        if (stats == null) stats = GetComponent<PlayerManagerScript>();
        if (visualRoot == null) visualRoot = transform;

        CacheRestPose();
    }

    private void OnEnable()
    {
        if (movement != null)
        {
            movement.OnStunned.AddListener(HandleStunned);
            movement.OnStunRecover.AddListener(HandleStunRecover);
            movement.OnBounce.AddListener(HandleBounce);
        }
    }

    private void OnDisable()
    {
        if (movement != null)
        {
            movement.OnStunned.RemoveListener(HandleStunned);
            movement.OnStunRecover.RemoveListener(HandleStunRecover);
            movement.OnBounce.RemoveListener(HandleBounce);
        }
    }

    private void Start()
    {
        if (movement == null) movement = PlayerMovement.FindMain();
        if (stats == null) stats = PlayerManagerScript.Instance;
        if (ballTransform == null)
        {
            GameObject ballObj = GameObject.FindGameObjectWithTag("Ball");
            if (ballObj != null) ballTransform = ballObj.transform;
        }

        lastRootAngle = transform.eulerAngles.z;
    }

    private void CacheRestPose()
    {
        if (head != null) headBase = MakeBase(head);
        if (tailBone != null) tailBase = MakeBase(tailBone);
        if (tailFinLeft != null) tailFinLBase = MakeBase(tailFinLeft);
        if (tailFinRight != null) tailFinRBase = MakeBase(tailFinRight);

        if (flipperLeftRoot != null) flipperLRootBase = MakeBase(flipperLeftRoot);
        if (flipperLeftTip != null) flipperLTipBase = MakeBase(flipperLeftTip);
        if (flipperRightRoot != null) flipperRRootBase = MakeBase(flipperRightRoot);
        if (flipperRightTip != null) flipperRTipBase = MakeBase(flipperRightTip);

        spineBases.Clear();
        if (backbones != null)
        {
            foreach (var b in backbones)
                if (b != null) spineBases.Add(MakeBase(b));
        }

        if (visualRoot != null) visualBaseScale = visualRoot.localScale;

        if (tailCcdTarget != null)
        {
            tailTargetRestLocal = tailCcdTarget.localPosition;
            hasTailTargetRest = true;
        }
        if (flipperLeftTarget != null)
        {
            leftTargetRestLocal = flipperLeftTarget.localPosition;
            hasLeftTargetRest = true;
        }
        if (flipperRightTarget != null)
        {
            rightTargetRestLocal = flipperRightTarget.localPosition;
            hasRightTargetRest = true;
        }
    }

    private static BoneBase MakeBase(Transform t)
    {
        return new BoneBase
        {
            t = t,
            restLocalRot = t.localRotation,
            restLocalPos = t.localPosition
        };
    }

    private void LateUpdate()
    {
        if (movement == null) return;

        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        float speed = movement.SwimVelocity.magnitude;
        float topSpeed = Mathf.Max(0.01f, movement.TopSpeed);
        float speedRatio = Mathf.Clamp01(speed / topSpeed);

        bool floating = movement.Floating;
        bool inAir = movement.InAir;
        bool dashing = movement.Dashing;
        bool stunned = movement.Stunned;

        // Low energy makes swimming strokes slightly weaker/tired.
        float energyFactor = 1f;
        if (stats != null && stats.MaxEnergy > 0.01f)
        {
            float e = Mathf.Clamp01(stats.playerEnergy / stats.MaxEnergy);
            energyFactor = Mathf.Lerp(lowEnergyWaveScale, 1f, e);
        }

        // Measure turning rate of the root (PlayerMovement rotates root toward travel direction)
        float rootAngle = transform.eulerAngles.z;
        float deltaAngle = Mathf.DeltaAngle(lastRootAngle, rootAngle);
        lastRootAngle = rootAngle;
        float turnRate = Mathf.Clamp(deltaAngle / dt, -360f, 360f);
        turnVelocity = Mathf.Lerp(turnVelocity, turnRate, 1f - Mathf.Exp(-12f * dt));

        // Advance procedural phases
        float waveFreq = floating
            ? idleWaveFrequency
            : Mathf.Lerp(idleWaveFrequency, swimWaveFrequency, speedRatio) * (stunned ? 0.35f : 1f);

        wavePhase += dt * waveFreq * Mathf.PI * 2f * (Mathf.PI / 3f);
        // Keep phase bounded to avoid precision loss over long sessions
        if (wavePhase > 1000f) wavePhase -= 1000f;

        flipperPhase += dt * Mathf.Lerp(idleWaveFrequency, flipperPaddleFrequency, speedRatio) * Mathf.PI * 2f;
        if (flipperPhase > 1000f) flipperPhase -= 1000f;

        if (swatTimer > 0f) swatTimer = Mathf.Max(0f, swatTimer - dt);

        // Optional ball aiming bias
        float ballWeight = 0f;
        Vector2 localBallDir = Vector2.zero;
        if (ballTransform != null && !inAir && !stunned)
        {
            Vector2 toBall = ballTransform.position - transform.position;
            float dist = toBall.magnitude;
            if (dist < ballAimRadius && dist > 0.001f)
            {
                ballWeight = 1f - (dist / ballAimRadius);
                localBallDir = transform.InverseTransformDirection(toBall.normalized);
            }
        }

        // Compute target posture and apply to bones/targets
        ApplySpineAndTail(dt, speedRatio, floating, inAir, dashing, stunned, turnVelocity, energyFactor, ballWeight, localBallDir);
        ApplyFlippers(dt, speedRatio, floating, inAir, dashing, stunned, turnVelocity, energyFactor, ballWeight, localBallDir);

        // Squash & stretch
        UpdateSquashAndStretch(dt, inAir, dashing, stunned, speedRatio);
    }

    private void ApplySpineAndTail(
        float dt, float speedRatio, bool floating, bool inAir, bool dashing, bool stunned,
        float turnRate, float energyFactor, float ballWeight, Vector2 localBallDir)
    {
        float amp = Mathf.Lerp(idleWaveAmplitude, swimWaveAmplitude, speedRatio) * energyFactor;
        if (floating) amp = idleWaveAmplitude * energyFactor;
        if (stunned) amp *= 0.25f;

        // Head compensation: counter-rotate slightly to keep face stable, plus turn look and ball aim
        float headTargetZ = 0f;
        if (stunned)
            headTargetZ += stunHeadDroopAngle;
        else if (inAir)
            headTargetZ += movement.MoveVelocity.y > 0.5f ? -airArchAngle * 0.5f : airDiveCurlAngle * 0.4f;
        else
        {
            headTargetZ += Mathf.Clamp(-turnRate * 0.04f, -12f, 12f);
            if (floating) headTargetZ += Mathf.Sin(Time.time * 2.6f) * idleBobTilt;
            if (ballWeight > 0f) headTargetZ += Mathf.Clamp(localBallDir.x * ballReachAngle, -ballReachAngle, ballReachAngle) * ballWeight;
        }

        // Swat reaction boosts tail / spine bend toward hit
        if (swatTimer > 0f)
        {
            float swatPulse = Mathf.Sin((swatTimer / 0.22f) * Mathf.PI);
            headTargetZ += -swatDirection.x * 14f * swatPulse;
        }

        if (head != null)
        {
            head.localRotation = headBase.restLocalRot * Quaternion.Euler(0f, 0f, headTargetZ);
        }

        // Backbones wave
        for (int i = 0; i < spineBases.Count; i++)
        {
            var b = spineBases[i];
            if (b.t == null) continue;

            float phase = wavePhase - i * backbonePhaseLag;
            float wave = Mathf.Sin(phase) * amp;

            // Turn banking: curve into the turn
            float bank = Mathf.Clamp(turnRate * 0.035f, -10f, 10f);
            float arch = 0f;
            if (inAir)
            {
                float vy = movement.MoveVelocity.y;
                arch = vy > 0.5f ? airArchAngle * 0.35f : airDiveCurlAngle * 0.35f;
            }
            else if (dashing)
            {
                arch = 0f;
            }

            float z = wave + bank * (0.5f + 0.15f * i) + arch;
            b.t.localRotation = b.restLocalRot * Quaternion.Euler(0f, 0f, z);
        }

        // Tail bone
        if (tailBone != null)
        {
            float tailWave = Mathf.Sin(wavePhase - (spineBases.Count + 1) * backbonePhaseLag) * (amp + tailExtraAmplitude * speedRatio);
            float tailDroop = stunned ? stunTailDroopAngle : 0f;
            float tailTurn = Mathf.Clamp(turnRate * 0.06f, -16f, 16f);

            if (swatTimer > 0f)
            {
                float swatPulse = Mathf.Sin((swatTimer / 0.22f) * Mathf.PI);
                tailWave += swatDirection.x * 22f * swatPulse;
            }

            tailBone.localRotation = tailBase.restLocalRot * Quaternion.Euler(0f, 0f, tailWave + tailDroop + tailTurn);
        }

        // Tail fins flutter
        if (tailFinLeft != null)
        {
            float fin = Mathf.Sin(wavePhase - (spineBases.Count + 2) * backbonePhaseLag) * tailFinAmplitude * (0.4f + 0.6f * speedRatio);
            tailFinLeft.localRotation = tailFinLBase.restLocalRot * Quaternion.Euler(0f, 0f, fin);
        }
        if (tailFinRight != null)
        {
            float fin = -Mathf.Sin(wavePhase - (spineBases.Count + 2) * backbonePhaseLag) * tailFinAmplitude * (0.4f + 0.6f * speedRatio);
            tailFinRight.localRotation = tailFinRBase.restLocalRot * Quaternion.Euler(0f, 0f, fin);
        }

        // If driving CCD target instead of direct rotation
        if (solverMode == SolverMode.DriveIKTargets && tailCcdTarget != null && hasTailTargetRest)
        {
            float sway = Mathf.Sin(wavePhase - 0.4f) * (0.12f + 0.18f * speedRatio);
            Vector3 offset = new Vector3(sway, -0.05f * speedRatio, 0f);
            if (stunned) offset += new Vector3(0f, -0.1f, 0f);
            tailCcdTarget.localPosition = tailTargetRestLocal + offset;
        }
    }

    private void ApplyFlippers(
        float dt, float speedRatio, bool floating, bool inAir, bool dashing, bool stunned,
        float turnRate, float energyFactor, float ballWeight, Vector2 localBallDir)
    {
        float paddleAmp = Mathf.Lerp(idleFlipperAmplitude, flipperPaddleAmplitude, speedRatio) * energyFactor;
        if (stunned) paddleAmp *= 0.2f;

        // Base angles for left (+1) and right (-1)
        float leftAngle, rightAngle;

        if (inAir)
        {
            // Sweep back during rise, spread slightly during fall/dive
            float vy = movement.MoveVelocity.y;
            float sweep = vy > 0.3f ? airFlipperSweepAngle : -airFlipperSweepAngle * 0.5f;
            leftAngle = sweep;
            rightAngle = -sweep;
        }
        else if (dashing)
        {
            // Streamlined tuck
            leftAngle = flipperGlideTuckAngle;
            rightAngle = -flipperGlideTuckAngle;
        }
        else if (floating)
        {
            // Gentle sculling
            float scull = Mathf.Sin(flipperPhase) * idleFlipperAmplitude * energyFactor;
            leftAngle = scull;
            rightAngle = -scull;
        }
        else
        {
            // Alternating or synchronized rowing depending on speed
            float stroke = Mathf.Sin(flipperPhase) * paddleAmp;
            float glide = Mathf.Lerp(flipperGlideTuckAngle * 0.5f, 0f, speedRatio);
            leftAngle = stroke + glide + Mathf.Clamp(-turnRate * 0.05f, -flipperTurnSpreadAngle, flipperTurnSpreadAngle);
            rightAngle = -stroke - glide + Mathf.Clamp(-turnRate * 0.05f, -flipperTurnSpreadAngle, flipperTurnSpreadAngle);
        }

        // Ball reach bias
        if (ballWeight > 0f)
        {
            float reach = Mathf.Clamp(localBallDir.x * 25f, -25f, 25f) * ballWeight;
            if (localBallDir.x > 0f) leftAngle += reach;   // positive X is left in this hierarchy? Adjust sign if mirrored
            else rightAngle += reach;
        }

        // Swat follow-through
        if (swatTimer > 0f)
        {
            float swatPulse = Mathf.Sin((swatTimer / 0.22f) * Mathf.PI);
            if (swatDirection.x >= 0f) leftAngle += 30f * swatPulse;
            else rightAngle -= 30f * swatPulse;
        }

        if (solverMode == SolverMode.DirectBoneRotation)
        {
            if (flipperLeftRoot != null)
                flipperLeftRoot.localRotation = flipperLRootBase.restLocalRot * Quaternion.Euler(0f, 0f, leftAngle);
            if (flipperLeftTip != null)
                flipperLeftTip.localRotation = flipperLTipBase.restLocalRot * Quaternion.Euler(0f, 0f, leftAngle * 0.45f);

            if (flipperRightRoot != null)
                flipperRightRoot.localRotation = flipperRRootBase.restLocalRot * Quaternion.Euler(0f, 0f, rightAngle);
            if (flipperRightTip != null)
                flipperRightTip.localRotation = flipperRTipBase.restLocalRot * Quaternion.Euler(0f, 0f, rightAngle * 0.45f);
        }
        else
        {
            // Drive IK targets in local space (relative to their parent)
            if (flipperLeftTarget != null && hasLeftTargetRest)
            {
                float rad = leftAngle * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(-Mathf.Sin(rad) * 0.35f, Mathf.Cos(rad) * 0.12f - 0.12f, 0f);
                flipperLeftTarget.localPosition = leftTargetRestLocal + offset;
            }
            if (flipperRightTarget != null && hasRightTargetRest)
            {
                float rad = rightAngle * Mathf.Deg2Rad;
                Vector3 offset = new Vector3(Mathf.Sin(rad) * 0.35f, Mathf.Cos(rad) * 0.12f - 0.12f, 0f);
                flipperRightTarget.localPosition = rightTargetRestLocal + offset;
            }
        }
    }

    private void UpdateSquashAndStretch(float dt, bool inAir, bool dashing, bool stunned, float speedRatio)
    {
        Vector2 targetSquash = Vector2.zero;

        if (dashing)
        {
            targetSquash = new Vector2(dashFlatScaleX - 1f, dashFlatScaleY - 1f);
        }
        else if (stunned)
        {
            targetSquash = new Vector2(0.06f, -0.08f);
        }
        else if (inAir)
        {
            float vy = movement.MoveVelocity.y;
            targetSquash = vy > 0.5f ? new Vector2(-0.05f, 0.1f) : new Vector2(0.06f, -0.06f);
        }
        else
        {
            // Slight elongation along local Y when swimming fast
            float stretch = swimStretch * speedRatio;
            targetSquash = new Vector2(-stretch * 0.45f, stretch);
        }

        // Spring integration
        Vector2 force = (targetSquash - currentSquash) * squashStiffness - squashVelocity * squashDamping;
        squashVelocity += force * dt;
        currentSquash += squashVelocity * dt;

        currentSquash.x = Mathf.Clamp(currentSquash.x, -maxSquash, maxSquash);
        currentSquash.y = Mathf.Clamp(currentSquash.y, -maxSquash, maxSquash);

        if (visualRoot != null)
        {
            visualRoot.localScale = new Vector3(
                visualBaseScale.x * (1f + currentSquash.x),
                visualBaseScale.y * (1f + currentSquash.y),
                visualBaseScale.z
            );
        }
    }

    // ---------------- Public triggers / events ----------------

    private void HandleStunned()
    {
        // Optional: add an extra immediate squash
        AddSquashImpulse(new Vector2(0.08f, -0.1f));
    }

    private void HandleStunRecover()
    {
        AddSquashImpulse(new Vector2(-0.04f, 0.06f));
    }

    private void HandleBounce()
    {
        // PlayerMovement calls OnBounce when reflecting off walls/ball.
        Vector2 vel = movement != null ? movement.SwimVelocity : Vector2.zero;
        Vector2 dir = vel.sqrMagnitude > 0.01f ? transform.InverseTransformDirection(vel.normalized) : Vector2.up;
        TriggerBallOrWallHit(dir);
    }

    /// <summary>
    /// Call this from your Ball script when Sealy hits the ball, or rely on PlayerMovement.OnBounce.
    /// </summary>
    public void TriggerBallOrWallHit(Vector2 localHitDir)
    {
        swatDirection = localHitDir.sqrMagnitude > 0.001f ? localHitDir.normalized : Vector2.up;
        swatTimer = 0.22f;
        AddSquashImpulse(new Vector2(-swatDirection.x * ballSwatImpulse * 0.4f, -0.12f));
        if (stats != null) stats.BounceBallEnergy();
    }

    public void AddSquashImpulse(Vector2 impulse)
    {
        squashVelocity += impulse * 10f;
    }

    /// <summary>Call when water splash/landing happens if not automatically handled.</summary>
    public void TriggerLandingSquash()
    {
        AddSquashImpulse(new Vector2(0.14f, -0.16f));
    }

    /// <summary>Call when leaping out of water.</summary>
    public void TriggerLaunchStretch()
    {
        AddSquashImpulse(new Vector2(-0.08f, 0.16f));
    }
}