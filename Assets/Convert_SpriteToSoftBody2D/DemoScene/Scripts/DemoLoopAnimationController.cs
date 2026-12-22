using UnityEngine;

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    /// <summary>
    /// Plays a single animation clip on loop. Useful for idle characters,
    /// environmental props, or any object that needs a continuously looping animation.
    /// </summary>
    public class DemoLoopAnimationController : MonoBehaviour
    {
        [Header("Animation")]
        public Animator animator;
        public AnimationClip clip;
        [Tooltip("Multiplier applied to the playback speed of the clip.")]
        public float animationSpeed = 1f;

        private AnimatorOverrideController overrideController;

        private const string LoopStateName = "Loop";
        private static readonly int LoopStateHash = Animator.StringToHash(LoopStateName);

        void Start()
        {
            if (animator == null)
            {
                Debug.LogError("DemoLoopAnimationController: No Animator assigned.", this);
                return;
            }

            SetupAnimator();
        }

        void Update()
        {
            if (animator != null)
                animator.speed = animationSpeed;
        }

        /// <summary>Builds the override controller, wires the clip, and starts playback.</summary>
        void SetupAnimator()
        {
            RuntimeAnimatorController baseController = BuildBaseController();
            if (baseController == null) return;

            overrideController = new AnimatorOverrideController(baseController);
            ApplyClipOverride();
            animator.runtimeAnimatorController = overrideController;
        }

        void ApplyClipOverride()
        {
            if (overrideController == null || clip == null) return;

            var overrides = new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>>();
            overrideController.GetOverrides(overrides);

            for (int i = 0; i < overrides.Count; i++)
            {
                if (overrides[i].Key?.name == LoopStateName)
                {
                    overrides[i] = new System.Collections.Generic.KeyValuePair<AnimationClip, AnimationClip>(overrides[i].Key, clip);
                    break;
                }
            }

            overrideController.ApplyOverrides(overrides);
        }

        RuntimeAnimatorController BuildBaseController()
        {
#if UNITY_EDITOR
            return BuildEditorController();
#else
            if (animator.runtimeAnimatorController != null)
                return animator.runtimeAnimatorController;
            Debug.LogError("DemoLoopAnimationController: No Animator Controller assigned. Assign one with a Loop state.");
            return null;
#endif
        }

#if UNITY_EDITOR
        UnityEditor.Animations.AnimatorController BuildEditorController()
        {
            var controller = new UnityEditor.Animations.AnimatorController();
            controller.name = "DemoLoopAnimator_Runtime";
            controller.AddLayer("Base Layer");

            var stateMachine = controller.layers[0].stateMachine;
            var loopPlaceholder = new AnimationClip { name = LoopStateName };

            var loopState = stateMachine.AddState(LoopStateName);
            loopState.motion = loopPlaceholder;
            stateMachine.defaultState = loopState;

            return controller;
        }
#endif
    }
}
