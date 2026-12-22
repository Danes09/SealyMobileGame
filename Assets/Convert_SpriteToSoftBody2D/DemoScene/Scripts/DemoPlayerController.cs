#if UNITY_EDITOR
using UnityEditor.Animations;
#endif
using UnityEngine;
using UnityEngine.InputSystem;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    public class DemoPlayerController : MonoBehaviour, IPlatformPassenger
    {
        public enum MovementMode { _2D, _3D }
        public MovementMode movementMode = MovementMode._3D;

        [Header("Movement")]
        public float moveSpeed = 5f;
        public float jumpForce = 8f;
        public bool isGrounded;
        public bool canMove = true;
        [Tooltip("When enabled, the player can jump even while not grounded.")]
        public bool canJumpWhileAirborne = false;

        [Header("2D Facing")]
        public bool faceMouseDirection2D = false;
        public Camera playerCamera; // Optional, will use Camera.main if left empty

        [Header("Animation")]
        public Animator animator;
        public AnimationClip idleClip;
        public AnimationClip runClip;
        public AnimationClip jumpClip;
        [Tooltip("Multiplier applied to the playback speed of all animation clips.")]
        public float animationSpeed = 1f;

        private Rigidbody rb;
        private Rigidbody2D rb2D;
        private Vector3 moveDirection;
        private bool facingRight = true;
        private Vector3 originalScale;

        // Additive velocity applied on top of movement (e.g. blowback from DemoShooter).
        // Decays to zero each frame so it doesn't fight the movement input permanently.
        private Vector2 externalVelocity;
        private const float ExternalVelocityDecay = 8f;

        // Platform velocity set by IPlatformPassenger.SetPlatformVelocity each FixedUpdate.
        // Cleared to zero by the platform when the passenger leaves contact.
        private Vector2 _platformVelocity;

        private AnimatorOverrideController overrideController;

        // State names used for both controller creation and Animator.Play() calls.
        private const string IdleStateName = "Idle";
        private const string RunStateName  = "Run";
        private const string JumpStateName = "Jump";

        private static readonly int IdleStateHash = Animator.StringToHash(IdleStateName);
        private static readonly int RunStateHash  = Animator.StringToHash(RunStateName);
        private static readonly int JumpStateHash = Animator.StringToHash(JumpStateName);

        // Animation state is tracked entirely in code — no Animator parameters used.
        private enum AnimState { None, Idle, Run, Jump }
        private AnimState currentAnimState = AnimState.None;
        private bool isPlayingJump = false;

        void Start()
        {
            originalScale = transform.localScale;

            if (movementMode == MovementMode._3D)
            {
                rb = GetComponent<Rigidbody>();
                if (rb == null) Debug.LogError("No Rigidbody found! Add a Rigidbody for 3D mode.");
            }
            else
            {
                rb2D = GetComponent<Rigidbody2D>();
                if (rb2D == null) Debug.LogError("No Rigidbody2D found! Add a Rigidbody2D for 2D mode.");
            }

            if (playerCamera == null)
                playerCamera = Camera.main;

            SetupAnimator();
        }

        void Update()
        {
            if (canMove)
            {
                HandleMovement();
                HandleJump();
            }

            if (movementMode == MovementMode._2D && faceMouseDirection2D)
                FaceMouse();

            UpdateAnimator();
        }

        /// <summary>Adds an external velocity impulse (e.g. blowback) that decays naturally over time.</summary>
        public void AddExternalVelocity(Vector2 velocity)
        {
            externalVelocity += velocity;
        }

        /// <summary>
        /// Called by a carrying platform (IPlatformPassenger) every FixedUpdate while in contact.
        /// Receiving Vector2.zero means the platform has stopped or the passenger has left.
        /// The stored velocity is added to the player's own movement in HandleMovement().
        /// </summary>
        public void SetPlatformVelocity(Vector2 velocity)
        {
            _platformVelocity = velocity;
        }

        /// <summary>Allows external code to enable or disable player movement.</summary>
        public void SetMovementPermission(bool permission)
        {
            canMove = permission;
        }

        void HandleMovement()
        {
            Vector2 moveInput = ReadMoveInput();
            float moveX = moveInput.x;
            float moveZ = moveInput.y;

            externalVelocity = Vector2.MoveTowards(externalVelocity, Vector2.zero, ExternalVelocityDecay * Time.deltaTime);

            if (movementMode == MovementMode._2D)
            {
                if (rb2D != null)
                {
                    rb2D.linearVelocity = new Vector2(moveX * moveSpeed + externalVelocity.x + _platformVelocity.x, rb2D.linearVelocity.y + externalVelocity.y);

                    if (!faceMouseDirection2D)
                    {
                        if (moveX > 0 && !facingRight) Flip2D(true);
                        else if (moveX < 0 && facingRight) Flip2D(false);
                    }
                }
            }
            else
            {
                if (rb != null)
                {
                    moveDirection = new Vector3(moveX, 0, moveZ).normalized;

                    rb.linearVelocity = new Vector3(
                        moveDirection.x * moveSpeed,
                        rb.linearVelocity.y,
                        moveDirection.z * moveSpeed
                    );

                    if (moveDirection.magnitude > 0.1f)
                    {
                        Quaternion targetRotation = Quaternion.LookRotation(moveDirection);
                        rb.rotation = Quaternion.Slerp(rb.rotation, targetRotation, Time.deltaTime * 10f);
                    }
                }
            }
        }

        void FaceMouse()
        {
            if (playerCamera == null || Mouse.current == null)
                return;

            Vector2 mouseScreenPos = Mouse.current.position.ReadValue();

            // Project the player position onto the camera forward axis to get the correct
            // world-space depth, so ScreenToWorldPoint works for both orthographic and
            // perspective cameras without landing at the camera's own position.
            float depth = Vector3.Dot(transform.position - playerCamera.transform.position, playerCamera.transform.forward);
            Vector3 mouseWorldPos = playerCamera.ScreenToWorldPoint(new Vector3(mouseScreenPos.x, mouseScreenPos.y, depth));

            bool mouseIsRight = mouseWorldPos.x > transform.position.x;

            if (mouseIsRight && !facingRight) Flip2D(true);
            else if (!mouseIsRight && facingRight) Flip2D(false);
        }

        void HandleJump()
        {
            bool jumpPressed = (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame)
                            || (Gamepad.current != null && Gamepad.current.buttonSouth.wasPressedThisFrame);

            if ((isGrounded || canJumpWhileAirborne) && jumpPressed)
            {
                if (movementMode == MovementMode._2D && rb2D != null)
                    rb2D.linearVelocity = new Vector2(rb2D.linearVelocity.x, jumpForce);
                else if (movementMode == MovementMode._3D && rb != null)
                    rb.linearVelocity = new Vector3(rb.linearVelocity.x, jumpForce, rb.linearVelocity.z);

                isGrounded = false;
                PlayJumpAnimation();
            }
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (movementMode == MovementMode._3D) isGrounded = true;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            if (movementMode == MovementMode._2D) isGrounded = true;
        }

        void Flip2D(bool faceRight)
        {
            facingRight = faceRight;
            float xScale = Mathf.Abs(originalScale.x);
            transform.localScale = new Vector3(faceRight ? xScale : -xScale, originalScale.y, originalScale.z);
        }

        /// <summary>Returns the current normalised movement input from keyboard or gamepad.</summary>
        Vector2 ReadMoveInput()
        {
            Vector2 input = Vector2.zero;

            if (Gamepad.current != null)
                input = Gamepad.current.leftStick.ReadValue();

            if (Keyboard.current != null)
            {
                if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) input.x -= 1f;
                if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) input.x += 1f;
                if (Keyboard.current.sKey.isPressed || Keyboard.current.downArrowKey.isPressed) input.y -= 1f;
                if (Keyboard.current.wKey.isPressed || Keyboard.current.upArrowKey.isPressed) input.y += 1f;
            }

            return Vector2.ClampMagnitude(input, 1f);
        }

        // ── Animation ────────────────────────────────────────────────────────────

        /// <summary>Builds the override controller and wires clips. Called once in Start.</summary>
        void SetupAnimator()
        {
            if (animator == null)
                return;

            RuntimeAnimatorController baseController = BuildBaseController();
            if (baseController == null)
                return;

            overrideController = new AnimatorOverrideController(baseController);
            ApplyClipOverrides();
            animator.runtimeAnimatorController = overrideController;
        }

        /// <summary>Swaps the assigned run and jump clips into the override controller.</summary>
        void ApplyClipOverrides()
        {
            if (overrideController == null)
                return;

            var overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            overrideController.GetOverrides(overrides);

            for (int i = 0; i < overrides.Count; i++)
            {
                string clipName = overrides[i].Key?.name;
                if (clipName == IdleStateName && idleClip != null)
                    overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, idleClip);
                else if (clipName == RunStateName && runClip != null)
                    overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, runClip);
                else if (clipName == JumpStateName && jumpClip != null)
                    overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, jumpClip);
            }

            overrideController.ApplyOverrides(overrides);
        }

        /// <summary>
        /// Drives animation each frame using direct Animator.Play calls — no Animator
        /// parameters or state machine transitions are used. Jump blocks all other state
        /// changes until the clip completes its first full play, regardless of whether
        /// the clip is marked as looping. Run only plays while input is held and canMove
        /// is true.
        /// </summary>
        void UpdateAnimator()
        {
            if (animator == null)
                return;

            animator.speed = animationSpeed;

            if (isPlayingJump)
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                bool jumpDone = info.IsName(JumpStateName) && info.normalizedTime >= 1f;
                if (!jumpDone)
                    return; // hold until first play-through completes

                isPlayingJump = false;
            }

            bool isMoving = canMove && ReadMoveInput().magnitude > 0.1f;
            AnimState targetState = isMoving ? AnimState.Run : AnimState.Idle;

            if (targetState == currentAnimState)
                return;

            currentAnimState = targetState;
            animator.Play(targetState == AnimState.Run ? RunStateHash : IdleStateHash, 0);
        }

        /// <summary>Plays the jump clip exactly once from the start, blocking run and idle until done.</summary>
        void PlayJumpAnimation()
        {
            if (animator == null)
                return;

            isPlayingJump = true;
            currentAnimState = AnimState.Jump;
            animator.Play(JumpStateHash, 0, 0f); // normalizedTime 0 forces playback from the beginning
        }

        RuntimeAnimatorController BuildBaseController()
        {
#if UNITY_EDITOR
            return BuildEditorController();
#else
            if (animator.runtimeAnimatorController != null)
                return animator.runtimeAnimatorController;

            Debug.LogError("DemoPlayerController: No Animator Controller assigned. Assign one with Idle, Run, and Jump states.");
            return null;
#endif
        }

#if UNITY_EDITOR
        /// <summary>
        /// Creates a minimal AnimatorController with Idle, Run, and Jump states.
        /// No transitions are defined — all state switching is done via Animator.Play().
        /// </summary>
        RuntimeAnimatorController BuildEditorController()
        {
            var controller = new AnimatorController();
            controller.name = "DemoPlayerAnimator_Runtime";
            controller.AddLayer("Base Layer");

            var stateMachine = controller.layers[0].stateMachine;

            // Placeholder clips — replaced by the override controller with the assigned clips.
            var idlePlaceholder = new AnimationClip { name = IdleStateName };
            var runPlaceholder  = new AnimationClip { name = RunStateName  };
            var jumpPlaceholder = new AnimationClip { name = JumpStateName };

            var idleState = stateMachine.AddState(IdleStateName);
            var runState  = stateMachine.AddState(RunStateName);
            var jumpState = stateMachine.AddState(JumpStateName);

            idleState.motion = idlePlaceholder;
            runState.motion  = runPlaceholder;
            jumpState.motion = jumpPlaceholder;

            stateMachine.defaultState = idleState;

            // No transitions needed — Animator.Play() is used exclusively from code.
            return controller;
        }
#endif
    }
}
