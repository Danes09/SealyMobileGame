/*
 * Created by : Danesvar Neelamagam
 * Founder of : RoundBox Games
 */

using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;
using UnityEngine.Serialization;

namespace RoundBoxGames.SpriteSoftBody2D
{

    /// <summary>
    /// Physics-driven soft body that deforms a Sprite's mesh or drives a SpriteShapeController
    /// spline to follow a ring of physics points.
    /// Requires a SpriteRenderer on the same GameObject. In MeshDeformation mode, the
    /// MeshFilter/MeshRenderer live on a child GameObject to avoid the SpriteRenderer conflict.
    /// In SpriteShapeSpline mode, a SpriteShapeController is driven directly.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(Rigidbody2D))]
    public partial class SpriteSoftBody2D : MonoBehaviour
    {
        // ─── Render Mode ──────────────────────────────────────────────────────────
        public enum SoftBodyRenderMode
        {
            /// <summary>Deforms the sprite's own mesh vertices to follow the physics ring (original mode).</summary>
            MeshDeformation,

            /// <summary>Drives the control points of a SpriteShapeController's spline.
            /// Gives a smoother, fill-based silhouette — great for organic blob characters.</summary>
            SpriteShapeSpline,
        }

        [Header("Render Mode")]
        [SerializeField, Tooltip(
            "SpriteShapeSpline (default) — drives a SpriteShapeController spline so the body renders as " +
            "a smooth filled outline. Uses a custom fill shader to rotate the UV with the physics body. " +
            "Best for organic blobs and conversion tools.\n\n" +
            "MeshDeformation — deforms the sprite's own mesh vertices each frame. UV rotation is " +
            "inherent: vertices move with the physics ring so the texture always follows. " +
            "Best when the sprite already has a well-triangulated mesh or you need pixel-perfect texture tracking.")]
        private SoftBodyRenderMode renderMode = SoftBodyRenderMode.MeshDeformation;

        [SerializeField, Tooltip(
            "SpriteShapeSpline mode only. Assign the SpriteShapeController that will be driven. " +
            "It must have a profile with Fill enabled. Its spline will be fully rebuilt on Setup.")]
        private SpriteShapeController spriteShapeController;

        [SerializeField, Tooltip(
            "SpriteShapeSpline mode only. Optional SpriteShape (profile) asset to assign to the auto-created " +
            "SpriteShapeController. Prevents the 'Assign a SpriteShapeProfile' console warning. " +
            "Leave empty if you prefer to assign the profile manually on the child controller.")]
        private SpriteShape spriteShapeProfile;

        [SerializeField, Range(0.1f, 1f), Tooltip(
            "SpriteShapeSpline mode only. Controls the length of Catmull-Rom tangents at each " +
            "spline point. Higher = more rounded curves.")]
        private float splineTangentStrength = 0.33f;

        // ─── Mesh Cache ───────────────────────────────────────────────────────────
        [SerializeField, Tooltip(
            "Optional per-component override for the mesh cache folder.\n\n" +
            "Leave empty to use the project-wide Global Cache Folder set in the Inspector's " +
            "Mesh Cache section or via Tools > SpriteSoftBody2D > Mesh Cache Settings.\n\n" +
            "When set, this component saves its .mesh asset here instead, allowing different " +
            "characters or scenes to use separate folders " +
            "(e.g. Assets/Characters/Hero/MeshCache vs Assets/Platforms/MeshCache).\n\n" +
            "The folder must exist before Setup is called — use the Browse button in the Inspector.")]
        private string meshCacheFolder = "";

        /// <summary>
        /// Default mesh cache path used when <see cref="meshCacheFolder"/> is null or empty.
        /// </summary>
        private const string DefaultMeshCacheFolder = "Assets/Convert_SpriteToSoftBody2D/MeshCache";

        // ─── Material Cache ───────────────────────────────────────────────────────
        [SerializeField, Tooltip(
            "Optional per-component override for the material cache folder.\n\n" +
            "Leave empty to use the project-wide Global Cache Folder set in the Inspector's " +
            "Material Cache section or via Tools > SpriteSoftBody2D > Material Cache Settings.\n\n" +
            "When set, this component saves its .mat asset here instead, allowing different " +
            "characters or scenes to use separate folders " +
            "(e.g. Assets/Characters/Hero/MaterialCache vs Assets/Platforms/MaterialCache).\n\n" +
            "The folder must exist before Setup is called — use the Browse button in the Inspector.")]
        private string materialCacheFolder = "";

        /// <summary>
        /// Default material cache path used when <see cref="materialCacheFolder"/> is null or empty.
        /// </summary>
        private const string DefaultMaterialCacheFolder = "Assets/Convert_SpriteToSoftBody2D/MaterialCache";

        // ─── Body ─────────────────────────────────────────────────────────────────
        [Header("Body")]
        [SerializeField, Tooltip("Number of physics ring points.")]
        private int pointCount = 12;

        [SerializeField, Tooltip("Radius of the ring in local units. Overridden by the sprite bounds when Auto Size From Sprite is enabled.")]
        private float bodyRadius = 0.5f;

        [SerializeField, Tooltip("Automatically derive bodyRadius from the sprite's bounding box half-extent.")]
        private bool autoSizeFromSprite = true;

        [SerializeField, Tooltip(
            "Distribute ring points along the sprite's physics outline instead of a circle. " +
            "Requires the sprite to have a physics shape — open Sprite Editor → Physics Shape and " +
            "generate or draw one. Falls back to circular if no shape is found.")]
        private bool useSpriteSilhouette = true;

        [SerializeField, Tooltip("Radius of each ring point's CircleCollider2D.")]
        private float pointRadius = 0.05f;

        [SerializeField, Tooltip("Mass of each ring point Rigidbody2D.")]
        private float pointMass = 0.3f;

        [SerializeField, Tooltip("Linear drag applied to each ring point Rigidbody2D.")]
        private float pointLinearDamping = 0.5f;

        // ─── Springs ──────────────────────────────────────────────────────────────
        [Header("Springs")]
        [SerializeField, Tooltip("Spring frequency for neighbour and radial springs. Higher = stiffer.")]
        private float frequency = 4f;

        [SerializeField, Range(0f, 1f), Tooltip("Damping ratio for all springs.")]
        private float dampingRatio = 0.5f;

        [SerializeField, Range(1f, 3f), Tooltip("Leash length multiplier. Points cannot stretch beyond restDistance × this value.")]
        private float maxStretchMultiplier = 1.3f;

        [SerializeField, Tooltip("Add extra radial springs from each ring point to the anchor body for shape retention. Best used when main body rigidbady is kinematic")]
        private bool enableCenterSprings = false; //issue where centre spring may pull the whole body down if the anchor is not kinematic

        [SerializeField, Range(0f, 2f), Tooltip("Frequency scale applied to center springs relative to the main frequency.")]
        private float centerFrequencyScale = 0.6f;

        [SerializeField, Range(0, 8), Tooltip("Cross-connect each ring point to the point N steps away. 0 = disabled.")]
        private int crossConnectionStep = 0;

        [SerializeField, Range(0f, 2f), Tooltip("Frequency scale applied to cross-connection springs.")]
        private float crossFrequencyScale = 0.7f;

        [SerializeField, Tooltip(
            "Give each ring point its own kinematic rest anchor at its exact spawn position. " +
            "A spring with distance=0 pulls every point back to where it started, regardless of " +
            "shape, pivot, or concavity. Recommended for silhouette mode. " +
            "Replaces the radial center spring when enabled.")]
        private bool useRestPositionSprings = false;

        [SerializeField, Tooltip("Spring frequency for rest-position springs. Higher = snappier return to original shape.")]
        private float restPositionFrequency = 6f;

        [SerializeField, Range(0f, 1f), Tooltip("Damping ratio for rest-position springs.")]
        private float restPositionDampingRatio = 0.7f;

        [SerializeField, Tooltip(
            "When enabled, adds a hard distance cap (leash) between each ring point and its rest anchor. " +
            "The ring point cannot stretch further than restLeashMultiplier × bodyRadius from its rest position, " +
            "regardless of how fast the parent moves. This directly limits the lag distance visible when " +
            "the character moves quickly. Disable to allow unlimited stretch (pure spring behaviour).")]
        private bool enableRestLeash = false;

        [SerializeField, Range(0.01f, 2f), Tooltip(
            "Maximum distance a ring point is allowed to be from its rest anchor, expressed as a " +
            "multiplier of the body radius. Lower values keep points tightly locked to their rest " +
            "positions (less lag, less jiggle freedom). Higher values allow more stretch before the " +
            "leash engages. Recommended starting range for jiggle: 0.1–0.5.")]
        private float restLeashMultiplier = 0.3f;

        // ─── Centre Point ─────────────────────────────────────────────────────────
        [SerializeField, Tooltip(
            "Spawns a free-moving Rigidbody2D at the body's centre, connected to the anchor by a " +
            "spring and to every ring point by individual springs.\n\n" +
            "Unlike static centre springs (which pull toward a fixed position), this centre body " +
            "floats and lags when the character accelerates — producing natural squash and stretch " +
            "jiggle automatically with no animation code.\n\n" +
            "Can coexist with Rest Position Springs.\n\n" +
            "Requires Re-Setup.")]
        private bool enableCentrePoint = false;

        [SerializeField, Tooltip(
            "Mass of the centre body. Lower = more responsive, snappier bounce. " +
            "Higher = more inertia, slower and heavier squash. " +
            "Recommended: 0.1–0.5.")]
        private float centrePointMass = 0.3f;

        [SerializeField, Range(0.1f, 2f), Tooltip(
            "Frequency of the centre→ring springs as a multiplier of the main Frequency. " +
            "Below 1.0 → soft core with a lot of play. " +
            "Above 1.0 → stiff core, ring points stay tightly around the centre. " +
            "Recommended: 0.6–1.0.")]
        private float centreSpringFrequencyScale = 0.8f;

        [SerializeField, Range(0.01f, 1f), Tooltip(
            "Damping ratio for centre→ring springs. " +
            "Higher → less oscillation when the centre bounces. " +
            "Recommended: 0.4–0.7.")]
        private float centreSpringDampingRatio = 0.5f;

        [SerializeField, Range(1f, 3f), Tooltip(
            "Maximum distance from the centre body to any ring point as a multiplier of the rest " +
            "distance. Clamps stretch so the spring network cannot tear apart. " +
            "Recommended: 1.2–1.6.")]
        private float centreMaxStretchMultiplier = 1.4f;

        [SerializeField, Tooltip(
            "Adds a CircleCollider2D to the centre point that physically pushes ring points outward " +
            "from inside the body.\n\n" +
            "Because this collider belongs to the centre body's own Rigidbody2D (not the character's), " +
            "ring point contacts apply forces to the centre — NOT to the character. This makes the " +
            "centre push collider a zero-penalty internal skeleton replacement.\n\n" +
            "Ring points still deform around external objects normally.")]
        private bool centrePushCollider = false;

        [SerializeField, Range(0.02f, 0.9f), Tooltip(
            "Radius of the centre push collider in local units. " +
            "Size it to match the inner region of the sprite — ring points touching this boundary " +
            "are pushed outward, preventing inward collapse without transferring force to the character.")]
        private float centreColliderRadius = 0.15f;

        // ─── Auto-Repair ──────────────────────────────────────────────────────────
        [SerializeField, Tooltip(
            "Monitors ring point positions each physics step. If any point escapes beyond the " +
            "repair boundary, or the body area collapses or explodes beyond thresholds, " +
            "RecoverShape() is called automatically after the cooldown.\n\n" +
            "An orange gizmo circle marks the escape boundary in the Scene view so you can " +
            "size it around the soft body's normal jiggle range.")]
        private bool enableAutoRepair = false;

        [SerializeField, Range(1.1f, 5f), Tooltip(
            "Ring points farther from the body centre than bodyRadius × this multiplier trigger a " +
            "repair. The orange gizmo circle shows this boundary. " +
            "Set large enough to allow normal jiggle (1.5–2.0 is a good starting point) but tight " +
            "enough to catch explosions or escaped points.")]
        private float repairEscapeMultiplier = 1.8f;

        [SerializeField, Range(1.2f, 8f), Tooltip(
            "Repair triggers when the current body area exceeds restArea × this value. " +
            "Catches a body that has blown apart and expanded too far. " +
            "Recommended: 2.0–3.0.")]
        private float repairExpansionThreshold = 2.5f;

        [SerializeField, Range(0.02f, 0.5f), Tooltip(
            "Repair triggers when the current body area drops below restArea × this value. " +
            "Catches a body that has fully collapsed inward. " +
            "Recommended: 0.1–0.2.")]
        private float repairCollapseThreshold = 0.15f;

        [SerializeField, Range(0.2f, 10f), Tooltip(
            "Minimum seconds between successive auto-repairs. " +
            "Prevents rapid oscillating repairs from fighting the physics solver. " +
            "Recommended: 1.0–3.0.")]
        private float repairCooldown = 2f;

        // ─── Morph Bounds ─────────────────────────────────────────────────────────
        // ─── Morph Bounds ─────────────────────────────────────────────────────────
        /// <summary>How the Morph Bounds feature decides whether a ring point is "in bounds".</summary>
        public enum MorphBoundsMode
        {
            /// <summary>
            /// A continuous signed-distance band follows the sprite's primary Physics Shape.
            /// Ring points may move outward/inward by the configured offsets; inner offset zero
            /// disables the inward limit. Interior lattice points use only the outer limit.
            /// Green gizmo = outer contour. Red gizmo = inner contour.
            /// </summary>
            SpriteOutline,

            /// <summary>
            /// Each ring point has its own circular drawable radius centred on its rest/spawn position.
            /// If the point drifts further than Morph Radius from that rest position, the mesh vertex
            /// freezes at the last in-bounds local position. Best paired with Rest Position Springs.
            /// Yellow circles in the Scene view show each point's drawable zone.
            /// </summary>
            PerPointRadius,
        }

        [SerializeField, Tooltip(
            "Constrains visual deformation handles, not physics. Out-of-bounds handles use their " +
            "live rest anchor, or their last in-bounds local position if no anchor exists.\n\n" +
            "Mode and offsets apply live. Re-Setup after changing the source sprite, its Physics Shape, " +
            "or the ring setup.")]
        private bool enableMorphBounds = false;

        [SerializeField, Tooltip(
            "SpriteOutline — a continuous band around the sprite's primary Physics Shape, following " +
            "live rest anchors. Falls back to the spawn ring when no usable shape exists.\n\n" +
            "PerPointRadius — each ring point has its own circular drawable zone centred on its " +
            "rest/spawn position. Best paired with Rest Position Springs.")]
        private MorphBoundsMode morphBoundsMode = MorphBoundsMode.PerPointRadius;

        [SerializeField, Range(0f, 0.5f), Tooltip(
            "SpriteOutline mode only.\n" +
            "Maximum outward distance from the sprite contour in local units. " +
            "0 = no outward movement. Green gizmo = outer contour. Recommended: 0.05–0.15.")]
        private float morphOuterOffset = 0.1f;

        [SerializeField, Range(0f, 0.5f), Tooltip(
            "SpriteOutline mode only.\n" +
            "Maximum inward distance from the sprite contour in local units. " +
            "0 disables the inward limit. Interior lattice points do not use this limit.\n" +
            "Red gizmo = inner contour. Recommended: 0.05–0.2.")]
        private float morphInnerOffset = 0.05f;

        [SerializeField, Range(0.01f, 1f), Tooltip(
            "PerPointRadius mode only.\n" +
            "Maximum distance (in local units) a ring point's mesh vertex is allowed to move from " +
            "its rest/spawn position. When the physics point drifts further than this radius, " +
            "the drawn vertex freezes at the last in-bounds local position.\n" +
            "Yellow circles in the Scene view show each point's drawable zone.\n" +
            "Recommended: 0.05–0.2. Increase until normal jiggle looks right.")]
        private float morphPointRadius = 0.08f;

        // ─── Ripple Propagation ───────────────────────────────────────────────────
        [Header("Ripple Propagation")]
        [SerializeField, Tooltip(
            "Enables wave-propagation ripple physics.\n\n" +
            "When a ring point receives a sudden velocity spike (collision, impulse, or external " +
            "force), a sine-pulse wave is generated and travels around the ring in both directions, " +
            "applying a brief radial outward force to each point as the wavefront passes.\n\n" +
            "The result is a visible jello/jiggle ripple — the impact site deforms first, then the " +
            "deformation wave travels to the opposite side of the body. Works on top of the normal " +
            "spring network with no changes to the physics setup.\n\n" +
            "Use TriggerRippleAt() in code to fire ripples from gameplay events (e.g. taking damage).")]
        private bool enableRipple = false;

        [SerializeField, Range(0.5f, 20f), Tooltip(
            "How fast the ripple wavefront travels around the ring, measured in ring-steps per second.\n\n" +
            "At the default speed of 6 with 12 ring points, the wave reaches the opposite side in ~1 s. " +
            "Higher = snappier ripple, lower = slow jello wobble.\n" +
            "Recommended: 4–10 for jiggle physics, 2–4 for very slow jello.")]
        private float ripplePropagationSpeed = 6f;

        [SerializeField, Range(0f, 50f), Tooltip(
            "Peak force (in Newtons) applied to each ring point as the wavefront passes through it.\n\n" +
            "The actual impulse is modulated by a sine envelope, spatial decay, and time fade, so " +
            "points near the origin get the full force while distant points get a fraction.\n" +
            "Recommended: 5–20 for subtle jiggle, 20–40 for exaggerated jello.")]
        private float rippleForce = 10f;

        [SerializeField, Range(0f, 5f), Tooltip(
            "Exponential decay of the ripple force with ring distance from the origin.\n\n" +
            "0 = no decay (all points hit equally hard regardless of distance).\n" +
            "Higher = the ripple fades out quickly and only nearby points are affected.\n" +
            "Recommended: 0.2–0.8 for a natural travelling wave; 0 for a full-body jello shake.")]
        private float rippleSpatialDecay = 0.3f;

        [SerializeField, Range(0f, 10f), Tooltip(
            "Exponential decay of the ripple force over time.\n\n" +
            "Controls how quickly the wave dies after it was created, independent of how far it has " +
            "travelled. Higher = short sharp pop; lower = long ringing resonance.\n" +
            "Recommended: 1–4.")]
        private float rippleTimeFade = 2f;

        [SerializeField, Range(0.1f, 5f), Tooltip(
            "Width of the sine pulse in ring-steps.\n\n" +
            "1 = narrow pulse that only affects one ring point at a time as it passes.\n" +
            "3 = wide pulse that gently raises several points simultaneously.\n" +
            "Recommended: 1–2 for a crisp wave; 2–4 for soft jello.")]
        private float rippleWaveWidth = 1.5f;

        [SerializeField, Range(0f, 30f), Tooltip(
            "Minimum speed increase (units/s) a ring point must gain in one FixedUpdate to be " +
            "treated as a collision and trigger a ripple.\n\n" +
            "Lower threshold = more sensitive (ripples from gentle touches).\n" +
            "Higher threshold = only strong hits trigger ripples.\n" +
            "Recommended: 1–5 for gameplay physics; 0.5–2 for jiggle physics.")]
        private float rippleVelocityThreshold = 2f;

        [SerializeField, Range(1, 8), Tooltip(
            "Maximum number of ripple waves that can be active simultaneously.\n\n" +
            "When the cap is reached, the oldest wave is evicted to make room for the new one. " +
            "4 is more than enough for normal gameplay. Increase only for very high-frequency impacts.")]
        private int rippleMaxConcurrent = 4;

        // ─── Partial Soft Body ────────────────────────────────────────────────────
        [SerializeField, Tooltip(
            "Enables Partial Soft Body mode.\n\n" +
            "Requires 'Use Rest Position Springs' to be ON — rest points are the frozen reference positions.\n\n" +
            "When active the ring is split into two arcs:\n" +
            "  • Soft arc  — mesh follows the live physics points (jiggle).\n" +
            "  • Frozen arc — ring bodies follow their rest anchors. Mesh vertices whose strongest " +
            "handle is frozen stay at rest.\n\n" +
            "Use the Frozen Arc slider to choose which portion of the ring is frozen, or paint " +
            "individual points using the Scene-view paint tool.\n" +
            "Gizmos show the two arcs in distinct colours when this is enabled.")]
        private bool usePartialSoftBody = false;

        /// <summary>Normalised [0, 1] start of the frozen arc (maps to ring-point indices).</summary>
        [SerializeField, Range(0f, 1f)] private float partialFrozenStart = 0f;
        /// <summary>Normalised [0, 1] end of the frozen arc (maps to ring-point indices).</summary>
        [SerializeField, Range(0f, 1f)] private float partialFrozenEnd = 0.5f;
        /// <summary>
        /// Shifts which physical ring point is treated as index 0 for the frozen arc calculation.
        /// 0 = no shift (first spawned point is index 0); 0.5 = the halfway point becomes index 0.
        /// Lets you rotate the soft/frozen split without touching the arc start/end values.
        /// </summary>
        [SerializeField, Range(0f, 1f)] private float partialRingOffset = 0f;

        /// <summary>
        /// Per-point paint-mode frozen overrides for the outer ring.
        /// When length matches <see cref="pointCount"/>, this array takes precedence over the
        /// Frozen Arc slider math. True = frozen, false = soft.
        /// Populated by the Scene-view paint tool in the custom editor.
        /// </summary>
        [HideInInspector, SerializeField]
        private bool[] partialPaintMask;

        // ─── Chain Links ──────────────────────────────────────────────────────────
        [Header("Chain Links (Physical Skin)")]
        [SerializeField, Tooltip(
            "Spawn rigid capsule segments between adjacent physics ring points to simulate a physical skin. " +
            "Adds surface friction and prevents objects from slipping through the ring gaps.")]
        private bool enableChainLinks = false;

        [SerializeField, Range(0.01f, 0.3f), Tooltip("Half-thickness of each chain-link capsule in local units.")]
        private float chainLinkThickness = 0.04f;

        [SerializeField, Tooltip("Mass of each chain-link Rigidbody2D.")]
        private float chainLinkMass = 0.05f;

        [SerializeField, Tooltip(
            "Linear damping applied to each chain-link Rigidbody2D independently of the ring point damping. " +
            "Higher values make the skin layer drag and resist fast movement, while the interior ring points " +
            "can still move freely. Simulates the high-friction outer skin layer of flesh over a softer interior. " +
            "0 = no extra skin drag. Recommended range for flesh: 2–5.")]
        private float chainLinkLinearDamping = 0f;

        [SerializeField, Tooltip("Physics material applied to chain-link colliders (friction / bounciness).")]
        private PhysicsMaterial2D chainLinkMaterial;

        // ─── Flesh Feel ───────────────────────────────────────────────────────────
        [Header("Flesh Feel")]
        [SerializeField, Tooltip(
            "When enabled, applies nonlinear (hardening) stiffness to ring point springs. " +
            "At small deformations the spring behaves normally. Once stretch exceeds the hardening threshold " +
            "an extra squared restoring force is added, making the body much stiffer under heavy compression " +
            "or stretch. This is the defining physical property of biological tissue — soft when gently pressed, " +
            "firm when deformed heavily. Has no effect when disabled.")]
        private bool enableStiffnessHardening = false;

        [SerializeField, Range(0f, 10f), Tooltip(
            "Strength of the nonlinear stiffness force added on top of the normal spring. " +
            "Force scales as stiffnessHardening × (excessStretch²) per point per FixedUpdate. " +
            "0 = no hardening. Recommended range for flesh jiggle: 1.5–4.")]
        private float stiffnessHardening = 2f;

        [SerializeField, Range(0f, 1f), Tooltip(
            "Fractional spring stretch (relative to rest distance) that must be exceeded before " +
            "hardening kicks in. 0.1 means hardening starts once the spring is stretched or compressed " +
            "by more than 10% of its rest length. Lower = hardening starts sooner. " +
            "Recommended: 0.05–0.15 for flesh.")]
        private float hardeningThreshold = 0.1f;

        [SerializeField, Tooltip(
            "When enabled, applies velocity-dependent (viscous) drag to every ring point each FixedUpdate. " +
            "Unlike the linear Rigidbody2D damping, viscous drag scales with velocity squared — " +
            "it barely resists slow wobble but strongly kills fast oscillation. " +
            "This gives the characteristic 'thud and stop' feel of flesh rather than the endless " +
            "ringing oscillation of jelly. Has no effect when disabled.")]
        private bool enableViscousDamping = false;

        [SerializeField, Range(0f, 10f), Tooltip(
            "Strength of the velocity-squared drag force applied to each ring point. " +
            "Force = -velocity × viscousDamping × speed. " +
            "0 = no viscous drag. Recommended range for flesh jiggle: 1–3. " +
            "Very high values (> 6) will make the body feel stuck in molasses.")]
        private float viscousDamping = 1.5f;

        // ─── Pressure ─────────────────────────────────────────────────────────────
        [Header("Pressure")]
        [SerializeField, Tooltip("Simulate internal pressure that resists area loss (blob/balloon feel).")]
        private bool enablePressure = false;

        [SerializeField, Tooltip("Strength of the outward pressure force when the area shrinks below rest area.")]
        private float pressureStrength = 5f;

        [SerializeField, Range(0f, 1f), Tooltip("Fraction of pressure force subtracted as damping per edge.")]
        private float pressureDamping = 0.05f;

        // ─── Collision ────────────────────────────────────────────────────────────
        [Header("Collision")]
        [SerializeField, Tooltip("Physics material applied to ring point colliders (friction / bounciness).")]
        private PhysicsMaterial2D surfaceMaterial;

        [SerializeField, Tooltip("Layer assigned to every ring point GameObject. Determines which Physics 2D Layer Collision Matrix rows apply to the ring.")]
        private int pointLayer = 0;

        [SerializeField, Tooltip("Tag assigned to every ring point GameObject. Leave empty to keep the default 'Untagged' tag.")]
        private string ringPointTag = "Untagged";

        [SerializeField, Tooltip("Prevent ring points from colliding with each other and with ancestor colliders.")]
        private bool ignoreInternalCollisions = true;

        // ─── Outline Offset ──────────────────────────────────────────────────────────
        [Header("Outline Offset")]
        [FormerlySerializedAs("ringScale")]
        [SerializeField, Range(0.5f, 1.5f), Tooltip(
            "Uniformly scales all ring point positions outward (> 1) or inward (< 1) from the " +
            "centroid. Use values slightly above 1 to close the small gap that appears between " +
            "the visual outline and external colliders, or below 1 to shrink the collision ring " +
            "inside the sprite boundary. Default 1 = no change.")]
        private float outlineScale = 1f;

        [FormerlySerializedAs("ringOffset")]
        [SerializeField, Tooltip(
            "Shifts the entire ring outline by this amount in local space. " +
            "X moves the ring outline left/right; Y moves it up/down. " +
            "Useful when the sprite's visual centre does not align with its physics centroid.")]
        private Vector2 outlineOffset = Vector2.zero;

        // ─── Component Override Settings ──────────────────────────────────────────
        [Header("Component Override Settings")]
        [SerializeField, Tooltip(
            "When enabled, the fields below are applied to ALL generated ring point Rigidbody2Ds and " +
            "CircleCollider2Ds as a batch — useful for changing layer overrides, collision filters, etc. " +
            "without opening each component individually. Disable to manage components one by one.")]
        private bool useComponentOverrides = false;

        private const float DefaultPointGravityScale = 0f;

        [SerializeField, Tooltip("Gravity scale when component overrides are enabled. 0 = no gravity, 1 = normal gravity, negative = reversed gravity.")]
        private float pointGravityScale = DefaultPointGravityScale;

        private float EffectivePointGravityScale =>
            useComponentOverrides ? pointGravityScale : DefaultPointGravityScale;

        [SerializeField, Tooltip("Interpolation mode for every ring point Rigidbody2D. Interpolate gives the smoothest visual result at the cost of one frame of latency.")]
        private RigidbodyInterpolation2D pointInterpolation = RigidbodyInterpolation2D.Interpolate;

        [SerializeField, Tooltip(
            "Collision detection mode for every ring point Rigidbody2D.\n\n" +
            "Discrete (default) — cheapest; suitable for all static or slow-moving soft bodies.\n" +
            "Continuous — expensive sweep tests every fixed step; only needed if points are fast enough to tunnel through thin colliders.")]
        private CollisionDetectionMode2D pointCollisionDetection = CollisionDetectionMode2D.Discrete;

        [SerializeField, Tooltip("includeLayers mask applied to every ring point Rigidbody2D.")]
        private LayerMask rbIncludeLayers = ~0;

        [SerializeField, Tooltip("excludeLayers mask applied to every ring point Rigidbody2D.")]
        private LayerMask rbExcludeLayers = 0;

        [SerializeField, Tooltip("includeLayers mask applied to every ring point CircleCollider2D.")]
        private LayerMask colIncludeLayers = ~0;

        [SerializeField, Tooltip("excludeLayers mask applied to every ring point CircleCollider2D.")]
        private LayerMask colExcludeLayers = 0;

        [SerializeField, Tooltip(
            "forceSendLayers mask applied to every ring point CircleCollider2D.\n\n" +
            "Controls which layers ring points are allowed to send contact forces TO.\n\n" +
            "Skeleton use case: exclude the character's layer (e.g. 'Player') so ring points " +
            "cannot transfer collision impulses to the character's Rigidbody2D when pressing against " +
            "an internal skeleton collider. The skeleton still pushes ring points back normally — " +
            "only the reverse force is suppressed. Collision detection is unaffected.")]
        private LayerMask colForceSendLayers = ~0;

        [SerializeField, Tooltip(
            "forceReceiveLayers mask applied to every ring point CircleCollider2D.\n\n" +
            "Controls which layers are allowed to send contact forces TO ring points.\n\n" +
            "Defaults to Everything. Narrow this only if you need ring points to ignore " +
            "pushback from specific layers.")]
        private LayerMask colForceReceiveLayers = ~0;

        [SerializeField, Tooltip("includeLayers mask applied to every lattice point Rigidbody2D.")]
        private LayerMask latticeRbIncludeLayers = ~0;

        [SerializeField, Tooltip("excludeLayers mask applied to every lattice point Rigidbody2D.")]
        private LayerMask latticeRbExcludeLayers = 0;

        [SerializeField, Tooltip("includeLayers mask applied to every lattice point CircleCollider2D.")]
        private LayerMask latticeColIncludeLayers = ~0;

        [SerializeField, Tooltip("excludeLayers mask applied to every lattice point CircleCollider2D.")]
        private LayerMask latticeColExcludeLayers = 0;

        [SerializeField, Tooltip(
            "forceSendLayers mask applied to every lattice point CircleCollider2D.\n\n" +
            "Controls which layers lattice points are allowed to send contact forces TO.")]
        private LayerMask latticeColForceSendLayers = ~0;

        [SerializeField, Tooltip(
            "forceReceiveLayers mask applied to every lattice point CircleCollider2D.\n\n" +
            "Controls which layers are allowed to send contact forces TO lattice points. Defaults to Everything.")]
        private LayerMask latticeColForceReceiveLayers = ~0;

        [SerializeField, Tooltip("Tag assigned to every lattice point GameObject. Leave empty to keep the default 'Untagged' tag.")]
        private string latticePointTag = "Untagged";

        [SerializeField, Tooltip("Tag assigned to every chain link GameObject. Leave empty to keep the default 'Untagged' tag.")]
        private string chainLinkTag = "Untagged";

        [SerializeField, Tooltip("includeLayers mask applied to every chain-link CapsuleCollider2D (when chain links are enabled).")]
        private LayerMask chainColIncludeLayers = ~0;

        [SerializeField, Tooltip("excludeLayers mask applied to every chain-link CapsuleCollider2D (when chain links are enabled).")]
        private LayerMask chainColExcludeLayers = 0;

        [SerializeField, Tooltip(
            "forceSendLayers mask applied to every chain-link CapsuleCollider2D.\n\n" +
            "Mirror of colForceSendLayers for the capsule chain links. " +
            "Set identically to colForceSendLayers when using the internal skeleton approach.")]
        private LayerMask chainColForceSendLayers = ~0;

        [SerializeField, Tooltip(
            "forceReceiveLayers mask applied to every chain-link CapsuleCollider2D.\n\n" +
            "Controls which layers are allowed to send contact forces to chain links. " +
            "Defaults to Everything.")]
        private LayerMask chainColForceReceiveLayers = ~0;

        // ─── Mesh Deformation ─────────────────────────────────────────────────────
        [Header("Mesh Deformation")]
        [SerializeField, Range(0.5f, 10f), Tooltip("Higher = mesh vertices snap more tightly to their nearest physics point.")]
        private float mappingSharpness = 6f;

        // ─── Deformation Smoothing ────────────────────────────────────────────────
        // Runtime cost per soft body per frame:
        //   A — IDW Tuning ................ NONE   (baked during Setup)
        //   B — Ring Handle Smoothing ..... LOW    O(pointCount)
        //   C — Laplacian Mesh Smoothing .. HIGH   O(vertexCount × iterations)
        //   D — Tangent Rotation .......... MED    O(vertexCount × handlesPerVertex)
        //
        // If DeformMesh is a profiler hotspot, disable in this order: C → D → B.
        // A has zero runtime cost and can be left on freely.
        // ─────────────────────────────────────────────────────────────────────────

        // ─── Deformation Smoothing ────────────────────────────────────────────────
        [SerializeField, Tooltip(
            "IDW Tuning — exposes the K-nearest-neighbour count and distance-power exponent " +
            "used when building the per-vertex handle weight map (Grid and SkinnedMeshVertices lattice paths).\n\n" +
            "PERFORMANCE: Cost: NONE at runtime. These values are baked into the weight map " +
            "during Setup() and never re-evaluated per frame. Safe to enable on every soft body.\n\n" +
            "Parameters are baked at Setup time: re-run Setup after changing them.\n\n" +
            "The classic path (no lattice) uses Mapping Sharpness as its equivalent power.\n\n" +
            "Higher Neighbor Count → more handles blend per vertex → smoother, less localised deformation.\n" +
            "Lower IDW Power → broader, softer influence. Higher → tighter, harder snapping to the nearest handle.")]
        private bool enableIDWTuning = false;

        [SerializeField, Range(2, 16), Tooltip(
            "Number of nearest physics handles each mesh vertex blends from.\n" +
            "Default 4. Values above the total handle count have no extra effect.\n\n" +
            "PERFORMANCE: Cost: NONE at runtime — baked during Setup().\n" +
            "Higher values increase Setup() time and the size of the baked weight map, " +
            "but do not affect per-frame cost.\n\n" +
            "Requires re-running Setup after changing.")]
        private int idwNeighborCount = 4;

        [SerializeField, Range(1f, 6f), Tooltip(
            "Exponent applied to inverse distances when computing blending weights (1/d^p IDW).\n" +
            "Default 2. Lower values (1–1.5) spread influence broadly for soft, global deformation.\n" +
            "Higher values (3–6) concentrate influence on the nearest handle — crisper but harder edges.\n\n" +
            "PERFORMANCE: Cost: NONE at runtime — baked during Setup().\n\n" +
            "Requires re-running Setup after changing.")]
        private float idwPower = 2f;

        [SerializeField, Tooltip(
            "Ring Smoothing — blends each ring point's effective handle position with its " +
            "immediate neighbours before the position is used to drive mesh vertex deformation.\n\n" +
            "PERFORMANCE: Cost: LOW. One Jacobi pass over the ring points only — O(pointCount) " +
            "per frame. Independent of mesh vertex count. Safe to leave on even with many soft bodies.\n\n" +
            "Purely runtime — no Setup rebuild needed. Compoundable with IDW Tuning and " +
            "Laplacian Smoothing.\n\n" +
            "Reduces visible seams between adjacent ring-point influence zones, especially at low " +
            "ring counts or large point spacing. Adjust Ring Smooth Strength to control the effect.")]
        private bool enableRingSmoothing = false;

        [SerializeField, Range(0f, 1f), Tooltip(
            "How strongly each ring point's position is blended towards the tri-weighted average " +
            "of itself and its two immediate ring neighbours.\n\n" +
            "PERFORMANCE: Does not affect cost — the Jacobi pass runs regardless of strength " +
            "while this feature is enabled.\n\n" +
            "0 = no change (original behaviour). 1 = fully averaged with neighbours.\n" +
            "0.3–0.6 is a good starting range. Higher values produce more flowing, rounded curves " +
            "but reduce the fidelity of sharp localised deformations.")]
        private float ringSmoothStrength = 0.4f;

        [SerializeField, Tooltip(
            "Laplacian Smoothing — after all physics-driven deformation is applied, runs one or " +
            "more Laplacian averaging passes over the final mesh vertex positions.\n\n" +
            "PERFORMANCE: Cost: HIGH. Runs on EVERY mesh vertex after physics deformation. " +
            "Total work per frame = vertexCount × laplacianIterations neighbour-averaging passes. " +
            "A 500-vertex mesh with 2 iterations performs 1,000 blend operations per soft body per frame. " +
            "Disable this first if the Profiler shows DeformMesh as a hotspot.\n\n" +
            "Purely runtime, no Setup rebuild needed. Compoundable with all other smoothing options.\n" +
            "Very high Strength or Iteration counts can cause mild mesh shrinkage inward.")]
        private bool enableLaplacianSmoothing = false;

        [SerializeField, Range(1, 5), Tooltip(
            "Number of Laplacian averaging passes applied per frame.\n\n" +
            "PERFORMANCE: Cost scales linearly with this value. Total per-frame work = " +
            "vertexCount × iterations. Each additional iteration roughly doubles the cost of the " +
            "Laplacian pass on top of the base physics deformation.\n\n" +
            "1–2 is usually sufficient. More passes produce smoother results at higher CPU cost.\n" +
            "Recommended: 1 for dense meshes; 2 only for very low-vertex meshes.")]
        private int laplacianIterations = 1;

        [SerializeField, Range(0f, 1f), Tooltip(
            "Blend factor for each Laplacian pass.\n\n" +
            "PERFORMANCE: Does not affect cost — the pass runs regardless of blend amount " +
            "while this feature is enabled.\n\n" +
            "0 = no change, 1 = fully averaged with mesh neighbours.\n" +
            "0.2–0.5 is a typical starting range. High values over multiple iterations can cause " +
            "the mesh to shrink slightly inward over time.")]
        private float laplacianStrength = 0.3f;

        [SerializeField, Tooltip(
            "Tangent Rotation — rotates each ring handle's baked vertex offset by the change in " +
            "its ring-segment tangent angle between rest pose and live pose.\n\n" +
            "PERFORMANCE: Cost: MODERATE. Adds two Sin/Cos evaluations per ring-handle " +
            "contribution inside the per-vertex blend loop, so total extra cost = " +
            "vertexCount × (average handles per vertex). Higher vertex counts and higher IDW " +
            "Neighbor Counts make this more expensive. Test with the Profiler before enabling on " +
            "many soft bodies with dense meshes.\n\n" +
            "At rest every vertex has a fixed offset vector from its nearest handle(s). As the ring " +
            "deforms those segments change angle, but normally the baked offset is never rotated to " +
            "match — outline vertices only translate, not pivot, producing angular kinks at the silhouette.\n\n" +
            "When enabled the offset is rotated by the delta between the rest tangent angle and the " +
            "current live tangent angle of each ring segment, so outline vertices pivot around their " +
            "handles as the ring curves. This closely mimics how Linear Blend Skinning bone matrices " +
            "rotate vertex offsets — the primary source of smooth silhouette continuity in Unity's " +
            "Skinned Sprite system.\n\n" +
            "Only affects ring handles (not interior lattice handles). " +
            "Purely runtime — no Setup rebuild needed. Compatible with all other smoothing options.")]
        private bool enableTangentRotation = false;

        [SerializeField, Range(0f, 1f), Tooltip(
            "Blend factor for the tangent rotation contribution.\n\n" +
            "PERFORMANCE: Does not affect cost — the trig and offset rotation run regardless " +
            "of blend amount while this feature is enabled.\n\n" +
            "1.0 = full rotation (closest to LBS behaviour). 0.0 = disabled.\n" +
            "Start at 1.0 and reduce if the outline overshoots on very large deformations.")]
        private float tangentRotationStrength = 1f;

        // ─── LineRenderer Outline ─────────────────────────────────────────────────
        [Header("LineRenderer Outline")]
        [SerializeField, Tooltip("Draw the sprite contour along the deforming ring, or a circular fallback.")]
        private bool enableOutline = false;

        [SerializeField, Tooltip("Assign an existing LineRenderer, or leave empty to create one automatically.")]
        private LineRenderer outlineRenderer;

        [SerializeField, Range(1, 20), Tooltip("Contour samples per pair of ring points. Does not add physics points.")]
        private int outlineSubdivisions = 4;

        [SerializeField, Range(0f, 1f), Tooltip("Higher tension reduces neighboring-point influence during deformation.")]
        private float catmullRomTension = 0.5f;

        // ─── Physics Anchor ───────────────────────────────────────────────────────
        [Header("Physics Anchor")]
        [SerializeField, Tooltip("Set the parent Rigidbody2D to Kinematic so it does not respond to physics forces.")]
        private bool useKinematicAnchor = false;

        [SerializeField, Tooltip("Freeze the parent Rigidbody2D's rotation when not using a kinematic anchor.")]
        private bool freezeAnchorRotation = true;

        // ─── Bone Tracking ────────────────────────────────────────────────────────
        [Header("Bone Tracking (SpriteSkin)")]
        [SerializeField, Tooltip(
            "When enabled, every ring point and lattice rest anchor is driven each FixedUpdate " +
            "using the same linear blend skinning math that SpriteSkin applies to the sprite mesh. " +
            "Each point finds its nearest sprite vertex at setup, reads that vertex's bone weights " +
            "(up to 4 bones), and its kinematic rest anchor follows the weighted blend of those bones " +
            "every frame — animation moves the anchor, physics adds secondary dynamics on top.\n\n" +
            "Requires: Use Rest Position Springs = ON (rest anchors are the driven targets). " +
            "A SpriteSkin component must be present on this GameObject. " +
            "SpriteSkin is automatically disabled at setup to avoid mesh-write conflicts.")]
        private bool useBoneTracking = false;

        [SerializeField, Tooltip(
            "The SpriteSkin component whose bone transforms and sprite bone weights drive the " +
            "rest anchor positions. Usually on this same GameObject. Leave empty — it will be " +
            "found automatically on this GameObject if not assigned.")]
        private SpriteSkin boneTrackingSpriteSkin;

        [SerializeField, Range(0f, 1f), Tooltip(
            "How strongly the bone-driven target position influences the rest anchor position each frame.\n\n" +
            "1.0 = anchor teleports exactly to the skinned position every FixedUpdate (rigid tracking).\n" +
            "0.0 = anchor does not move (same as disabled).\n" +
            "Values below 1 create a smooth lag between the animation and the anchor, giving the " +
            "ring points more time to react and producing a softer secondary dynamic. " +
            "Recommended: 1.0 for tight body parts (arms, legs); 0.5–0.8 for fleshy parts.")]
        private float boneTrackingStrength = 1f;

        [SerializeField, Tooltip(
            "When ON, each rest anchor's position is driven every FixedUpdate to the exact vertex " +
            "position output by SpriteSkin's CPU deformation pass — this accounts for multi-bone " +
            "blending at joint boundaries (shoulder, hip, etc.) and is more accurate than parenting " +
            "alone.\n\n" +
            "SpriteSkin is kept enabled with Force CPU Deformation so its deformed vertex buffer " +
            "stays readable. The SpriteRenderer is hidden because the soft body mesh is the visible " +
            "renderer.\n\n" +
            "Requires Render Mode: Mesh Deformation (uses a child MeshRenderer).")]
        private bool useSpriteSkinVertexSampling = true;

        // ─── Performance ──────────────────────────────────────────────────────────
        [Header("Performance Optimization")]
        [SerializeField, Tooltip(
            "When enabled, all FixedUpdate and Update work (springs, pressure, ripple, mesh deformation, etc.) " +
            "is paused automatically when no camera can see this soft body's mesh, and resumes as soon as it " +
            "becomes visible again.\n\n" +
            "Uses Unity's OnBecameVisible / OnBecameInvisible callbacks on the mesh/shape renderer child.\n\n" +
            "Enable freely — while invisible only lightweight camera-bound checks remain; simulation and deformation stop.\n\n" +
            "Tip: combine with the Visibility Padding option to wake the body slightly before it enters the frame.")]
        private bool enableVisibilityCulling = false;

        [SerializeField, Range(0f, 5f), Tooltip(
            "Extra seconds the simulation continues running after the body becomes invisible before pausing.\n\n" +
            "Prevents a jarring pop when the body re-enters the screen mid-motion. " +
            "0 = pause immediately on invisible. Recommended: 0.5–2.0 s.")]
        private float visibilityCullDelay = 0.5f;

        [SerializeField, Tooltip(
            "When enabled AND Visibility Culling is on, the soft body also wakes up when any active camera " +
            "is within the proximity distance — even if the body is not yet inside the camera's frustum.\n\n" +
            "This prevents a jarring 'pop-in' where the body was asleep and suddenly appears mid-bounce " +
            "the frame it enters the frustum. Set the distance to roughly 1–2 screen widths.\n\n" +
            "NOTE: For 2D games, proximity is measured in the XY plane only (camera Z is ignored), " +
            "so a camera at Z = -10 does not count as 'near' every object in the scene.")]
        private bool enableProximityWake = false;

        [SerializeField, Range(1f, 100f), Tooltip(
            "XY-plane distance (world units) from the soft body's centre to the nearest active camera " +
            "that triggers a wake-up, even if the body is not yet inside the camera's frustum.\n\n" +
            "Set this to roughly 1–2 screen widths. Typical values: 10–30 world units.")]
        private float proximityWakeDistance = 20f;

        [SerializeField, Tooltip(
            "When enabled with Physics Sleep, distance provides an additional off-screen sleep fallback " +
            "when every active camera is farther than Distance Sleep Threshold in the XY plane.\n\n" +
            "A body confirmed visible by its Renderer, or inside SoftBodyCameraManager's padded camera " +
            "bounds, remains awake even when its centre is farther than this threshold.\n\n" +
            "Works with or without Visibility Culling. Combine with Platform Safe (Keep Colliders) " +
            "so other objects can still land on the surface while the platform is sleeping.")]
        private bool enableDistanceSleep = false;

        [SerializeField, Range(1f, 200f), Tooltip(
            "XY-plane distance used only after the body is outside its active camera view. When every " +
            "active camera is farther than this value, Physics Sleep is triggered.\n\n" +
            "Set this beyond the expected interaction distance. Typical: 20–60 world units.")]
        private float distanceSleepThreshold = 30f;

        [SerializeField, Tooltip(
            "When enabled AND Visibility Culling is on, the Rigidbody2D, Collider2D, and Joint2D components " +
            "of all physics points are removed from the Box2D simulation while the body is culled. " +
            "This is the deepest possible CPU saving — it eliminates ALL physics work for every culled point.\n\n" +
            "CAUTION: avoid enabling this on soft bodies that are on moving platforms or that receive " +
            "physics impulses while off-screen, as the body will not respond to those events while asleep. " +
            "Requires Visibility Culling to be ON.")]
        private bool enablePhysicsSleep = false;

        [SerializeField, Tooltip(
            "Controls how Physics Sleep preserves a platform surface:\n\n" +
            "OFF (simulated = false) — removes every generated body and collider from Box2D. " +
            "Maximum saving, but objects can fall through while sleeping.\n\n" +
            "ON — removes the entire generated soft-body network from Box2D and replaces it with " +
            "one stationary polygon collider while sleeping. Objects can still stand on the surface " +
            "without keeping dozens of ring and chain-link bodies registered.")]
        private bool physicsSleepKeepColliders = false;

        [SerializeField, Tooltip(
            "When Platform Safe is enabled, preserve collision with one polygon proxy and set every " +
            "generated Rigidbody2D to simulated = false. This is substantially cheaper than the legacy " +
            "kinematic-per-point sleep mode. Disable only if a specific complex or self-intersecting " +
            "outline cannot be represented by a PolygonCollider2D.")]
        private bool useSingleColliderSleepProxy = true;

        [SerializeField, Tooltip(
            "When physics is fully suspended, also deactivates generated ring points, lattice points, " +
            "centre points, and chain links. Rest anchors remain active as stable transform references but are " +
            "unsimulated. Previous active states are restored before the complete network is reset on wake.")]
        private bool deactivateGeneratedObjectsWhileSleeping = true;

        [SerializeField, Tooltip(
            "When enabled AND Physics Sleep is active, the interior lattice bodies are fully removed " +
            "from the Box2D simulation (simulated = false) while sleeping — even when Platform Safe " +
            "(Keep Colliders) is on.\n\n" +
            "The outer ring points keep their Kinematic colliders so objects can still stand on the " +
            "surface. The lattice (which provides internal volume and wobble) is the most expensive part " +
            "of a soft body at rest — removing it while sleeping gives a significant extra CPU saving.\n\n" +
            "The lattice re-enables automatically when the body wakes. Because the outer ring is intact, " +
            "the visual surface never collapses — it just loses internal wobble while off-screen.\n\n" +
            "Recommended: ON for platform soft bodies that have an interior lattice.")]
        private bool sleepDisableLattice = false;

        [SerializeField, Tooltip(
            "When enabled, RepairJointIntegrity() is called automatically each time this soft body " +
            "transitions into or out of physics sleep.\n\n" +
            "On sleep: runs immediately before switching bodies to Kinematic / simulated=false, so any " +
            "already-broken joints are patched before the network is frozen.\n\n" +
            "On wake: runs immediately after restoring Dynamic mode, so the spring network is verified " +
            "and rebuilt if needed before physics resumes — preventing a partially-broken body from " +
            "exploding on the first active frame.\n\n" +
            "Slight one-frame cost on each transition. Recommended: ON when soft bodies are subject " +
            "to collisions or high forces that can break joints.")]
        private bool sleepRepairOnTransition = false;

        [SerializeField, Tooltip(
            "When enabled, this component overrides the global Fixed Timestep " +
            "(Edit > Project Settings > Time > Fixed Timestep) at Setup time.\n\n" +
            "WARNING: this is a GLOBAL setting — it affects ALL physics in the scene, not just " +
            "this soft body. Use with care when other physics objects require a specific timestep.\n\n" +
            "The original value is restored automatically when Cleanup() is called.\n\n" +
            "Recommended values: 0.033 (33 Hz, saves ~33% CPU vs default) or 0.04 (25 Hz, saves ~50%). " +
            "Higher values make jelly bodies feel slightly floatier, which is often acceptable or desirable.")]
        private bool overrideFixedTimestep = false;

        [SerializeField, Range(0.01f, 0.1f), Tooltip(
            "The Fixed Timestep value to apply when Override Fixed Timestep is enabled.\n\n" +
            "Default Unity value: 0.02 (50 Hz).\n" +
            "Recommended: 0.033 (33 Hz) — good balance of performance and feel.\n" +
            "Maximum practical: 0.05 (20 Hz) — soft bodies become noticeably floaty above this.")]
        private float overrideFixedTimestepValue = 0.033f;

        [SerializeField, Tooltip(
            "When enabled, all Update work (mesh deformation, outline, morph bounds) runs only every N " +
            "render frames instead of every frame.\n\n" +
            "The spring network still simulates every FixedUpdate via Unity's physics engine — " +
            "only your overlay code is throttled. At throttle = 2, cost roughly halves. " +
            "At throttle = 3, cost drops to ~33 %.\n\n" +
            "Useful for background or distant soft bodies where subtle simulation detail is not visible.")]
        private bool enableUpdateThrottle = false;

        [SerializeField, Range(2, 8), Tooltip(
            "Run the soft body's overlay code (pressure, damping, ripple, mesh, etc.) every N steps.\n\n" +
            "2 = every other step (~50% cost). 3 = every third step (~33% cost). " +
            "Values above 4 may cause visible temporal aliasing (jitter) at normal physics rates.\n" +
            "Recommended: 2–3.")]
        private int updateThrottleInterval = 2;

        [Header("GPU Visual Interpolation")]

        [SerializeField, Tooltip(
            "When enabled, compatible devices use a compute shader to interpolate and write the " +
            "Mesh Deformation vertex positions directly on the GPU. This reduces CPU-side per-vertex " +
            "work while preserving the existing mesh material, atlas UVs, smoothing, and sorting.\n\n" +
            "Only applies to Mesh Deformation mode. Unsupported devices or configurations automatically " +
            "fall back to the existing CPU deformation path.")]
        private bool useGPUForVisualInterpolation = false;

        // ─── Runtime ──────────────────────────────────────────────────────────────
        [Header("Runtime")]
        [SerializeField]
        private bool autoSetupOnStart = true;

        [SerializeField]
        private bool showGizmos = true;

        [SerializeField, Tooltip(
            "Overlay each mesh vertex with a filled disc coloured by the physics handle that dominates it.\n\n" +
            "Outer ring points and interior lattice points each get a unique hue. " +
            "Use this while painting the Partial Lattice freeze mask to see exactly " +
            "which body region each point drives.\n\n" +
            "Only visible after Setup. No runtime performance impact.")]
        private bool showInfluenceMap = false;

        // ─── Private State ────────────────────────────────────────────────────────
        // Serialized so Unity preserves direct object references across domain reloads,
        // play-mode transitions, and prefab-to-scene instantiation. Cleanup() nulls them
        // before re-setup so they are always freshly written after each Setup() call.
        [SerializeField, HideInInspector] private GameObject[] physicsPoints;
        [SerializeField, HideInInspector] private Rigidbody2D[] pointBodies;
        [SerializeField, HideInInspector] private GameObject[] chainLinks;
        [SerializeField, HideInInspector] private bool isSetup;

        [SerializeField, HideInInspector] private GameObject physicsPointsContainer;
        [SerializeField, HideInInspector] private GameObject[] restPoints;
        [SerializeField, HideInInspector] private GameObject restPointsContainer;
        [SerializeField, HideInInspector] private Rigidbody2D[] restPointBodies;
        [SerializeField, HideInInspector] private GameObject chainLinksContainer;

        // Per-point spring caches — populated during ConnectSprings() so ApplySettings()
        // can update each spring type with the correct frequency without guessing.
        // Each list entry corresponds to one spring on that point; counts vary per point.
        private List<SpringJoint2D>[] _neighbourSprings;   // frequency
        private List<SpringJoint2D>[] _centerSprings;      // frequency * centerFrequencyScale
        private List<SpringJoint2D>[] _crossSprings;       // frequency * crossFrequencyScale

        // The root anchor Rigidbody2D (always on this GameObject). Cached in
        // ConfigureAnchorBody() and used by UpdateSpriteShape to orient the SpriteShape
        // child so the fill UV rotates with the body's physics rotation.
        private Rigidbody2D _anchorBody;

        // Fill material and property block created at runtime for SpriteShapeSpline mode.
        // The material uses Custom/SoftBodyFill which rotates the UV in the fragment shader
        // so the texture follows Rigidbody2D rotation without touching the child transform.
        private Material _softBodyFillMaterial;
        private MaterialPropertyBlock _fillPropertyBlock;

        [SerializeField, HideInInspector] private GameObject meshChild;
        // softMesh is the runtime clone of the saved mesh asset. It is NOT serialized because
        // Unity cannot serialize Mesh instances created at runtime — on reconnect it is always
        // re-cloned from MeshFilter.sharedMesh (the saved asset) which IS serialized by Unity.
        private Mesh softMesh;
        private Vector3[] baseVertices;
        private Vector3[,] vertexOffsets;
        private float[,] vertexWeights;
        private int vertexCount;
        /// <summary>Pre-allocated vertex buffer for DeformMesh — avoids a per-frame managed heap allocation.</summary>
        private Vector3[] _deformVerts;
        /// <summary>Pre-allocated handle-position buffer for the Grid IDW path in DeformMesh — avoids a per-frame managed heap allocation.</summary>
        private Vector3[] _handleCurrent;
        /// <summary>Read-buffer for the Jacobi ring-smoothing pass (Option B) — avoids per-frame heap allocation.</summary>
        private Vector3[] _ringSmoothBuffer;
        /// <summary>Pre-computed ring positions for the classic IDW path ring-smoothing branch (Option B).</summary>
        private Vector3[] _ringCurrentSmoothed;
        /// <summary>Per-vertex adjacency list built from mesh triangles for Laplacian smoothing (Option D).</summary>
        private int[][]   _meshNeighbors;
        /// <summary>Temp copy buffer for each Laplacian pass (Option D) — avoids per-frame heap allocation.</summary>
        private Vector3[] _laplacianBuffer;
        /// <summary>Per-ring-handle rest tangent angles (radians), baked at setup by BakeRingRestTangents().</summary>
        private float[] _ringRestTangentAngles;
        /// <summary>Per-ring-handle live delta tangent angles (radians), recomputed each DeformMesh frame.</summary>
        private float[] _ringDeltaAngles;

        // Lattice IDW deformation map — built by BuildLatticeVertexMap().
        // For each mesh vertex v, stores the K nearest physics handles and the baked
        // rest-offsets to each.  Deformation blends smoothly across region boundaries
        // instead of hard-snapping to a single owner (which causes visible seams).
        // Indices 0..pointCount-1           → outer ring physicsPoints
        // Indices pointCount..pointCount+L-1 → lattice points (when lattice is active)
        // Default K = 4; override via enableIDWTuning + idwNeighborCount at Setup time.
        private int[][] _voronoiOwner;  // [v][k] → handle index
        private Vector3[][] _voronoiOffset; // [v][k] → rest offset from handle k to vertex v
        private float[][] _voronoiWeight; // [v][k] → IDW weight (pre-normalised)

        private float restArea;
        private Vector3[] outlinePoints;
        private float _appliedMaxStretchMultiplier;

        // ── Centre Point ──────────────────────────────────────────────────────────
        [SerializeField, HideInInspector] private GameObject centrePointObject;
        [SerializeField, HideInInspector] private Rigidbody2D centreBody;

        // ── Auto-Repair ───────────────────────────────────────────────────────────
        private float _lastRepairTime = float.NegativeInfinity;

        // ── Morph Bounds ──────────────────────────────────────────────────────────
        // Continuous silhouette cache and distance-field gizmos live in SpriteSoftBody2D.MorphOutline.cs.
        // Per-point last LOCAL position (relative to this transform) that was inside the morph bounds.
        // Stored in local space so the frozen position travels with the character as it moves.
        // Fed to the renderer when a point is currently outside its boundary.
        private Vector2[] _lastGoodLocalPositions;
        private bool[] _pointOutOfMorphBounds;

        // Parallel morph-bounds state for interior lattice points.
        private Vector2[] _latticeLastGoodLocalPositions;
        private bool[] _latticePointOutOfMorphBounds;

        // When true, the first UpdateMorphBounds call will auto-calibrate morphPointRadius
        // based on the live physics-to-rest distances at that moment (springs settled, bones live).
        private bool _morphBoundsNeedsCalibration;

        // ── Bone Tracking ─────────────────────────────────────────────────────────
        // Each rest anchor is reparented under a named container that is itself a child of its
        // nearest bone transform.  The container is named after the owning soft body and the bone
        // so the hierarchy reads clearly, e.g.:
        //
        //   BoneBreast
        //   └── SoftBody_RestAnchors(BoneBreast)   ← created at setup
        //       ├── RestPoint_0
        //       └── RestPoint_1
        //
        // When useSpriteSkinVertexSampling is also ON, SpriteSkin is kept enabled with
        // forceCpuDeformation so its deformed vertex buffer stays fresh on the CPU.
        // Each FixedUpdate we read the buffer and MovePosition every kinematic rest anchor to the
        // exact vertex the skin computed — giving proper multi-bone blending on top of the free
        // rotation/translation the parenting already provides.

        /// <summary>Original parents of each ring rest anchor before bone tracking reparented them.</summary>
        private Transform[] _restAnchorOriginalParents;

        /// <summary>Original parents of each lattice rest anchor before bone tracking reparented them.</summary>
        private Transform[] _latticeRestAnchorOriginalParents;

        /// <summary>Per-bone container GameObjects created under each bone for ring rest anchors. Destroyed on Cleanup().</summary>
        [SerializeField, HideInInspector]
        private List<GameObject> _boneRestContainers;

        /// <summary>Per-bone container GameObjects created under each bone for lattice rest anchors. Destroyed on Cleanup().</summary>
        [SerializeField, HideInInspector]
        private List<GameObject> _boneLatticeRestContainers;

        /// <summary>Cached bone transforms from boneTrackingSpriteSkin, populated during SetupBoneTracking.
        /// Used by FinaliseLatticeSetup to reparent frozen lattice points under the nearest bone.</summary>
        private Transform[] _boneTransforms;


        /// <summary>
        /// Index into the SpriteSkin deformed vertex buffer for each ring rest anchor.
        /// Populated at setup by finding the nearest sprite mesh vertex to each anchor's world position.
        /// </summary>
        private int[] _ringPointVertexIndices;

        /// <summary>Index into the SpriteSkin deformed vertex buffer for each lattice rest anchor.</summary>
        private int[] _latticePointVertexIndices;

        /// <summary>
        /// Pre-allocated buffer filled each FixedUpdate from SpriteSkin.GetDeformedVertexPositionData().
        /// Avoids per-frame allocation.  Size = sprite vertex count, set at setup.
        /// </summary>
        private Vector3[] _spriteSkinVertexBuffer;

        /// <summary>Whether the SpriteRenderer was enabled before bone tracking setup, restored on Cleanup().</summary>
        private bool _spriteRendererWasEnabled;

        // ── Ripple Propagation ────────────────────────────────────────────────────
        // A RippleWave is created whenever a ring point's speed spikes above the threshold
        // (a collision, impulse, or sudden external force). The wave travels along the ring
        // and applies a radial sine-pulse force to each point as the wavefront passes through,
        // creating a jello / jiggle ripple without touching the spring network at all.
        private struct RippleWave
        {
            /// <summary>Ring index where the impact was detected.</summary>
            public int OriginIndex;
            /// <summary>World position of the origin point (used for lattice distance falloff).</summary>
            public Vector2 OriginWorld;
            /// <summary>Physics time when the wave was born.</summary>
            public float StartTime;
            /// <summary>Normalised peak strength (0–1), scaled from the velocity spike.</summary>
            public float Strength;
        }

        private List<RippleWave> _activeRipples;
        /// <summary>Per-point speed sampled at the previous FixedUpdate, used to detect velocity spikes.</summary>
        private float[] _prevPointSpeeds;

        private const string SleepCollisionProxyName = "SoftBody_SleepCollisionProxy";
        private const int MinimumSleepCollisionProxyPoints = 3;

        // ── Performance ───────────────────────────────────────────────────────────
        /// <summary>True while the mesh/shape renderer is visible to at least one camera.</summary>
        private bool _isVisible = true;
        /// <summary>Timestamp (Time.time) when the body became invisible; used for cull-delay.</summary>
        private float _invisibleSince = float.NegativeInfinity;
        /// <summary>True after this body has entered the central gameplay-camera bounds at least once.</summary>
        private bool _hasEnteredManagedCameraBounds;
        /// <summary>Timestamp when this body most recently left the central camera manager bounds.</summary>
        private float _outsideManagedBoundsSince = float.NegativeInfinity;
        /// <summary>Counts FixedUpdate calls for the update-throttle feature.</summary>
        private int _fixedUpdateCounter;
        /// <summary>Counts Update calls for the update-throttle feature.</summary>
        private int _updateCounter;
        /// <summary>Tracks whether physics bodies are currently in kinematic-sleep mode.</summary>
        private bool _physicsCurrentlySleeping = false;
        /// <summary>
        /// Set to true for exactly one FixedUpdate after waking from sleep.
        /// Triggers an immediate unconditional RecoverShape() + joint-integrity scan
        /// before the physics solver can explode overlapping bodies.
        /// </summary>
        private bool _justWoke = false;
        /// <summary>
        /// Stores the original RigidbodyType2D for each body before sleep so we can restore it
        /// exactly. Index layout: [outerRing 0..n-1] [centreBody n] [latticeBodies n+1..end] [chainLinks end+1..].
        /// </summary>
        private RigidbodyType2D[] _sleepBodyTypes;
        private bool[] _sleepSimulatedStates;
        private GameObject[] _sleepActiveObjects;
        private bool[] _sleepActiveStates;
        /// <summary>Single collider used to preserve a platform surface while all generated bodies are unsimulated.</summary>
        private GameObject _sleepCollisionProxyObject;
        private Rigidbody2D _sleepCollisionProxyBody;
        private PolygonCollider2D _sleepCollisionProxy;
        /// <summary>Cached Rigidbody2D references for all chain link capsules. Populated by SpawnChainLinks().</summary>
        private Rigidbody2D[] _chainLinkBodies;
        /// <summary>The original Time.fixedDeltaTime value saved before any instance overrides it.</summary>
        private float _originalFixedDeltaTime = -1f;
        /// <summary>
        /// Tracks whether any SpriteSoftBody2D instance has already applied the fixed-timestep
        /// override this session. Static so it is shared across all instances — only the first
        /// one that runs Setup() wins; the rest skip the assignment entirely.
        /// </summary>
        private static bool _timestepOverrideApplied = false;

        // ── Shared camera cache (static — rebuilt once per frame across all instances) ──
        /// <summary>
        /// Cached copy of Camera.allCameras. Rebuilt once per frame by whichever instance
        /// runs first. Avoids a Camera.allCameras allocation on every FixedUpdate for every
        /// soft body in the scene (with 40+ bodies this was happening 1200+ times per second).
        /// </summary>
        private const int UncachedCameraFrame = -1;
        private static Camera[]   _cachedCameras      = null;
        private static int        _camerasCachedFrame = UncachedCameraFrame;

        // Domain reload can be disabled; do not carry camera references or timestep ownership into the next Play session.
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetSharedPlaySessionState()
        {
            _timestepOverrideApplied = false;
            _cachedCameras = null;
            _camerasCachedFrame = UncachedCameraFrame;
        }

        private static Camera[] GetCachedCameras()
        {
            if (_camerasCachedFrame != Time.frameCount)
            {
                _cachedCameras      = Camera.allCameras;
                _camerasCachedFrame = Time.frameCount;
            }
            return _cachedCameras;
        }

        // Cached in SpawnPhysicsPoints and persisted via serialization so it survives domain
        // reloads (editor recompiles). TryReconnectExistingSetup reads it back so RecoverShape()
        // and gizmo drawing work correctly after a recompile without requiring a fresh Setup().
        [HideInInspector, SerializeField]
        private Vector2[] _localSpawnPositions;

        // Centroid offset: sprite.vertices are pivot-relative; _localSpawnPositions and baseVertices
        // (when lattice is active) are centroid-relative (pivot minus this offset).
        // Stored so DeformMesh() can shift outer ring InverseTransformPoint results into the
        // same centroid-relative space as baseVertices without re-computing the outline.
        [HideInInspector, SerializeField]
        private Vector2 _outlineCentroid;

        // ─── Public API ───────────────────────────────────────────────────────────
        public int PointCount => pointCount;
        public bool IsSetup => isSetup;
        public GameObject[] PhysicsPoints => physicsPoints;
        public SoftBodyRenderMode RenderMode => renderMode;

        /// <summary>
        /// True when the renderer child is within at least one camera's view frustum.
        /// Driven by OnBecameVisible / OnBecameInvisible via SoftBodyVisibilityProxy.
        /// </summary>
        public bool IsVisible => _isVisible;

        /// <summary>
        /// True when physics bodies are currently in the sleep state
        /// (either removed from simulation or converted to Kinematic).
        /// </summary>
        public bool IsPhysicsSleeping => _physicsCurrentlySleeping;

        /// <summary>
        /// The resolved physics ring radius in local units.
        /// Used by EnemyAI2D to offset floor-safety raycasts when no root Collider2D is present.
        /// </summary>
        public float BodyRadius => bodyRadius;

#if UNITY_EDITOR
        // ── Editor-only lattice paint API ─────────────────────────────────────────

        /// <summary>
        /// Returns the world-space positions and current paint-mask frozen state for every
        /// interior lattice point (pre- or post-setup). Used by the Scene-view paint tool.
        /// Returns false if no lattice points can be determined.
        /// </summary>
        public bool GetLatticePreviewPositions(out Vector2[] worldPositions, out bool[] frozenMask)
        {
            // ── Post-setup: read live GameObjects ─────────────────────────────────
            if (_latticePoints != null && _latticePoints.Length > 0)
            {
                int n = _latticePoints.Length;
                worldPositions = new Vector2[n];
                frozenMask = new bool[n];
                bool maskValid = latticePaintMask != null && latticePaintMask.Length == n;
                for (int i = 0; i < n; i++)
                {
                    worldPositions[i] = _latticePoints[i] != null
                        ? (Vector2)_latticePoints[i].transform.position
                        : (Vector2)transform.TransformPoint(_latticeLocalRestPositions != null ? (Vector3)(Vector2)_latticeLocalRestPositions[i] : Vector3.zero);
                    frozenMask[i] = maskValid ? latticePaintMask[i] : (_latticePointFrozen != null && _latticePointFrozen[i]);
                }
                return true;
            }

            // ── Pre-setup: recompute positions from serialized data ───────────────
            Vector2[] ring = (_localSpawnPositions != null && _localSpawnPositions.Length >= 3)
                ? _localSpawnPositions
                : ResolveSpawnPositions();

            if (ring == null || ring.Length < 3)
            {
                worldPositions = null;
                frozenMask = null;
                return false;
            }

            Vector2 centroid = Vector2.zero;
            foreach (var p in ring) centroid += p;
            centroid /= ring.Length;
            Vector2 pivotOffset = isSetup ? _outlineCentroid : centroid;

            List<Vector2> pivotPts;
            if (latticeArrangement == LatticeArrangement.UniformGrid)
            {
                var pivotPolygon = new Vector2[ring.Length];
                for (int i = 0; i < ring.Length; i++)
                    pivotPolygon[i] = ring[i] + pivotOffset;
                // Match the radius-margin shrink applied during SetupLattice so the preview
                // positions match what will actually be spawned.
                float previewWorldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
                float previewLocalMargin = (pointRadius * previewWorldScale * 2f) / previewWorldScale; // = pointRadius * 2
                Vector2[] clippingPolygon = ShrinkPolygonByWorldUnits(
                    InsetPolygon(pivotPolygon, latticeInsetFraction), previewLocalMargin);
                pivotPts = GenerateGridInteriorPoints(clippingPolygon);
            }
            else
            {
                // Radial: approximate by placing a single scaled ring (outermost only) for preview
                pivotPts = new List<Vector2>();
                float[] fracs = latticeRingCount == 1 ? new[] { 0.5f }
                              : latticeRingCount == 2 ? new[] { 0.66f, 0.33f }
                                                      : new[] { 0.75f, 0.50f, 0.25f };
                float outerCeiling = 1f - latticeInsetFraction;
                foreach (float frac in fracs)
                {
                    float adjustedFrac = outerCeiling * frac;
                    var sampled = SampleScaledOutline(ring, Mathf.Max(3, ring.Length), adjustedFrac);
                    foreach (var s in sampled)
                        pivotPts.Add(s + pivotOffset);
                }
            }

            int count = pivotPts.Count;
            worldPositions = new Vector2[count];
            frozenMask = new bool[count];
            bool paintValid = latticePaintMask != null && latticePaintMask.Length == count;
            for (int i = 0; i < count; i++)
            {
                // pivotPts[i] is pivot-relative. Subtract pivotOffset to recover centroid-relative,
                // then use SpawnLocalToWorld to add _outlineCentroid before TransformPoint.
                // This matches the coordinate convention used by SpawnPhysicsPoints / SpawnLocalToWorld.
                Vector2 centRel = pivotPts[i] - pivotOffset;
                worldPositions[i] = SpawnLocalToWorld(centRel);
                frozenMask[i] = paintValid && latticePaintMask[i];
            }
            return count > 0;
        }

        /// <summary>
        /// Writes a new paint mask back to the serialized field so it survives re-serialization.
        /// Pass null or an empty array to clear the mask (fallback to radius mode).
        /// </summary>
        public void SetLatticePaintMask(bool[] mask)
        {
            latticePaintMask = (mask != null && mask.Length > 0) ? mask : null;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        /// <summary>
        /// Teleports all ring points back to their original spawn positions and zeroes their
        /// velocities. Use this to recover from a collapsed or permanently deformed state
        /// without tearing down and rebuilding the entire soft body.
        /// </summary>
        public void RecoverShape()
        {
            if (!isSetup || physicsPoints == null || _localSpawnPositions == null) return;

            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null || pointBodies[i] == null) continue;

                Vector3 worldPos = SpawnLocalToWorld(_localSpawnPositions[i]);
                pointBodies[i].linearVelocity = Vector2.zero;
                pointBodies[i].angularVelocity = 0f;
                physicsPoints[i].transform.position = worldPos;
            }
        }

        // ─── Unity Lifecycle ──────────────────────────────────────────────────────

        private void Start()
        {
            // If an edit-time "Setup Soft Body" was run via the context menu, all children
            // already exist in the scene. Reconnect the runtime arrays to them and skip Setup().
            if (TryReconnectExistingSetup()) return;

            // A serialized isSetup flag can outlive or become inconsistent with its generated
            // children. If reconnection failed, rebuild whenever automatic setup is enabled.
            if (autoSetupOnStart)
            {
                Setup();
            }
            else
            {
                isSetup = false;
                Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Existing setup is incomplete and Auto Setup On Start is disabled. Run Setup Soft Body again.");
            }
        }

        private void FixedUpdate()
        {
            if (!isSetup) return;

            // ── Visibility culling (frustum-based) ────────────────────────────────
            bool culled = false;
            SoftBodyCameraManager cameraManager = enableVisibilityCulling
                ? SoftBodyCameraManager.Instance
                : null;
            bool hasManagedCameraBounds = cameraManager != null;
            bool withinManagedCameraBounds = hasManagedCameraBounds &&
                cameraManager.IsWithinActiveBounds(transform.position);
            if (enableVisibilityCulling)
            {
                if (hasManagedCameraBounds)
                {
                    if (withinManagedCameraBounds)
                    {
                        _hasEnteredManagedCameraBounds = true;
                        _outsideManagedBoundsSince = float.NegativeInfinity;
                    }
                    else if (!_hasEnteredManagedCameraBounds)
                    {
                        // Bodies that start off-screen must not run the whole cull delay once.
                        culled = true;
                    }
                    else
                    {
                        if (float.IsNegativeInfinity(_outsideManagedBoundsSince))
                            _outsideManagedBoundsSince = Time.time;
                        culled = (Time.time - _outsideManagedBoundsSince) >= visibilityCullDelay;
                    }
                }
                else
                {
                    culled = !_isVisible &&
                             (Time.time - _invisibleSince) >= visibilityCullDelay;
                }

                // Proximity wake: camera within XY range overrides the frustum cull.
                if (culled && enableProximityWake && IsAnyCameraWithinProximity())
                    culled = false;
            }

            // When a central manager exists, its game-camera bounds are authoritative.
            // Renderer visibility includes the Unity Scene view camera during Play Mode.
            bool protectedByCameraView = enableVisibilityCulling &&
                (hasManagedCameraBounds ? withinManagedCameraBounds : _isVisible);
            if (!culled && !protectedByCameraView && enablePhysicsSleep && enableDistanceSleep
                && IsAllCamerasBeyondSleepThreshold())
            {
                culled = true;
            }

            WantsPhysicsSleepForSeams = enablePhysicsSleep && culled;
            if (SeamSleepGrid != null)
            {
                // The connector applies the section's sleep decision before the physics step.
                if (_physicsCurrentlySleeping) return;
            }
            else
            {
                if (culled)
                {
                    if (enablePhysicsSleep && !_physicsCurrentlySleeping)
                        SetPhysicsSleep(true);
                    return;
                }

                if (enablePhysicsSleep && _physicsCurrentlySleeping)
                    SetPhysicsSleep(false);
            }

            // ── Post-wake joint integrity check ───────────────────────────────────
            // Runs exactly once on the first FixedUpdate after a sleep→wake transition.
            // Scans every ring point for missing springs/leashes and rebuilds any that
            // Unity destroyed. Bypasses the repair cooldown so it fires immediately.
            if (_justWoke)
            {
                _justWoke = false;
                RepairJointIntegrity();
                _lastRepairTime = 0f;
            }

            // ── Bone Tracking — Layer 2: drive rest anchors from SpriteSkin deformed vertices ──
            // Runs every non-culled FixedUpdate, BEFORE the throttle gate and before
            // EnforceRestLeash, so the leash always enforces around a fresh anchor position.
            if (useBoneTracking && useSpriteSkinVertexSampling) DriveBoneTrackingAnchors();
            DrivePartialRingAnchors();

            // ── Partial Lattice — drive frozen kinematic points to follow their rest anchors ──
            // Frozen lattice bodies are kinematic and have no springs pulling them, so they must
            // be explicitly repositioned each step. Their rest anchors already move with bones
            // (reparented under bone containers in SetupBoneTracking), so mirroring their position
            // here gives frozen nodes the same bone-tracking behaviour as the outer ring.
            if (usePartialLattice && enableInteriorLattice) DrivePartialLatticeAnchors();

            // ── Update throttle ───────────────────────────────────────────────────
            bool runThisFixedStep = true;
            if (enableUpdateThrottle)
            {
                _fixedUpdateCounter = (_fixedUpdateCounter + 1) % updateThrottleInterval;
                runThisFixedStep = (_fixedUpdateCounter == 0);
            }

            EnforceRestLeash();

            if (!runThisFixedStep) return;

            if (enablePressure) ApplyPressure();
            if (enableViscousDamping) ApplyViscousDamping();
            if (enableStiffnessHardening) ApplyStiffnessHardening();
            if (enableAutoRepair) MonitorRepair();
            if (enableRipple) { DetectRippleTriggers(); ApplyRipples(); }
        }

        /// <summary>
        /// Directly snaps each ring point to within <see cref="restLeashMultiplier"/> × bodyRadius
        /// of its kinematic rest anchor. This is necessary because Box2D's iterative constraint
        /// solver cannot recover from the large violations that occur when a kinematic rest anchor
        /// "teleports" a full physics-step's worth of parent movement each step — after 8 default
        /// iterations Baumgarte only recovers ~83 % of the error, which compounds continuously.
        /// Setting <c>rb.position</c> directly is instantaneous and runs before the physics step.
        /// We compare against <c>transform.position</c> (not <c>rb.position</c>) because the
        /// kinematic body has not yet been synced from its transform this step — that sync happens
        /// after FixedUpdate, just before Box2D simulates.
        /// </summary>
        private void EnforceRestLeash()
        {
            if (!enableRestLeash || !useRestPositionSprings
                || restPoints == null || pointBodies == null) return;

            float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            float maxDist = restLeashMultiplier * bodyRadius * worldScale;

            for (int i = 0; i < pointCount; i++)
            {
                if (pointBodies[i] == null || restPoints[i] == null) continue;

                Vector2 restPos = (Vector2)restPoints[i].transform.position;
                Vector2 pos = pointBodies[i].position;
                Vector2 offset = pos - restPos;
                float dist = offset.magnitude;

                if (dist <= maxDist || dist < 0.0001f) continue;

                // Snap to the leash boundary.
                pointBodies[i].position = restPos + offset * (maxDist / dist);

                // Cancel the outward velocity so the point does not immediately re-violate.
                Vector2 dir = offset / dist;
                float outVel = Vector2.Dot(pointBodies[i].linearVelocity, dir);
                if (outVel > 0f)
                    pointBodies[i].linearVelocity -= dir * outVel;
            }
        }

        /// <summary>
        /// Called every non-culled FixedUpdate when Partial Lattice is active.
        /// Moves each frozen (kinematic) lattice body to exactly match its corresponding
        /// rest anchor's current world position. The rest anchors are already reparented
        /// under bone containers by SetupBoneTracking, so this gives frozen lattice nodes
        /// full bone-tracking behaviour without any call-order dependency on setup.
        ///
        /// We set transform.position directly (not MovePosition) because the frozen body's
        /// GameObject is still parented under SoftBody_Lattice → root. Unity syncs a kinematic
        /// Rigidbody2D's rb.position FROM transform.position before each physics step, so
        /// MovePosition would be overwritten by the transform hierarchy. Setting the transform
        /// directly makes the hierarchy itself correct and the kinematic sync follows.
        /// </summary>
        private void DrivePartialLatticeAnchors()
        {
            if (_latticeBodies == null || _latticePointFrozen == null || _latticeRestPoints == null) return;

            int n = Mathf.Min(_latticeBodies.Length,
                    Mathf.Min(_latticePointFrozen.Length, _latticeRestPoints.Length));

            for (int i = 0; i < n; i++)
            {
                if (!_latticePointFrozen[i]) continue;
                if (_latticeBodies[i] == null || _latticeRestPoints[i] == null) continue;
                // Set the transform directly so the kinematic body's position is driven by the
                // transform hierarchy (which is what Physics2D reads for kinematic bodies).
                _latticePoints[i].transform.position = _latticeRestPoints[i].transform.position;
            }
        }

        /*  private void Reposition() 
          {
              if (_anchorBody != null && _anchorBody.bodyType == RigidbodyType2D.Kinematic
                  && _parentTransform != null)
              {
                  Vector2 targetWorld = _parentTransform.TransformPoint(_anchorLocalInParent);
                  _anchorBody.MovePosition(targetWorld);
              }

              // ── Rest anchors: drive each to its correct world position ────────────
              // Rest anchors are kinematic Rigidbody2Ds and share the same problem.
              // Each has a pre-recorded local offset relative to the parent.
              if (useRestPositionSprings && restPointBodies != null
                  && _parentTransform != null && _restLocalInParent != null)
              {
                  for (int i = 0; i < pointCount; i++)
                  {
                      if (restPointBodies[i] == null) continue;
                      Vector2 targetWorld = _parentTransform.TransformPoint(_restLocalInParent[i]);
                      restPointBodies[i].MovePosition(targetWorld);
                  }
              }
          } */

        private void Update()
        {
            if (!isSetup) return;

            // ── Visibility culling (frustum-based) ────────────────────────────────
            bool culled = false;
            SoftBodyCameraManager cameraManager = enableVisibilityCulling
                ? SoftBodyCameraManager.Instance
                : null;
            bool hasManagedCameraBounds = cameraManager != null;
            bool withinManagedCameraBounds = hasManagedCameraBounds &&
                cameraManager.IsWithinActiveBounds(transform.position);
            if (enableVisibilityCulling)
            {
                if (hasManagedCameraBounds)
                {
                    if (withinManagedCameraBounds)
                    {
                        _hasEnteredManagedCameraBounds = true;
                        _outsideManagedBoundsSince = float.NegativeInfinity;
                    }
                    else if (!_hasEnteredManagedCameraBounds)
                    {
                        culled = true;
                    }
                    else
                    {
                        if (float.IsNegativeInfinity(_outsideManagedBoundsSince))
                            _outsideManagedBoundsSince = Time.time;
                        culled = (Time.time - _outsideManagedBoundsSince) >= visibilityCullDelay;
                    }
                }
                else
                {
                    culled = !_isVisible &&
                             (Time.time - _invisibleSince) >= visibilityCullDelay;
                }

                if (culled && enableProximityWake && IsAnyCameraWithinProximity())
                    culled = false;
            }

            // When a central manager exists, ignore Scene-view renderer visibility.
            bool protectedByCameraView = enableVisibilityCulling &&
                (hasManagedCameraBounds ? withinManagedCameraBounds : _isVisible);
            if (!culled && !protectedByCameraView && enablePhysicsSleep && enableDistanceSleep
                && IsAllCamerasBeyondSleepThreshold())
            {
                culled = true;
            }

            bool stitchVisualEdge = VisualSeamGrid != null && !_physicsCurrentlySleeping;
            if (culled && !stitchVisualEdge) return;

            // Stitched neighbors must publish on the same frame, independent of their local counters.
            if (stitchVisualEdge && !VisualSeamGrid.ShouldUpdateWeldedVisuals(Time.frameCount)) return;

            // ── Update throttle ───────────────────────────────────────────────────
            if (enableUpdateThrottle && !stitchVisualEdge)
            {
                _updateCounter = (_updateCounter + 1) % updateThrottleInterval;
                if (_updateCounter != 0) return;
            }

            // Update morph bounds clamped positions before the mesh reads them.
            if (enableMorphBounds && _pointOutOfMorphBounds != null)
                UpdateMorphBounds();

            if (renderMode == SoftBodyRenderMode.MeshDeformation)
            {
                if (softMesh != null)
                {
                    using var sample = VisualDeformationMarker.Auto();
                    DeformMesh();
                }
            }
            else
            {
                if (spriteShapeController != null) UpdateSpriteShape();
            }

            if (enableOutline && outlineRenderer != null) UpdateOutline();

            //Reposition();
        }

        private void OnDestroy() => Cleanup();

        /// <summary>
        /// Called by Unity when this soft body's mesh/shape renderer becomes visible to any camera.
        /// We subscribe via a proxy component placed on the mesh child at setup time.
        /// </summary>
        internal void OnSoftBodyBecameVisible()
        {
            _isVisible = true;

            // When a central manager exists, only its tracked game-camera bounds may wake physics.
            // Renderer callbacks also include the Scene view camera in Play Mode and must not override it.
            if (SeamSleepGrid == null && SoftBodyCameraManager.Instance == null && enablePhysicsSleep && _physicsCurrentlySleeping)
                SetPhysicsSleep(false);
        }

        /// <summary>
        /// Called by Unity when this soft body's mesh/shape renderer is no longer visible to any camera.
        /// The cull delay (visibilityCullDelay seconds) is measured from this moment.
        /// </summary>
        internal void OnSoftBodyBecameInvisible()
        {
            if (_isVisible) // only stamp when transitioning
                _invisibleSince = Time.time;
            _isVisible = false;
        }

        /// <summary>
        /// Puts all physics bodies into sleep mode (sleep=true) or wakes them (sleep=false).
        /// The sleep strategy depends on <see cref="physicsSleepKeepColliders"/>:
        /// - false: removes all generated bodies and colliders from Box2D.
        /// - true with the proxy enabled: removes the generated network and enables one stationary
        ///   polygon collider so actors can continue standing on a sleeping platform.
        /// - true with the proxy disabled: uses the legacy kinematic-per-point compatibility mode.
        /// </summary>
        private void SetPhysicsSleep(bool sleep, bool deferWakeTransformSync = false)
        {
            if (_physicsCurrentlySleeping == sleep) return;

            // Remove the stationary proxy, restore generated objects while they are still
            // unsimulated, then rebuild a coherent rest pose before Box2D sees the network.
            if (!sleep)
            {
                SetSleepCollisionProxyEnabled(false);
                if (_sleepActiveObjects != null)
                    SetGeneratedObjectsActive(true);
                ResetPhysicsNetworkToRestPose(deferWakeTransformSync);
            }

            // ── Sleep path: drain all in-flight velocities BEFORE switching to Kinematic.
            // If an external body (enemy, player) was actively pressing on ring points at the
            // moment sleep triggers, those points carry non-zero velocities. Kinematic mode
            // freezes positions but the pressing body stays penetrated. On the next wake, Box2D
            // sees deep penetration contacts on now-Dynamic bodies and fires huge separation
            // impulses → explosion. Zeroing velocities here drains that energy first.
            if (sleep && pointBodies != null)
            {
                for (int i = 0; i < pointBodies.Length; i++)
                {
                    if (pointBodies[i] == null) continue;
                    pointBodies[i].linearVelocity  = Vector2.zero;
                    pointBodies[i].angularVelocity = 0f;
                }
                if (centreBody != null)
                {
                    centreBody.linearVelocity  = Vector2.zero;
                    centreBody.angularVelocity = 0f;
                }
            }

            // Wake pose restoration is performed above while every generated body is unsimulated.

            // ── Optional repair on sleep: patch broken joints before freezing the network.
            if (sleep && sleepRepairOnTransition)
                RepairJointIntegrity();

            int outerCount       = pointBodies        != null ? pointBodies.Length        : 0;
            int centreCount      = centreBody         != null ? 1                         : 0;
            int latticeCount     = _latticeBodies     != null ? _latticeBodies.Length     : 0;
            int chainCount       = _chainLinkBodies   != null ? _chainLinkBodies.Length   : 0;
            int latticeRestCount = _latticeRestBodies != null ? _latticeRestBodies.Length : 0;
            int outerRestCount   = restPointBodies    != null ? restPointBodies.Length    : 0;
            int totalCount       = outerCount + centreCount + latticeCount + chainCount + latticeRestCount + outerRestCount;

            if (physicsSleepKeepColliders && useSingleColliderSleepProxy)
            {
                if (sleep)
                {
                    RefreshSleepCollisionProxyShape();
                    SetAllGeneratedBodiesSimulated(false);
                    if (deactivateGeneratedObjectsWhileSleeping)
                        SetGeneratedObjectsActive(false);
                    SetSleepCollisionProxyEnabled(true);
                }
                else
                {
                    SetAllGeneratedBodiesSimulated(true);
                }
            }
            else if (physicsSleepKeepColliders)
            {
                // ── Kinematic mode: colliders stay active ─────────────────────────
                if (sleep)
                {
                    _sleepBodyTypes = new RigidbodyType2D[totalCount];
                    int idx = 0;

                    if (pointBodies != null)
                    {
                        for (int i = 0; i < pointBodies.Length; i++, idx++)
                        {
                            if (pointBodies[i] != null)
                            {
                                _sleepBodyTypes[idx]    = pointBodies[i].bodyType;
                                pointBodies[i].bodyType = RigidbodyType2D.Kinematic;
                            }
                        }
                    }

                    if (centreBody != null)
                    {
                        _sleepBodyTypes[idx] = centreBody.bodyType;
                        centreBody.bodyType  = RigidbodyType2D.Kinematic;
                        idx++;
                    }

                    if (_latticeBodies != null)
                    {
                        for (int i = 0; i < _latticeBodies.Length; i++, idx++)
                        {
                            if (_latticeBodies[i] != null)
                            {
                                _sleepBodyTypes[idx]       = _latticeBodies[i].bodyType;
                                // sleepDisableLattice: remove lattice from Box2D entirely (max saving)
                                // while outer ring stays kinematic so platforms remain collideable.
                                if (sleepDisableLattice)
                                    _latticeBodies[i].simulated = false;
                                else
                                    _latticeBodies[i].bodyType = RigidbodyType2D.Kinematic;
                            }
                        }
                    }

                    if (_chainLinkBodies != null)
                    {
                        for (int i = 0; i < _chainLinkBodies.Length; i++, idx++)
                        {
                            if (_chainLinkBodies[i] != null)
                            {
                                _sleepBodyTypes[idx]           = _chainLinkBodies[i].bodyType;
                                _chainLinkBodies[i].bodyType   = RigidbodyType2D.Kinematic;
                            }
                        }
                    }

                    if (_latticeRestBodies != null)
                    {
                        for (int i = 0; i < _latticeRestBodies.Length; i++, idx++)
                        {
                            if (_latticeRestBodies[i] != null)
                            {
                                _sleepBodyTypes[idx]           = _latticeRestBodies[i].bodyType;
                                // Lattice rest anchors are the kinematic targets lattice bodies
                                // spring toward. Remove them from simulation alongside the lattice.
                                if (sleepDisableLattice)
                                    _latticeRestBodies[i].simulated = false;
                                else
                                    _latticeRestBodies[i].bodyType = RigidbodyType2D.Kinematic;
                            }
                        }
                    }

                    if (restPointBodies != null)
                    {
                        for (int i = 0; i < restPointBodies.Length; i++, idx++)
                        {
                            if (restPointBodies[i] != null)
                            {
                                _sleepBodyTypes[idx]           = restPointBodies[i].bodyType;
                                restPointBodies[i].bodyType    = RigidbodyType2D.Kinematic;
                            }
                        }
                    }
                }
                else
                {
                    int idx = 0;
                    if (pointBodies != null)
                    {
                        for (int i = 0; i < pointBodies.Length; i++, idx++)
                        {
                            if (pointBodies[i] != null)
                            {
                                pointBodies[i].bodyType = (_sleepBodyTypes != null && idx < _sleepBodyTypes.Length)
                                    ? _sleepBodyTypes[idx]
                                    : RigidbodyType2D.Dynamic;
                            }
                        }
                    }

                    if (centreBody != null)
                    {
                        centreBody.bodyType = (_sleepBodyTypes != null && idx < _sleepBodyTypes.Length)
                            ? _sleepBodyTypes[idx]
                            : RigidbodyType2D.Dynamic;
                        idx++;
                    }

                    if (_latticeBodies != null)
                    {
                        for (int i = 0; i < _latticeBodies.Length; i++, idx++)
                        {
                            if (_latticeBodies[i] != null)
                            {
                                // Re-enable simulation first (in case it was disabled by sleepDisableLattice),
                                // then restore the original body type.
                                _latticeBodies[i].simulated = true;
                                _latticeBodies[i].bodyType = (_sleepBodyTypes != null && idx < _sleepBodyTypes.Length)
                                    ? _sleepBodyTypes[idx]
                                    : RigidbodyType2D.Dynamic;
                            }
                        }
                    }

                    if (_chainLinkBodies != null)
                    {
                        for (int i = 0; i < _chainLinkBodies.Length; i++, idx++)
                        {
                            if (_chainLinkBodies[i] != null)
                            {
                                _chainLinkBodies[i].bodyType = (_sleepBodyTypes != null && idx < _sleepBodyTypes.Length)
                                    ? _sleepBodyTypes[idx]
                                    : RigidbodyType2D.Dynamic;
                            }
                        }
                    }

                    if (_latticeRestBodies != null)
                    {
                        for (int i = 0; i < _latticeRestBodies.Length; i++, idx++)
                        {
                            if (_latticeRestBodies[i] != null)
                            {
                                // Re-enable simulation (may have been disabled by sleepDisableLattice).
                                _latticeRestBodies[i].simulated = true;
                                _latticeRestBodies[i].bodyType = (_sleepBodyTypes != null && idx < _sleepBodyTypes.Length)
                                    ? _sleepBodyTypes[idx]
                                    : RigidbodyType2D.Kinematic; // lattice rest anchors are always kinematic
                            }
                        }
                    }

                    if (restPointBodies != null)
                    {
                        for (int i = 0; i < restPointBodies.Length; i++, idx++)
                        {
                            if (restPointBodies[i] != null)
                            {
                                restPointBodies[i].bodyType = (_sleepBodyTypes != null && idx < _sleepBodyTypes.Length)
                                    ? _sleepBodyTypes[idx]
                                    : RigidbodyType2D.Kinematic; // outer rest anchors are always kinematic
                            }
                        }
                    }

                    _sleepBodyTypes = null;
                }
            }
            else
            {
                // Full sleep removes every generated body, collider, and attached joint from Box2D.
                // Restore each body's prior simulated and active states on wake.
                if (sleep)
                {
                    SetAllGeneratedBodiesSimulated(false);
                    if (deactivateGeneratedObjectsWhileSleeping)
                        SetGeneratedObjectsActive(false);
                }
                else
                {
                    SetAllGeneratedBodiesSimulated(true);
                }
            }

            // ── Optional repair on wake: verify spring network before physics resumes.
            if (!sleep && sleepRepairOnTransition)
                RepairJointIntegrity();

            // ── Bone Tracking: gate SpriteSkin CPU skinning with sleep state ──────
            // forceCpuDeformation tells Unity's animation system to run the full skinning


            // pass every frame unconditionally, bypassing its own frustum culling.
            // We must manually disable it on sleep and re-enable it on wake, otherwise
            // SpriteSkin keeps consuming CPU even when the soft body is fully culled.
            if (useBoneTracking && useSpriteSkinVertexSampling && boneTrackingSpriteSkin != null)
                boneTrackingSpriteSkin.forceCpuDeformation = !sleep;

            _physicsCurrentlySleeping = sleep;
        }

        private void RefreshSleepCollisionProxyShape()
        {
            if (physicsPoints == null || physicsPoints.Length < MinimumSleepCollisionProxyPoints)
                return;

            if (_sleepCollisionProxyObject == null)
            {
                Transform existingProxy = transform.Find(SleepCollisionProxyName);
                _sleepCollisionProxyObject = existingProxy != null
                    ? existingProxy.gameObject
                    : new GameObject(SleepCollisionProxyName);

                _sleepCollisionProxyObject.transform.SetParent(transform, false);
                _sleepCollisionProxyObject.transform.localPosition = Vector3.zero;
                _sleepCollisionProxyObject.transform.localRotation = Quaternion.identity;
                _sleepCollisionProxyObject.transform.localScale = Vector3.one;
                _sleepCollisionProxyObject.layer = pointLayer;
            }

            if (_sleepCollisionProxyBody == null)
            {
                _sleepCollisionProxyBody = _sleepCollisionProxyObject.GetComponent<Rigidbody2D>();
                if (_sleepCollisionProxyBody == null)
                    _sleepCollisionProxyBody = _sleepCollisionProxyObject.AddComponent<Rigidbody2D>();
                _sleepCollisionProxyBody.bodyType = RigidbodyType2D.Kinematic;
                _sleepCollisionProxyBody.gravityScale = 0f;
                _sleepCollisionProxyBody.simulated = false;
            }

            if (_sleepCollisionProxy == null)
            {
                _sleepCollisionProxy = _sleepCollisionProxyObject.GetComponent<PolygonCollider2D>();
                if (_sleepCollisionProxy == null)
                    _sleepCollisionProxy = _sleepCollisionProxyObject.AddComponent<PolygonCollider2D>();
            }

            Vector2[] proxyPoints = new Vector2[physicsPoints.Length];
            Vector2 localCentroid = Vector2.zero;
            for (int i = 0; i < physicsPoints.Length; i++)
            {
                if (physicsPoints[i] == null) continue;
                Vector3 localPosition = transform.InverseTransformPoint(physicsPoints[i].transform.position);
                proxyPoints[i] = new Vector2(localPosition.x, localPosition.y);
                localCentroid += proxyPoints[i];
            }
            localCentroid /= physicsPoints.Length;

            // Expand from point centres by the live ring collider radius so the sleeping
            // platform surface does not shrink inward.
            for (int i = 0; i < proxyPoints.Length; i++)
            {
                Vector2 outwardDirection = (proxyPoints[i] - localCentroid).normalized;
                proxyPoints[i] += outwardDirection * pointRadius;
            }

            _sleepCollisionProxy.points = proxyPoints;
            _sleepCollisionProxy.sharedMaterial = surfaceMaterial;
            _sleepCollisionProxy.includeLayers = colIncludeLayers;
            _sleepCollisionProxy.excludeLayers = colExcludeLayers;
            _sleepCollisionProxy.forceSendLayers = colForceSendLayers;
            _sleepCollisionProxy.forceReceiveLayers = colForceReceiveLayers;

            CircleCollider2D sourceCollider = physicsPoints[0] != null
                ? physicsPoints[0].GetComponent<CircleCollider2D>()
                : null;
            _sleepCollisionProxy.isTrigger = sourceCollider != null && sourceCollider.isTrigger;
            _sleepCollisionProxy.enabled = false;
        }

        private void SetSleepCollisionProxyEnabled(bool enabled)
        {
            if (_sleepCollisionProxy != null)
                _sleepCollisionProxy.enabled = enabled;
            if (_sleepCollisionProxyBody != null)
                _sleepCollisionProxyBody.simulated = enabled;
        }

        private void SetAllGeneratedBodiesSimulated(bool simulated)
        {
            var generatedBodies = new List<Rigidbody2D>();
            AddBodies(pointBodies, generatedBodies);
            if (centreBody != null) generatedBodies.Add(centreBody);
            AddBodies(_latticeBodies, generatedBodies);
            AddBodies(_chainLinkBodies, generatedBodies);
            AddBodies(_latticeRestBodies, generatedBodies);
            AddBodies(restPointBodies, generatedBodies);

            if (!simulated)
            {
                _sleepSimulatedStates = new bool[generatedBodies.Count];
                for (int i = 0; i < generatedBodies.Count; i++)
                {
                    _sleepSimulatedStates[i] = generatedBodies[i].simulated;
                    generatedBodies[i].simulated = false;
                }
                return;
            }

            for (int i = 0; i < generatedBodies.Count; i++)
            {
                bool previousState = _sleepSimulatedStates == null ||
                                     i >= _sleepSimulatedStates.Length ||
                                     _sleepSimulatedStates[i];
                generatedBodies[i].simulated = previousState;
            }
            _sleepSimulatedStates = null;
        }

        private static void AddBodies(Rigidbody2D[] source, List<Rigidbody2D> destination)
        {
            if (source == null) return;
            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] != null)
                    destination.Add(source[i]);
            }
        }

        private void ResetPhysicsNetworkToRestPose(bool deferTransformSync)
        {
            if (pointBodies != null)
            {
                int ringCount = Mathf.Min(pointBodies.Length, pointCount);
                for (int i = 0; i < ringCount; i++)
                {
                    Rigidbody2D pointBody = pointBodies[i];
                    if (pointBody == null) continue;

                    Vector2 targetPosition;
                    if (restPoints != null && i < restPoints.Length && restPoints[i] != null)
                        targetPosition = restPoints[i].transform.position;
                    else if (_localSpawnPositions != null && i < _localSpawnPositions.Length)
                        targetPosition = SpawnLocalToWorld(_localSpawnPositions[i]);
                    else
                        targetPosition = pointBody.position;

                    ResetBodyPose(pointBody, targetPosition, pointBody.rotation);
                }
            }

            if (_latticeBodies != null)
            {
                for (int i = 0; i < _latticeBodies.Length; i++)
                {
                    Rigidbody2D latticeBody = _latticeBodies[i];
                    if (latticeBody == null) continue;

                    Vector2 targetPosition;
                    if (_latticeRestPoints != null && i < _latticeRestPoints.Length && _latticeRestPoints[i] != null)
                        targetPosition = _latticeRestPoints[i].transform.position;
                    else if (_latticeLocalRestPositions != null && i < _latticeLocalRestPositions.Length)
                        targetPosition = SpawnLocalToWorld(_latticeLocalRestPositions[i]);
                    else
                        targetPosition = latticeBody.position;

                    ResetBodyPose(latticeBody, targetPosition, latticeBody.rotation);
                }
            }

            if (centreBody != null)
            {
                Vector2 centrePosition = transform.TransformPoint(
                    new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f));
                ResetBodyPose(centreBody, centrePosition, 0f);
            }

            if (_chainLinkBodies != null && pointBodies != null && pointBodies.Length > 1)
            {
                int chainCount = Mathf.Min(_chainLinkBodies.Length, pointBodies.Length);
                for (int i = 0; i < chainCount; i++)
                {
                    Rigidbody2D chainBody = _chainLinkBodies[i];
                    Rigidbody2D startBody = pointBodies[i];
                    Rigidbody2D endBody = pointBodies[(i + 1) % pointBodies.Length];
                    if (chainBody == null || startBody == null || endBody == null) continue;

                    Vector2 edge = endBody.position - startBody.position;
                    float edgeAngle = Mathf.Atan2(edge.y, edge.x) * Mathf.Rad2Deg;
                    ResetBodyPose(chainBody, startBody.position, edgeAngle);
                }
            }

            if (_prevPointSpeeds != null)
            {
                for (int i = 0; i < _prevPointSpeeds.Length; i++)
                    _prevPointSpeeds[i] = 0f;
            }

            if (!deferTransformSync) Physics2D.SyncTransforms();
            _justWoke = true;

            if (renderMode == SoftBodyRenderMode.MeshDeformation && softMesh != null)
                DeformMesh();
            else if (renderMode == SoftBodyRenderMode.SpriteShapeSpline && spriteShapeController != null)
                UpdateSpriteShape();

            if (enableOutline && outlineRenderer != null)
                UpdateOutline();
        }

        private static void ResetBodyPose(Rigidbody2D body, Vector2 position, float rotation)
        {
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.position = position;
            body.rotation = rotation;
            body.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 0f, rotation));
        }

        private void SetGeneratedObjectsActive(bool active)
        {
            if (!active)
            {
                var generatedObjects = new List<GameObject>();
                AddGameObject(physicsPointsContainer, generatedObjects);
                AddGameObject(chainLinksContainer, generatedObjects);
                AddGameObject(_latticeContainer, generatedObjects);
                AddBodyGameObjects(pointBodies, generatedObjects);
                if (centreBody != null) AddGameObject(centreBody.gameObject, generatedObjects);
                AddBodyGameObjects(_latticeBodies, generatedObjects);
                AddBodyGameObjects(_chainLinkBodies, generatedObjects);

                _sleepActiveObjects = generatedObjects.ToArray();
                _sleepActiveStates = new bool[_sleepActiveObjects.Length];
                for (int i = 0; i < _sleepActiveObjects.Length; i++)
                {
                    GameObject generatedObject = _sleepActiveObjects[i];
                    if (generatedObject == null) continue;
                    _sleepActiveStates[i] = generatedObject.activeSelf;
                    generatedObject.SetActive(false);
                }
                return;
            }

            if (_sleepActiveObjects == null) return;
            for (int i = 0; i < _sleepActiveObjects.Length; i++)
            {
                GameObject generatedObject = _sleepActiveObjects[i];
                if (generatedObject == null) continue;
                bool previousState = _sleepActiveStates == null ||
                                     i >= _sleepActiveStates.Length ||
                                     _sleepActiveStates[i];
                generatedObject.SetActive(previousState);
            }
            _sleepActiveObjects = null;
            _sleepActiveStates = null;
        }


        private static void AddGameObject(GameObject source, List<GameObject> destination)
        {
            if (source != null && !destination.Contains(source))
                destination.Add(source);
        }

        private static void AddBodyGameObjects(Rigidbody2D[] source, List<GameObject> destination)
        {
            if (source == null) return;
            for (int i = 0; i < source.Length; i++)
            {
                if (source[i] != null)
                    destination.Add(source[i].gameObject);
            }
        }

        /// <summary>
        /// Returns true if any active camera is within <see cref="proximityWakeDistance"/> of this
        /// transform, measured in the XY plane only (Z is ignored). This prevents a 2D camera at
        /// Z = -10 from registering as "near" every object in the scene.
        /// </summary>
        private bool IsAnyCameraWithinProximity()
        {
            Vector2 myPos2D = transform.position;
            float sqrDist   = proximityWakeDistance * proximityWakeDistance;

            foreach (Camera cam in GetCachedCameras())
            {
                if (cam == null || !cam.isActiveAndEnabled) continue;
                Vector2 camPos2D = cam.transform.position;
                if ((camPos2D - myPos2D).sqrMagnitude <= sqrDist)
                    return true;
            }
            return false;
        }

        /// <summary>
        /// Returns true when EVERY active camera is further than <see cref="distanceSleepThreshold"/>
        /// from this transform in the XY plane. Used by distance-based sleep so platform soft bodies
        /// that are always frustum-visible can still be put to sleep when they scroll off-screen.
        /// </summary>
        private bool IsAllCamerasBeyondSleepThreshold()
        {
            Vector2 myPos2D = transform.position;
            float sqrDist   = distanceSleepThreshold * distanceSleepThreshold;

            foreach (Camera cam in GetCachedCameras())
            {
                if (cam == null || !cam.isActiveAndEnabled) continue;
                Vector2 camPos2D = cam.transform.position;
                if ((camPos2D - myPos2D).sqrMagnitude <= sqrDist)
                    return false; // at least one camera is close enough — stay awake
            }
            return true; // no camera is within range
        }

        /// <summary>
        /// Attaches a <see cref="SoftBodyVisibilityProxy"/> component to whichever renderer child
        /// (mesh or sprite-shape) is currently active. The proxy forwards OnBecameVisible /
        /// OnBecameInvisible callbacks back to this component.
        /// Safe to call multiple times — removes any stale proxy first.
        /// </summary>
        private void AttachVisibilityProxy()
        {
            // Remove any previous proxy (re-setup case).
            foreach (var old in GetComponentsInChildren<SoftBodyVisibilityProxy>())
                SafeDestroy(old);

            GameObject rendererChild = null;

            if (renderMode == SoftBodyRenderMode.MeshDeformation)
                rendererChild = meshChild;
            else if (spriteShapeController != null)
                rendererChild = spriteShapeController.gameObject;

            if (rendererChild == null) return;

            var proxy = rendererChild.AddComponent<SoftBodyVisibilityProxy>();
            proxy.Owner = this;
        }

        // ─── Setup ────────────────────────────────────────────────────────────────

        /// <summary>
        /// Builds the physics ring, spring network, and renderer.
        /// Safe to call more than once — cleans up previous state first.
        /// </summary>
        [ContextMenu("Setup Soft Body")]
        public void Setup()
        {
            // Always clean up first — the isSetup guard is unreliable because isSetup is
            // not serialized and resets to false on every domain reload / recompile, even
            // when containers are still alive in the hierarchy.
            Cleanup();

            ResolveRadius();
            ConfigureAnchorBody();

            // When the anchor Rigidbody2D is kinematic it is immovable — centre springs that
            // target the root body act as an infinitely stiff wall, preventing deformation.
            // Rest-position springs target individual per-point kinematic anchors instead,
            // so each ring point can still be pushed inward and spring back independently.
            if (useKinematicAnchor && !useRestPositionSprings)
            {
                useRestPositionSprings = true;
                Debug.Log($"[SpriteSoftBody2D] '{name}': Kinematic anchor detected — " +
                          "Rest Position Springs enabled automatically to allow deformation.");
            }

            SpawnPhysicsPoints();
            if (useRestPositionSprings) SpawnRestPoints();
            if (enableCentrePoint) SpawnCentrePoint();
            ConnectSprings();
            if (ignoreInternalCollisions)
                IgnoreInternalCollisions();

            if (enableChainLinks)
                SpawnChainLinks();

            if (renderMode == SoftBodyRenderMode.MeshDeformation)
            {
                BuildMeshChild();
                MapMeshToPoints();
            }
            else
            {
                InitSpriteShape();
            }

            if (enableMorphBounds)
                BuildMorphBoundaries();

            if (enableOutline)
                InitOutlineRenderer();

            InitRippleState();

            // Reset performance state so culling/throttle start cleanly.
            _isVisible = true;
            _invisibleSince = float.NegativeInfinity;
            _fixedUpdateCounter = 0;
            _updateCounter = 0;
            _physicsCurrentlySleeping = false;

            // Apply fixed timestep override (global — affects all physics in the scene).
            // Only the first instance that runs with overrideFixedTimestep enabled actually
            // sets Time.fixedDeltaTime; subsequent instances skip to avoid redundant writes
            // and race conditions between objects with different timestep values.
            if (overrideFixedTimestep && !_timestepOverrideApplied)
            {
                if (_originalFixedDeltaTime < 0f)
                    _originalFixedDeltaTime = Time.fixedDeltaTime;
                Time.fixedDeltaTime = overrideFixedTimestepValue;
                _timestepOverrideApplied = true;
            }

            // Attach visibility proxy to the renderer child.
            AttachVisibilityProxy();

            // ── Interior Lattice (experimental) ───────────────────────────────────
            if (enableInteriorLattice)
                SetupLattice();

            // ── Bone Tracking ─────────────────────────────────────────────────────
            // Must run after SetupLattice so lattice points are already spawned.
            if (useBoneTracking)
                SetupBoneTracking();

            // Component overrides are applied after SetupLattice and SetupBoneTracking
            // so that _latticePoints is already populated when the lattice override block runs.
            if (useComponentOverrides)
                ApplyComponentOverrides();

            // ── Re-seed Morph Bounds after bone tracking ──────────────────────────
            // BuildMorphBoundaries was called before SetupBoneTracking, so the initial
            // _lastGoodLocalPositions seed did not yet know about bone-reparented rest anchors.
            // Re-seed now so the first frame's "last good" positions reflect the actual
            // bone-driven rest anchor positions rather than the pre-reparent spawn positions.
            if (enableMorphBounds)
                BuildMorphBoundaries();

            _appliedMaxStretchMultiplier = maxStretchMultiplier;
            isSetup = true;
            if (Application.isPlaying) DrivePartialRingAnchors();
            Debug.Log($"[SpriteSoftBody2D] '{name}' ready — {pointCount} pts, radius={bodyRadius:F3}, mode={renderMode}");
        }

        // ─── Partial Soft Body Helpers ────────────────────────────────────────────

        /// <summary>
        /// Returns true when <paramref name="pointIndex"/> falls inside the frozen arc
        /// defined by <see cref="partialFrozenStart"/> / <see cref="partialFrozenEnd"/>.
        /// <see cref="partialRingOffset"/> shifts which physical index is treated as t = 0,
        /// letting the user rotate the arc without changing the start/end values.
        /// When a paint mask is active (length == total) it takes full precedence over the arc math.
        /// Safe to call at edit time (does not require isSetup).
        /// </summary>
        public bool IsPointFrozen(int pointIndex, int total)
        {
            if (!usePartialSoftBody || !useRestPositionSprings || total == 0) return false;

            // Paint mask takes precedence when it matches the current point count.
            if (partialPaintMask != null && partialPaintMask.Length == total)
                return partialPaintMask[pointIndex];

            // Fallback: arc slider math.
            float t = Mathf.Repeat(pointIndex / (float)total - partialRingOffset, 1f);
            if (partialFrozenStart <= partialFrozenEnd)
                return t >= partialFrozenStart && t < partialFrozenEnd;
            // Arc wraps around the seam.
            return t >= partialFrozenStart || t < partialFrozenEnd;
        }

#if UNITY_EDITOR
        // ── Editor-only ring paint API ────────────────────────────────────────────

        /// <summary>
        /// Returns world-space positions and current frozen state for every ring point.
        /// Works both pre-setup (from resolved preview positions) and post-setup (live GameObjects).
        /// </summary>
        public bool GetRingPreviewPositions(out Vector2[] worldPositions, out bool[] frozenMask)
        {
            // Post-setup: use live GameObjects.
            if (isSetup && physicsPoints != null && physicsPoints.Length > 0)
            {
                int n = physicsPoints.Length;
                worldPositions = new Vector2[n];
                frozenMask = new bool[n];
                for (int i = 0; i < n; i++)
                {
                    worldPositions[i] = physicsPoints[i] != null
                        ? (Vector2)physicsPoints[i].transform.position
                        : (Vector2)(Vector3)SpawnLocalToWorld(_localSpawnPositions != null ? _localSpawnPositions[i] : Vector2.zero);
                    frozenMask[i] = IsPointFrozen(i, n);
                }
                return true;
            }

            // Pre-setup: resolve from serialized data.
            Vector3[] preview = ResolveGizmoWorldPositions();
            if (preview == null || preview.Length == 0)
            {
                worldPositions = null;
                frozenMask = null;
                return false;
            }

            int count = preview.Length;
            worldPositions = new Vector2[count];
            frozenMask = new bool[count];
            for (int i = 0; i < count; i++)
            {
                worldPositions[i] = preview[i];
                frozenMask[i] = IsPointFrozen(i, count);
            }
            return true;
        }

        /// <summary>
        /// Writes a new per-point paint mask for the ring. Pass null or empty to clear (revert to arc sliders).
        /// </summary>
        public void SetPartialPaintMask(bool[] mask)
        {
            partialPaintMask = (mask != null && mask.Length > 0) ? mask : null;
            UnityEditor.EditorUtility.SetDirty(this);
        }
#endif

        // ─── Destroy Helpers ──────────────────────────────────────────────────────

        /// <summary>
        /// Destroys a UnityEngine.Object safely in both Edit Mode and Play Mode.
        /// <c>Destroy</c> is a no-op in Edit Mode; only <c>DestroyImmediate</c> works there.
        /// </summary>
        private static void SafeDestroy(Object obj)
        {
            if (obj == null) return;
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }

        /// <summary>
        /// Assigns <paramref name="tag"/> to <paramref name="go"/>.
        /// Silently skips if the tag is null, empty, or not defined in the project's tag list
        /// to avoid the UnityException thrown by setting an undefined tag.
        /// </summary>
        private static void TrySetTag(GameObject go, string tag)
        {
            if (go == null || string.IsNullOrEmpty(tag)) return;
            try { go.tag = tag; }
            catch (UnityException)
            {
                Debug.LogWarning($"[SpriteSoftBody2D] Tag '{tag}' is not defined. " +
                    "Add it via Edit → Project Settings → Tags & Layers before using it.");
            }
        }

        /// <summary>
        /// Sweeps all direct children of this transform and destroys every one whose name
        /// matches <paramref name="containerName"/>. This catches orphaned duplicates that
        /// were left behind when <c>Destroy</c> was called in Edit Mode (no-op there) or
        /// when C# references became stale after a domain reload.
        /// </summary>
        private void DestroyChildByName(string containerName)
        {
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform child = transform.GetChild(i);
                if (child.name == containerName)
                    SafeDestroy(child.gameObject);
            }
        }

        /// <summary>
        /// Domain-reload-safe fallback: sweeps through every bone in the assigned SpriteSkin
        /// and destroys any direct child whose name starts with the bone-tracking container
        /// prefixes ("SoftBody_RestAnchors" and "SoftBody_LatticeRest").
        /// Container names follow the format: Prefix(BoneName)(SoftBodyName), e.g.
        /// SoftBody_RestAnchors(Back_Lower)(Boob Right).
        /// This is necessary because those containers are parented to bones (which live
        /// elsewhere in the hierarchy), so <see cref="DestroyChildByName"/> cannot reach them.
        /// Called at the start of <see cref="Cleanup"/> even when stored container references
        /// are still valid, so duplicates left by a domain reload are always swept.
        /// </summary>
        private void CleanupOrphanedBoneContainers()
        {
            // Resolve which bones to sweep: prefer the assigned SpriteSkin, fall back to
            // searching for any SpriteSkin on this GameObject.
            SpriteSkin skin = boneTrackingSpriteSkin != null
                ? boneTrackingSpriteSkin
                : GetComponent<SpriteSkin>();

            if (skin == null) return;

            Transform[] bones = skin.boneTransforms;
            if (bones == null) return;

            // Only destroy containers that belong to THIS soft body. Container names follow the
            // format Prefix(BoneName)(SoftBodyName), so checking EndsWith(SoftBodyName) is
            // sufficient to avoid touching containers created by other SpriteSoftBody2D components
            // that share the same bones (e.g. Boob Left and Boob Right on Back_Upper).
            string ownerSuffix = $"({gameObject.name})";

            foreach (Transform bone in bones)
            {
                if (bone == null) continue;

                for (int i = bone.childCount - 1; i >= 0; i--)
                {
                    Transform child = bone.GetChild(i);
                    if ((child.name.StartsWith("SoftBody_RestAnchors") ||
                         child.name.StartsWith("SoftBody_LatticeRest")) &&
                         child.name.EndsWith(ownerSuffix))
                    {
                        SafeDestroy(child.gameObject);
                    }
                }
            }
        }

        private void Cleanup()
        {
            isSetup = false;
            _partialOriginalBodyTypes = null;
            _partialVertexOwners = null;
            _partialOwnerRingWeights = null;
            _partialOwnerLatticeMap = null;

            // ── Bone Tracking — must run FIRST, before rest point arrays are nulled ──
            // Restore anchors to their original parents, then destroy the bone containers.
            // This must happen before restPoints / _latticeRestPoints are set to null below.
            if (_restAnchorOriginalParents != null && restPoints != null)
            {
                for (int i = 0; i < Mathf.Min(_restAnchorOriginalParents.Length, restPoints.Length); i++)
                {
                    if (restPoints[i] != null && _restAnchorOriginalParents[i] != null)
                        restPoints[i].transform.SetParent(_restAnchorOriginalParents[i], true);
                }
            }
            if (_latticeRestAnchorOriginalParents != null && _latticeRestPoints != null)
            {
                for (int i = 0; i < Mathf.Min(_latticeRestAnchorOriginalParents.Length, _latticeRestPoints.Length); i++)
                {
                    if (_latticeRestPoints[i] != null && _latticeRestAnchorOriginalParents[i] != null)
                        _latticeRestPoints[i].transform.SetParent(_latticeRestAnchorOriginalParents[i], true);
                }
            }
            _restAnchorOriginalParents       = null;
            _latticeRestAnchorOriginalParents = null;

            // Destroy per-bone container GameObjects using stored references first.
            if (_boneRestContainers != null)
            {
                foreach (GameObject c in _boneRestContainers)
                    if (c != null) SafeDestroy(c);
                _boneRestContainers = null;
            }
            if (_boneLatticeRestContainers != null)
            {
                foreach (GameObject c in _boneLatticeRestContainers)
                    if (c != null) SafeDestroy(c);
                _boneLatticeRestContainers = null;
            }

            // Fallback sweep: after a domain reload the stored container references are lost.
            // Search through every bone in the SpriteSkin and destroy any matching containers.
            // This is the only reliable way to remove containers that live outside our own hierarchy.
            CleanupOrphanedBoneContainers();

            // Vertex sampling buffers.
            _ringPointVertexIndices    = null;
            _latticePointVertexIndices = null;
            _spriteSkinVertexBuffer    = null;

            // Restore SpriteRenderer visibility and SpriteSkin state after bone tracking teardown.
            SpriteRenderer spriteRendererForRestore = GetComponent<SpriteRenderer>();
            if (spriteRendererForRestore != null) spriteRendererForRestore.enabled = _spriteRendererWasEnabled;

            if (boneTrackingSpriteSkin != null)
            {
                boneTrackingSpriteSkin.forceCpuDeformation = false;
                boneTrackingSpriteSkin.enabled = true;
            }

            // ── Reference-based destruction ─────────────────────────────────────
            if (physicsPoints != null)
            {
                for (int i = 0; i < physicsPoints.Length; i++)
                {
                    if (physicsPoints[i] != null)
                    {
                        SafeDestroy(physicsPoints[i]);
                        physicsPoints[i] = null; // clear immediately so no stale ref window
                    }
                }
            }

            if (physicsPointsContainer != null) SafeDestroy(physicsPointsContainer);
            physicsPointsContainer = null;
            physicsPoints = null;
            pointBodies = null;

            if (chainLinksContainer != null) SafeDestroy(chainLinksContainer);
            chainLinksContainer = null;
            chainLinks = null;

            // GPU deformation owns native buffers that reference the current runtime mesh.
            // Release them before the mesh child is destroyed or rebuilt.
            ReleaseGPUVisualInterpolationResources();
            hasGpuVisualMesh = false;
#if GOOEY_GPU_STITCHING
            gpuStitchFailed = false;
#endif

            if (meshChild != null) SafeDestroy(meshChild);
            meshChild = null;
            softMesh = null;
            baseVertices = null;
            vertexOffsets = null;
            vertexWeights = null;
            _ringSmoothBuffer    = null;
            _ringCurrentSmoothed = null;
            _meshNeighbors          = null;
            _laplacianBuffer        = null;
            _ringRestTangentAngles  = null;
            _ringDeltaAngles        = null;

            if (restPointsContainer != null) SafeDestroy(restPointsContainer);
            restPointsContainer = null;
            restPoints = null;
            restPointBodies = null;
            _anchorBody = null;

            // ── Centre point ─────────────────────────────────────────────────────
            if (centrePointObject != null) SafeDestroy(centrePointObject);
            centrePointObject = null;
            centreBody = null;

            if (_softBodyFillMaterial != null)
            {
                // Only destroy if this is a runtime-created material (not a saved project asset).
                // Saved assets must not be destroyed — doing so triggers a Unity error at runtime
                // ("Destroying assets is not permitted") and would permanently delete the file.
#if UNITY_EDITOR
                bool isSavedAsset = UnityEditor.AssetDatabase.Contains(_softBodyFillMaterial);
#else
                bool isSavedAsset = false;
#endif
                if (!isSavedAsset)
                    SafeDestroy(_softBodyFillMaterial);
                _softBodyFillMaterial = null;
            }
            _fillPropertyBlock = null;

            if (spriteShapeController != null
                && spriteShapeController.transform.parent == transform
                && spriteShapeController.gameObject.name == "SoftBody_SpriteShape")
            {
                SafeDestroy(spriteShapeController.gameObject);
                spriteShapeController = null;
            }

            // ── Name-based fallback sweep ────────────────────────────────────────
            // Catches orphaned containers left behind when:
            //   • Destroy() was called in Edit Mode (no-op there, DestroyImmediate needed)
            //   • C# references were lost after a domain reload / recompile
            DestroyChildByName("SoftBody_Points");
            DestroyChildByName("SoftBody_RestAnchors");
            DestroyChildByName("SoftBody_ChainLinks");
            DestroyChildByName("SoftBody_Mesh");
            DestroyChildByName("SoftBody_SpriteShape");
            DestroyChildByName("SoftBody_Centre");
            DestroyChildByName(SleepCollisionProxyName);
            _sleepCollisionProxyObject = null;
            _sleepCollisionProxyBody = null;
            _sleepCollisionProxy = null;
            _sleepSimulatedStates = null;
            _sleepActiveObjects = null;
            _sleepActiveStates = null;

            _localSpawnPositions = null;
            _appliedMaxStretchMultiplier = 0f;
            _lastRepairTime = float.NegativeInfinity;

            ClearMorphOutline();
            _lastGoodLocalPositions = null;
            _pointOutOfMorphBounds = null;
            _latticeLastGoodLocalPositions = null;
            _latticePointOutOfMorphBounds = null;
            _morphBoundsNeedsCalibration = false;

            _activeRipples = null;
            _prevPointSpeeds = null;

            // ── Performance proxy ─────────────────────────────────────────────────
            _isVisible = true;
            _invisibleSince = float.NegativeInfinity;
            _outsideManagedBoundsSince = float.NegativeInfinity;
            _hasEnteredManagedCameraBounds = false;
            _physicsCurrentlySleeping = false;

            // Restore global fixed timestep if this instance was the one that changed it.
            if (overrideFixedTimestep && _originalFixedDeltaTime > 0f)
            {
                Time.fixedDeltaTime = _originalFixedDeltaTime;
                _originalFixedDeltaTime = -1f;
                _timestepOverrideApplied = false;
            }

            // ── Interior Lattice ──────────────────────────────────────────────────
            CleanupLattice();
        }

        /// <summary>
        /// Detects children created by an edit-time Setup() and reconnects all runtime
        /// arrays to them. Returns true if a valid pre-built setup was found and wired up,
        /// in which case Start() skips Setup() entirely.
        /// </summary>
        private bool TryReconnectExistingSetup()
        {
            // Locate the physics points container. Support both the new grouped layout
            // (SoftBody_Points/SoftPoint_0) and the legacy flat layout (SoftPoint_0 direct child).
            Transform container = transform.Find("SoftBody_Points");
            Transform pointRoot = container ?? transform;

            if (pointRoot.Find("SoftPoint_0") == null) return false;

            physicsPointsContainer = container?.gameObject;

            // Gather all ring point children in index order.
            var points = new List<GameObject>(pointCount);
            for (int i = 0; i < pointCount; i++)
            {
                Transform pt = pointRoot.Find($"SoftPoint_{i}");
                if (pt == null)
                {
                    Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Found SoftPoint_0 but SoftPoint_{i} is missing. Falling back to fresh Setup.");
                    return false;
                }
                points.Add(pt.gameObject);
            }

            physicsPoints = points.ToArray();
            pointBodies = new Rigidbody2D[pointCount];
            for (int i = 0; i < pointCount; i++)
                pointBodies[i] = physicsPoints[i].GetComponent<Rigidbody2D>();

            // Reconnect chain links if they were created at setup time.
            if (enableChainLinks)
            {
                Transform chainContainer = transform.Find("SoftBody_ChainLinks");
                if (chainContainer != null)
                {
                    chainLinksContainer = chainContainer.gameObject;
                    chainLinks = new GameObject[pointCount];
                    for (int i = 0; i < pointCount; i++)
                    {
                        Transform cl = chainContainer.Find($"ChainLink_{i}");
                        chainLinks[i] = cl != null ? cl.gameObject : null;
                    }

                    // Cache Rigidbody2D references so SetPhysicsSleep can include chain links.
                    _chainLinkBodies = new Rigidbody2D[chainLinks.Length];
                    for (int i = 0; i < chainLinks.Length; i++)
                    {
                        if (chainLinks[i] != null)
                            _chainLinkBodies[i] = chainLinks[i].GetComponent<Rigidbody2D>();
                    }

                    ReIgnoreChainLinkCollisions();
                }
            }

            // Reconnect mesh child (MeshDeformation mode).
            if (renderMode == SoftBodyRenderMode.MeshDeformation)
            {
                Transform meshChildTransform = transform.Find("SoftBody_Mesh");
                if (meshChildTransform != null)
                {
                    meshChild = meshChildTransform.gameObject;
                    MeshFilter mf = meshChild.GetComponent<MeshFilter>();

                    if (mf != null && mf.sharedMesh != null)
                    {
                        // Keep the saved asset on sharedMesh so the prefab reference stays valid.
                        // Clone it into a runtime instance that DeformMesh() can freely mutate
                        // without ever writing back into the project asset on disk.
                        // (This path only runs at runtime from Start(), so mf.mesh is a real clone.)
                        softMesh = Instantiate(mf.sharedMesh);
                        softMesh.name = mf.sharedMesh.name + "_Runtime";
                        mf.mesh = softMesh;
                        baseVertices = (Vector3[])softMesh.vertices.Clone();
                        vertexCount = baseVertices.Length;
                        MapMeshToPoints();
                    }
                    else if (mf != null && mf.sharedMesh == null)
                    {
                        // sharedMesh is null — the prefab lost its mesh reference (in-memory mesh
                        // was assigned to sharedMesh at edit time, then lost on domain reload).
                        // Fall back to a full Setup() to regenerate and re-save a real mesh asset.
                        Debug.LogWarning($"[SpriteSoftBody2D] '{name}': SoftBody_Mesh has no sharedMesh — " +
                                         "mesh reference was not saved as an asset. Falling back to fresh Setup().");
                        return false;
                    }

                    // Recover the material when the MeshRenderer's sharedMaterial is missing.
                    // This happens when dragging a prefab whose material was runtime-only and
                    // could not be serialized by Unity. Re-clone it from the SpriteRenderer so
                    // the mesh renders correctly without requiring a full Reset.
                    MeshRenderer mr = meshChild.GetComponent<MeshRenderer>();
                    if (mr != null && mr.sharedMaterial == null)
                    {
                        var sr = GetComponent<SpriteRenderer>();
                        if (sr != null && sr.sprite != null)
                        {
                            Shader spriteShader = sr.sharedMaterial != null
                                ? sr.sharedMaterial.shader
                                : (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                                   ?? Shader.Find("Sprites/Default"));

                            var mat = sr.sharedMaterial != null
                                ? new Material(sr.sharedMaterial)
                                : new Material(spriteShader);

                            mat.name = $"{name}_SoftBodyMesh";

                            if (sr.sprite.texture != null)
                            {
                                mat.mainTexture = sr.sprite.texture;
                                if (mat.HasProperty("_BaseMap"))
                                    mat.SetTexture("_BaseMap", sr.sprite.texture);
                            }

                            _softBodyFillMaterial = mat;
                            TrySaveMaterialAsset(mat, sr.sprite);
                            mr.sharedMaterial = _softBodyFillMaterial;

                            mr.sortingLayerID = sr.sortingLayerID;
                            mr.sortingOrder   = sr.sortingOrder;
                        }
                    }
                }
            }
            // Reconnect SpriteShape child (SpriteShapeSpline mode).
            else if (renderMode == SoftBodyRenderMode.SpriteShapeSpline && spriteShapeController == null)
            {
                Transform ssChild = transform.Find("SoftBody_SpriteShape");
                if (ssChild != null)
                    spriteShapeController = ssChild.GetComponent<SpriteShapeController>();
            }

            // Reconnect outline renderer if it was auto-created.
            if (enableOutline && outlineRenderer == null)
            {
                Transform outlineTransform = transform.Find("SoftBody_Outline");
                if (outlineTransform != null)
                {
                    outlineRenderer = outlineTransform.GetComponent<LineRenderer>();
                }
            }

            // Reconnect rest-position anchors if they were created at edit time.
            if (useRestPositionSprings)
            {
                Transform restContainer = transform.Find("SoftBody_RestAnchors");
                restPointsContainer = restContainer != null ? restContainer.gameObject : null;

                restPoints      = new GameObject[pointCount];
                restPointBodies = new Rigidbody2D[pointCount];

                for (int i = 0; i < pointCount; i++)
                {
                    // Primary: find the rest point inside the original container (no bone tracking).
                    Transform rp = restContainer != null ? restContainer.Find($"RestPoint_{i}") : null;

                    // Fallback: after SetupBoneTracking the RestPoint is reparented under a bone
                    // container (SoftBody_RestAnchors(BoneName)(SoftBodyName)).  The SpringJoint2D on the physics
                    // point still holds a direct Rigidbody2D reference to it, so read it from there.
                    if (rp == null && physicsPoints != null && i < physicsPoints.Length && physicsPoints[i] != null)
                    {
                        foreach (SpringJoint2D sj in physicsPoints[i].GetComponents<SpringJoint2D>())
                        {
                            if (sj.connectedBody != null && sj.connectedBody.gameObject.name == $"RestPoint_{i}")
                            {
                                rp = sj.connectedBody.transform;
                                break;
                            }
                        }
                    }

                    if (rp != null)
                    {
                        restPoints[i]      = rp.gameObject;
                        restPointBodies[i] = rp.GetComponent<Rigidbody2D>();
                    }
                }

                // Validate that rest springs on ring points actually connect to their
                // rest anchor bodies. If connectedBody is null on any rest-type spring,
                // the setup is stale (e.g. from a previous world-space build) and cannot
                // be trusted — fall back to a full Setup() to regenerate everything cleanly.
                if (physicsPoints != null && restPointBodies != null)
                {
                    for (int i = 0; i < pointCount; i++)
                    {
                        if (physicsPoints[i] == null || restPointBodies[i] == null) continue;
                        bool foundValidRestSpring = false;
                        foreach (SpringJoint2D sj in physicsPoints[i].GetComponents<SpringJoint2D>())
                        {
                            if (sj.connectedBody == restPointBodies[i]) { foundValidRestSpring = true; break; }
                        }
                        if (!foundValidRestSpring)
                        {
                            Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Stale rest springs detected (connectedBody mismatch). Falling back to fresh Setup().");
                            return false;
                        }
                    }
                }

            }

            restArea = ComputeArea();
            // Always recalculate _localSpawnPositions from the current sprite during reconnect.
            // Reusing the serialised cache risks stamping in stale positions from an older Setup
            // that ran before coordinate-system fixes (e.g. bounds.center offset) were applied.
            // RecoverShape() and other runtime consumers will receive fresh, correct positions.
            _localSpawnPositions = ResolveSpawnPositions();

            // Reconnect centre point body if it was created at setup time.
            if (enableCentrePoint)
            {
                Transform centreT = transform.Find("SoftBody_Centre");
                if (centreT != null)
                {
                    centrePointObject = centreT.gameObject;
                    centreBody = centreT.GetComponent<Rigidbody2D>();
                }
            }

            // Rebuild morph boundary polygons from the persisted spawn positions.
            if (enableMorphBounds && _localSpawnPositions != null)
                BuildMorphBoundaries();

            InitRippleState();

            _isVisible = true;
            _invisibleSince = float.NegativeInfinity;
            _fixedUpdateCounter = 0;
            _updateCounter = 0;

            AttachVisibilityProxy();

            // ── Interior Lattice (experimental) ───────────────────────────────────
            if (enableInteriorLattice)
            {
                ReconnectLattice();
                FinaliseLatticeSetup();
            }

            // ── Bone Tracking ─────────────────────────────────────────────────────
            // SetupBoneTracking is safe to call after reconnect because it only reads
            // existing physicsPoints / _latticePoints positions and does not spawn objects.
            if (useBoneTracking)
                SetupBoneTracking();

            // Re-seed morph bounds after bone tracking so _lastGoodLocalPositions reflects
            // bone-reparented rest anchor positions rather than the pre-reparent seed above.
            if (enableMorphBounds && _localSpawnPositions != null)
                BuildMorphBoundaries();

            _appliedMaxStretchMultiplier = maxStretchMultiplier;
            isSetup = true;
            if (Application.isPlaying) DrivePartialRingAnchors();
            RefreshOutline();
            Debug.Log($"[SpriteSoftBody2D] '{name}' reconnected to existing edit-time setup — {pointCount} pts.");
            return true;
        }

        /// <summary>Tears down the soft body and destroys all generated children.</summary>
        [ContextMenu("Reset Soft Body")]
        public void ResetBody()
        {
            Cleanup();
            Debug.Log("[SpriteSoftBody2D] Reset.");
        }

        // ─── Radius Resolution ────────────────────────────────────────────────────

        private void ResolveRadius()
        {
            if (!autoSizeFromSprite) return;

            var sr = GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null) return;

            // sprite.bounds is in local sprite units — unaffected by Transform scale.
            Vector2 localSize = sr.sprite.bounds.size;
            bodyRadius = Mathf.Max(localSize.x, localSize.y) * 0.5f;
        }

        // ─── Anchor Body ──────────────────────────────────────────────────────────

        private void ConfigureAnchorBody()
        {
            _anchorBody = GetComponent<Rigidbody2D>();
            if (useKinematicAnchor)
                _anchorBody.bodyType = RigidbodyType2D.Kinematic;
            else if (freezeAnchorRotation)
                _anchorBody.constraints = RigidbodyConstraints2D.FreezeRotation;
        }

        // ─── Physics Points ───────────────────────────────────────────────────────

        private void SpawnPhysicsPoints()
        {
            physicsPoints = new GameObject[pointCount];
            pointBodies = new Rigidbody2D[pointCount];

            // Group all ring points under a dedicated container to keep the hierarchy clean.
            physicsPointsContainer = new GameObject("SoftBody_Points");
            physicsPointsContainer.transform.SetParent(transform);
            physicsPointsContainer.transform.localPosition = Vector3.zero;
            physicsPointsContainer.transform.localRotation = Quaternion.identity;
            physicsPointsContainer.transform.localScale = Vector3.one;

            float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            float colliderRadius = pointRadius * worldScale;

            // Resolve local-space spawn positions — either silhouette-sampled or circular.
            // For silhouette mode these are centroid-relative; _outlineCentroid converts back
            // to pivot-relative so TransformPoint places the ring at the shape's world location.
            Vector2[] localPositions = ResolveSpawnPositions();
            _localSpawnPositions = localPositions; // cache for RecoverShape()

            // When using sprite silhouette the positions are centroid-relative.
            // Add _outlineCentroid to recover the pivot-relative local position before
            // calling TransformPoint, so the ring lands at the physics shape in world space
            // rather than collapsing to the transform pivot.
            bool needsCentroidShift = useSpriteSilhouette && _outlineCentroid != Vector2.zero;

            for (int i = 0; i < pointCount; i++)
            {
                Vector2 pivotLocal = needsCentroidShift
                    ? localPositions[i] + _outlineCentroid
                    : localPositions[i];
                Vector3 worldPos = transform.TransformPoint(new Vector3(pivotLocal.x, pivotLocal.y, 0f));

                GameObject pt = new GameObject($"SoftPoint_{i}");
                pt.transform.SetParent(physicsPointsContainer.transform);
                pt.transform.position = worldPos;
                pt.layer = pointLayer;
                TrySetTag(pt, ringPointTag);

                Rigidbody2D rb = pt.AddComponent<Rigidbody2D>();
                rb.mass = pointMass;
                rb.linearDamping = pointLinearDamping;
                rb.gravityScale = EffectivePointGravityScale;
                rb.interpolation = pointInterpolation;
                rb.collisionDetectionMode = pointCollisionDetection;
                rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                CircleCollider2D col = pt.AddComponent<CircleCollider2D>();
                col.radius = colliderRadius;
                if (surfaceMaterial != null) col.sharedMaterial = surfaceMaterial;

                physicsPoints[i] = pt;
                pointBodies[i] = rb;
            }
        }

        /// <summary>
        /// Returns pointCount local-space positions for ring point spawning.
        /// Uses the sprite's physics outline when useSpriteSilhouette is true,
        /// falling back to a uniform circle if no physics shape is available.
        /// outlineScale and outlineOffset are applied after the base positions are resolved
        /// so they affect both the silhouette and circular paths identically.
        /// </summary>
        private Vector2[] ResolveSpawnPositions()
        {
            Vector2[] positions;

            if (useSpriteSilhouette)
            {
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null && sr.sprite.GetPhysicsOutlineCount() > 0)
                {
                    Vector2[] outline = SampleSpriteOutline(sr.sprite, pointCount);

                    // GetPhysicsShape returns positions in sprite-pivot-relative local-unit space.
                    // Subtract the centroid to centre the ring on its own geometric centre
                    // (keeps all spring arms equal-length and baseVertices in centroid-relative space).
                    // _outlineCentroid is stored so world-placement and lattice code can convert
                    // centroid-relative positions back to pivot-relative before calling TransformPoint.
                    Vector2 centroid = Vector2.zero;
                    foreach (var p in outline) centroid += p;
                    centroid /= outline.Length;
                    for (int i = 0; i < outline.Length; i++)
                        outline[i] -= centroid;

                    _outlineCentroid = centroid;   // pivot-relative centroid for back-conversion

                    positions = outline;
                }
                else
                {
                    Debug.LogWarning($"[SpriteSoftBody2D] '{name}': useSpriteSilhouette is enabled but the sprite has no physics shape. " +
                                     "Open Sprite Editor → Physics Shape and generate one. Falling back to circular ring.");
                    _outlineCentroid = Vector2.zero; // no centroid shift for circular fallback
                    positions = CircularSpawnPositions();
                }
            }
            else
            {
                _outlineCentroid = Vector2.zero; // no centroid shift for circular mode
                positions = CircularSpawnPositions();
            }

            // Apply ring scale and offset. Scale expands/contracts the ring from its centroid;
            // offset shifts the whole ring in local space. Both are applied after the base
            // positions are resolved so they work identically on silhouette and circular modes.
            if (!Mathf.Approximately(outlineScale, 1f) || outlineOffset != Vector2.zero)
            {
                for (int i = 0; i < positions.Length; i++)
                    positions[i] = positions[i] * outlineScale + outlineOffset;
            }

            return positions;
        }

        /// <summary>Evenly-spaced positions on a circle of radius (bodyRadius - pointRadius).</summary>
        private Vector2[] CircularSpawnPositions()
        {
            float r = Mathf.Max(0.01f, bodyRadius - pointRadius);
            var positions = new Vector2[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                float angle = i * Mathf.PI * 2f / pointCount;
                positions[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * r;
            }
            return positions;
        }

        /// <summary>
        /// Samples pointCount evenly-spaced positions along the largest physics shape outline
        /// of the given sprite. Positions are in sprite local-space (same space as sprite.vertices).
        /// </summary>
        private Vector2[] SampleSpriteOutline(Sprite sprite, int count)
        {
            // Pick the physics shape with the longest perimeter (handles multi-part sprites).
            var path = new List<Vector2>();
            int shapeCount = sprite.GetPhysicsOutlineCount();
            int bestShape = 0;
            float bestLen = -1f;

            for (int s = 0; s < shapeCount; s++)
            {
                var tmp = new List<Vector2>();
                sprite.GetPhysicsOutline(s, tmp);
                float len = PolyPerimeter(tmp);
                if (len > bestLen) { bestLen = len; bestShape = s; }
            }

            sprite.GetPhysicsOutline(bestShape, path);

            // Build cumulative arc-length table for uniform resampling.
            int n = path.Count;
            float[] cumLen = new float[n + 1];
            cumLen[0] = 0f;
            for (int i = 0; i < n; i++)
                cumLen[i + 1] = cumLen[i] + Vector2.Distance(path[i], path[(i + 1) % n]);

            float totalLen = cumLen[n];

            // Sample 'count' evenly-spaced points around the perimeter.
            Vector2[] result = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float target = (float)i / count * totalLen;

                // Linear search is fine — pointCount is small (≤ 64 typical).
                int edge = n - 1;
                for (int j = 0; j < n; j++)
                {
                    if (cumLen[j + 1] >= target) { edge = j; break; }
                }

                float segLen = cumLen[edge + 1] - cumLen[edge];
                float t = segLen > 0f ? (target - cumLen[edge]) / segLen : 0f;
                result[i] = Vector2.Lerp(path[edge], path[(edge + 1) % n], t);
            }

            return result;
        }

        private static float PolyPerimeter(List<Vector2> poly)
        {
            float len = 0f;
            for (int i = 0; i < poly.Count; i++)
                len += Vector2.Distance(poly[i], poly[(i + 1) % poly.Count]);
            return len;
        }

        // ─── Rest-Position Anchors ────────────────────────────────────────────────

        /// <summary>
        /// Creates a kinematic "rest anchor" at each physics point's exact spawn position,
        /// grouped under a SoftBody_RestAnchors child. Each anchor moves with the parent
        /// transform (it is kinematic and parented), so if the whole soft body is relocated,
        /// the rest positions follow correctly.
        /// </summary>
        /// <summary>
        /// Converts a centroid-relative spawn position (from _localSpawnPositions) to world space.
        /// For silhouette mode, _outlineCentroid is added first to recover the pivot-relative
        /// coordinate, then TransformPoint handles the full local→world conversion including
        /// scale and rotation. For circular mode _outlineCentroid is zero, so this is identical
        /// to a plain TransformPoint call.
        /// </summary>
        private Vector3 SpawnLocalToWorld(Vector2 centroidRelative)
        {
            Vector2 pivotLocal = centroidRelative + _outlineCentroid;
            return transform.TransformPoint(new Vector3(pivotLocal.x, pivotLocal.y, 0f));
        }

        private void SpawnRestPoints()
        {
            restPointsContainer = new GameObject("SoftBody_RestAnchors");
            restPointsContainer.transform.SetParent(transform);
            restPointsContainer.transform.localPosition = Vector3.zero;
            restPointsContainer.transform.localRotation = Quaternion.identity;
            restPointsContainer.transform.localScale = Vector3.one;

            restPoints = new GameObject[pointCount];
            restPointBodies = new Rigidbody2D[pointCount];

            for (int i = 0; i < pointCount; i++)
            {
                GameObject rp = new GameObject($"RestPoint_{i}");
                rp.transform.SetParent(restPointsContainer.transform);

                // Place exactly at the physics point's world position — this IS the rest position.
                rp.transform.position = physicsPoints[i].transform.position;

                Rigidbody2D rb = rp.AddComponent<Rigidbody2D>();
                rb.bodyType = RigidbodyType2D.Kinematic;
                rb.simulated = true;

                restPoints[i] = rp;
                restPointBodies[i] = rb;
            }
        }

        /// <summary>
        /// Adds a SpringJoint2D from each physics point to its own kinematic rest anchor.
        /// Rest distance = 0 means the spring is at equilibrium when the point is exactly
        /// at its spawn position — any displacement produces a restoring force proportional
        /// to how far the point has moved, regardless of shape geometry or pivot placement.
        /// </summary>
        private void ConnectRestPositionSprings()
        {
            float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            float leashRadius = restLeashMultiplier * bodyRadius * worldScale;

            for (int i = 0; i < pointCount; i++)
            {
                SpringJoint2D joint = physicsPoints[i].AddComponent<SpringJoint2D>();
                joint.connectedBody = restPoints[i].GetComponent<Rigidbody2D>();
                joint.autoConfigureDistance = false;
                joint.distance = 0f;
                joint.frequency = restPositionFrequency;
                joint.dampingRatio = restPositionDampingRatio;
                joint.enableCollision = false;

                if (enableRestLeash)
                    AddLeash(physicsPoints[i], restPoints[i], leashRadius);
            }
        }

        private void IgnoreInternalCollisions()
        {
            // Ring points ignore each other
            for (int i = 0; i < pointCount; i++)
            {
                CircleCollider2D colA = physicsPoints[i].GetComponent<CircleCollider2D>();
                if (colA == null) continue;
                for (int j = i + 1; j < pointCount; j++)
                {
                    CircleCollider2D colB = physicsPoints[j].GetComponent<CircleCollider2D>();
                    if (colB != null)
                        Physics2D.IgnoreCollision(colA, colB, true);
                }
            }

            // Ring points ignore ancestor colliders
            var ancestorColliders = new List<Collider2D>();
            Transform t = transform.parent;
            while (t != null)
            {
                ancestorColliders.AddRange(t.GetComponents<Collider2D>());
                t = t.parent;
            }

            foreach (var ancestorCol in ancestorColliders)
            {
                foreach (var pt in physicsPoints)
                {
                    CircleCollider2D ptCol = pt.GetComponent<CircleCollider2D>();
                    if (ptCol != null)
                        Physics2D.IgnoreCollision(ptCol, ancestorCol, true);
                }
            }

            // Ring points ignore the centre push collider — the centre body's own Rigidbody2D
            // handles forces from ring contact, keeping them off the character's Rigidbody2D.
            // We ONLY suppress ring↔centre collisions here; the push collider still pushes
            // ring points outward through its Rigidbody2D spring connection.
            // Note: centrePushCollider collisions are intentionally NOT ignored —
            // we need ring points to physically contact the centre push collider so
            // it can maintain the body shape. What we ignore here is ring↔ring only.
            // The centre collider IS allowed to hit ring points (that is its purpose).
        }

        // ─── External Collider Registration ──────────────────────────────────────

        /// <summary>
        /// Tells Box2D to ignore (or restore) collisions between <paramref name="externalCollider"/>
        /// and every ring-point <c>CircleCollider2D</c> and chain-link <c>CapsuleCollider2D</c>
        /// owned by this soft body.
        ///
        /// Call this for any collider placed inside or around the soft body as a rigid skeleton.
        /// Without it Box2D resolves contact between the skeleton and the dynamic ring points,
        /// producing internal reaction forces that resist the parent body's movement — causing
        /// reduced jump height and slower falling.
        /// </summary>
        /// <param name="externalCollider">The skeleton (or other external) collider to register.</param>
        /// <param name="ignore">
        ///   <c>true</c> (default) suppresses collisions; <c>false</c> restores them.
        /// </param>
        public void IgnoreCollider(Collider2D externalCollider, bool ignore = true)
        {
            if (externalCollider == null || physicsPoints == null) return;

            foreach (GameObject pt in physicsPoints)
            {
                if (pt == null) continue;
                CircleCollider2D ptCol = pt.GetComponent<CircleCollider2D>();
                if (ptCol != null)
                    Physics2D.IgnoreCollision(externalCollider, ptCol, ignore);
            }

            if (chainLinks != null)
            {
                foreach (GameObject link in chainLinks)
                {
                    if (link == null) continue;
                    CapsuleCollider2D linkCol = link.GetComponent<CapsuleCollider2D>();
                    if (linkCol != null)
                        Physics2D.IgnoreCollision(externalCollider, linkCol, ignore);
                }
            }
        }

        // ─── Chain Links ──────────────────────────────────────────────────────────    /// <summary>
        /// Creates a rigid capsule segment between each adjacent pair of physics points,
        /// grouped under SoftBody_ChainLinks. Each link is pinned by a hinge at each endpoint
        /// so the ring can bend without stretching individual links.
        /// </summary>
        private void SpawnChainLinks()
        {
            chainLinksContainer = new GameObject("SoftBody_ChainLinks");
            chainLinksContainer.transform.SetParent(transform);
            chainLinksContainer.transform.localPosition = Vector3.zero;
            chainLinksContainer.transform.localRotation = Quaternion.identity;
            // Counter-scale the container so chain link children operate in world space.
            // Without this, any non-unit lossyScale on the soft body inflates cap.size
            // (which is in local units) by the inherited scale a second time.
            Vector3 ls = transform.lossyScale;
            chainLinksContainer.transform.localScale = new Vector3(
                Mathf.Approximately(ls.x, 0f) ? 1f : 1f / ls.x,
                Mathf.Approximately(ls.y, 0f) ? 1f : 1f / ls.y,
                Mathf.Approximately(ls.z, 0f) ? 1f : 1f / ls.z);

            chainLinks = new GameObject[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                int next = (i + 1) % pointCount;
                chainLinks[i] = BuildChainLink(i, physicsPoints[i], physicsPoints[next]);
            }

            // Ignore collisions: link ↔ its endpoints and link ↔ adjacent links.
            // Adjacent capsules share a ring point and overlap there, so both prev and
            // next must be ignored to prevent them fighting each other at the shared pivot.
            for (int i = 0; i < pointCount; i++)
            {
                if (chainLinks[i] == null) continue;
                CapsuleCollider2D linkCol = chainLinks[i].GetComponent<CapsuleCollider2D>();
                if (linkCol == null) continue;

                int next = (i + 1) % pointCount;
                int prev = (i - 1 + pointCount) % pointCount;

                CircleCollider2D ptColI = physicsPoints[i].GetComponent<CircleCollider2D>();
                CircleCollider2D ptColNext = physicsPoints[next].GetComponent<CircleCollider2D>();
                if (ptColI != null) Physics2D.IgnoreCollision(linkCol, ptColI, true);
                if (ptColNext != null) Physics2D.IgnoreCollision(linkCol, ptColNext, true);

                if (chainLinks[prev] != null)
                {
                    CapsuleCollider2D prevCol = chainLinks[prev].GetComponent<CapsuleCollider2D>();
                    if (prevCol != null) Physics2D.IgnoreCollision(linkCol, prevCol, true);
                }

                // Next capsule shares ptB (this link's far end = next link's pivot) — ignore it too.
                if (chainLinks[next] != null)
                {
                    CapsuleCollider2D nextCol = chainLinks[next].GetComponent<CapsuleCollider2D>();
                    if (nextCol != null) Physics2D.IgnoreCollision(linkCol, nextCol, true);
                }
            }

            // Also ignore chain links against all ancestor colliders.
            var ancestorColliders = new List<Collider2D>();
            Transform cur = transform.parent;
            while (cur != null)
            {
                ancestorColliders.AddRange(cur.GetComponents<Collider2D>());
                cur = cur.parent;
            }

            if (ancestorColliders.Count > 0)
            {
                for (int i = 0; i < pointCount; i++)
                {
                    if (chainLinks[i] == null) continue;
                    CapsuleCollider2D linkCol2 = chainLinks[i].GetComponent<CapsuleCollider2D>();
                    if (linkCol2 == null) continue;
                    foreach (Collider2D ancestorCol in ancestorColliders)
                        Physics2D.IgnoreCollision(linkCol2, ancestorCol, true);
                }
            }

            // Chain links ignore the centre push collider so they don't fight its outward push.
            if (centrePushCollider && centrePointObject != null)
            {
                CircleCollider2D centreCol = centrePointObject.GetComponent<CircleCollider2D>();
                if (centreCol != null)
                {
                    for (int i = 0; i < pointCount; i++)
                    {
                        if (chainLinks[i] == null) continue;
                        CapsuleCollider2D linkCol3 = chainLinks[i].GetComponent<CapsuleCollider2D>();
                        if (linkCol3 != null)
                            Physics2D.IgnoreCollision(linkCol3, centreCol, true);
                    }
                }
            }

            // ── Cache chain link Rigidbody2D references for use by SetPhysicsSleep ──
            _chainLinkBodies = new Rigidbody2D[chainLinks.Length];
            for (int i = 0; i < chainLinks.Length; i++)
            {
                if (chainLinks[i] != null)
                    _chainLinkBodies[i] = chainLinks[i].GetComponent<Rigidbody2D>();
            }
        }

        private GameObject BuildChainLink(int index, GameObject ptA, GameObject ptB)
        {
            Vector3 worldA = ptA.transform.position;
            Vector3 worldB = ptB.transform.position;

            float worldLen   = Vector3.Distance(worldA, worldB);
            float worldScale = Mathf.Max(0.001f, Mathf.Abs(transform.lossyScale.x));

            // ── Thickness ──────────────────────────────────────────────────────────
            // chainLinkThickness is authored in local (unscaled) units.
            // Convert to world units and clamp to the soft-point diameter so links
            // never appear fatter than the ring points they connect.
            float pointWorldRadius  = pointRadius * worldScale;
            float maxThicknessWorld = pointWorldRadius * 2f;
            float thicknessWorld    = Mathf.Min(chainLinkThickness * worldScale, maxThicknessWorld);

            // ── Capsule length ─────────────────────────────────────────────────────
            // chainLinksContainer has its localScale set to the inverse of the soft
            // body's lossyScale, so chain link children live in world-scale-neutral
            // space. cap.size / cap.offset are therefore expressed directly in world units.
            float clampedLen = Mathf.Max(worldLen, thicknessWorld);

            float angle = Mathf.Atan2(worldB.y - worldA.y, worldB.x - worldA.x) * Mathf.Rad2Deg;

            // ── Pivot at ptA ───────────────────────────────────────────────────────
            // The Rigidbody origin sits at ptA (the pivot end), NOT the midpoint.
            // The capsule shape is offset forward by half its length so it spans ptA → ptB.
            // Local X+ points from ptA toward ptB because the rotation is set to `angle`.
            GameObject link = new GameObject($"ChainLink_{index}");
            link.transform.SetParent(chainLinksContainer.transform);
            link.transform.position = worldA;
            link.transform.rotation = Quaternion.Euler(0f, 0f, angle);
            link.layer = pointLayer;
            TrySetTag(link, chainLinkTag);

            Rigidbody2D rb = link.AddComponent<Rigidbody2D>();
            rb.bodyType      = RigidbodyType2D.Dynamic;
            rb.mass          = chainLinkMass;
            rb.linearDamping = chainLinkLinearDamping;
            rb.gravityScale  = EffectivePointGravityScale;
            rb.interpolation = pointInterpolation;
            rb.constraints   = RigidbodyConstraints2D.None;

            CapsuleCollider2D cap = link.AddComponent<CapsuleCollider2D>();
            cap.size      = new Vector2(clampedLen, thicknessWorld);
            cap.offset    = new Vector2(clampedLen * 0.5f, 0f);   // shift forward: shape spans ptA → ptB
            cap.direction = CapsuleDirection2D.Horizontal;
            if (chainLinkMaterial != null) cap.sharedMaterial = chainLinkMaterial;

            // Pin both ends to their ring points. Adjacent links share a point,
            // so the loop can bend without changing each link's anchor spacing.
            AttachChainHinge(link, ptA, Vector2.zero);
            // Use the actual point, not clampedLen: a short capsule may be longer
            // than the spacing between its ring points to accommodate its thickness.
            AttachChainHinge(link, ptB, link.transform.InverseTransformPoint(worldB));

            return link;
        }

        /// <summary>Pins a link-local anchor to the centre of a ring point.</summary>
        private static void AttachChainHinge(GameObject link, GameObject target, Vector2 localAnchor)
        {
            HingeJoint2D hinge = link.AddComponent<HingeJoint2D>();
            hinge.connectedBody = target.GetComponent<Rigidbody2D>();
            hinge.autoConfigureConnectedAnchor = false;
            hinge.anchor = localAnchor;
            hinge.connectedAnchor = Vector2.zero;
            hinge.enableCollision = false;
        }

        /// <summary>
        /// Re-establishes Physics2D.IgnoreCollision between chain links and their neighbours
        /// at play-mode start, since IgnoreCollision is runtime-only and does not persist.
        /// </summary>
        private void ReIgnoreChainLinkCollisions()
        {
            var ancestorColliders = new List<Collider2D>();
            Transform cur = transform.parent;
            while (cur != null)
            {
                ancestorColliders.AddRange(cur.GetComponents<Collider2D>());
                cur = cur.parent;
            }

            for (int i = 0; i < pointCount; i++)
            {
                if (chainLinks[i] == null) continue;
                CapsuleCollider2D linkCol = chainLinks[i].GetComponent<CapsuleCollider2D>();
                if (linkCol == null) continue;

                int next = (i + 1) % pointCount;
                int prev = (i - 1 + pointCount) % pointCount;

                CircleCollider2D ptColI = physicsPoints[i].GetComponent<CircleCollider2D>();
                CircleCollider2D ptColNext = physicsPoints[next].GetComponent<CircleCollider2D>();
                if (ptColI != null) Physics2D.IgnoreCollision(linkCol, ptColI, true);
                if (ptColNext != null) Physics2D.IgnoreCollision(linkCol, ptColNext, true);

                if (chainLinks[prev] != null)
                {
                    CapsuleCollider2D prevCol = chainLinks[prev].GetComponent<CapsuleCollider2D>();
                    if (prevCol != null) Physics2D.IgnoreCollision(linkCol, prevCol, true);
                }

                // Next capsule shares ptB (this link's far end = next link's pivot) — ignore it too.
                if (chainLinks[next] != null)
                {
                    CapsuleCollider2D nextCol = chainLinks[next].GetComponent<CapsuleCollider2D>();
                    if (nextCol != null) Physics2D.IgnoreCollision(linkCol, nextCol, true);
                }

                foreach (Collider2D ancestorCol in ancestorColliders)
                    Physics2D.IgnoreCollision(linkCol, ancestorCol, true);
            }
        }

        // ─── Runtime Settings Application ─────────────────────────────────────────

        /// <summary>
        /// Applies the current inspector settings to the live physics network at runtime
        /// without rebuilding the soft body from scratch. Covers spring frequency/damping,
        /// pressure, point mass/drag, physics materials, anchor body type, and component
        /// overrides. Point count cannot be changed at runtime — call Setup() for that.
        /// </summary>
        [ContextMenu("Apply Settings (Runtime)")]
        public void ApplySettings()
        {
            if (!isSetup)
            {
                Debug.LogWarning("[SpriteSoftBody2D] ApplySettings called but soft body is not set up yet.");
                return;
            }

            // ── Anchor body ─────────────────────────────────────────────────────
            ConfigureAnchorBody();

            // ── Component overrides (applied first so explicit point values below win) ─
            if (useComponentOverrides)
                ApplyComponentOverrides();

            // ── Ring point bodies ────────────────────────────────────────────────
            for (int i = 0; i < pointCount; i++)
            {
                if (pointBodies[i] == null) continue;
                pointBodies[i].mass = pointMass;
                pointBodies[i].linearDamping = pointLinearDamping;
                pointBodies[i].gravityScale = EffectivePointGravityScale;
                pointBodies[i].interpolation = pointInterpolation;
                pointBodies[i].collisionDetectionMode = pointCollisionDetection;

                CircleCollider2D col = physicsPoints[i].GetComponent<CircleCollider2D>();
                if (col != null && surfaceMaterial != null)
                    col.sharedMaterial = surfaceMaterial;

                physicsPoints[i].layer = pointLayer;
                TrySetTag(physicsPoints[i], ringPointTag);
            }
            // Uses the cached spring arrays built during ConnectSprings() so each type
            // gets the correct frequency multiplier: neighbour = frequency,
            // center = frequency * centerFrequencyScale, cross = frequency * crossFrequencyScale.
            // Rest-position springs (kinematic anchor connections) use restPositionFrequency.
            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null) continue;

                if (_neighbourSprings != null && _neighbourSprings[i] != null)
                    foreach (SpringJoint2D sj in _neighbourSprings[i])
                        if (sj != null) { sj.frequency = frequency; sj.dampingRatio = dampingRatio; }

                if (_centerSprings != null && _centerSprings[i] != null)
                    foreach (SpringJoint2D sj in _centerSprings[i])
                        if (sj != null) { sj.frequency = frequency * centerFrequencyScale; sj.dampingRatio = dampingRatio; }

                if (_crossSprings != null && _crossSprings[i] != null)
                    foreach (SpringJoint2D sj in _crossSprings[i])
                        if (sj != null) { sj.frequency = frequency * crossFrequencyScale; sj.dampingRatio = dampingRatio; }

                // Rest-position springs — identified by connected body being a rest anchor.
                foreach (SpringJoint2D sj in physicsPoints[i].GetComponents<SpringJoint2D>())
                {
                    bool isRestSpring = restPointBodies != null
                        && System.Array.Exists(restPointBodies, rb => rb != null && rb == sj.connectedBody);
                    if (isRestSpring)
                    {
                        sj.frequency = restPositionFrequency;
                        sj.dampingRatio = restPositionDampingRatio;
                    }
                }
            }

            // ── Leash joints (Max Stretch Multiplier) ───────────────────────────
            // Leash joints are DistanceJoint2D in maxDistanceOnly mode on ring points.
            // Chain link hinges live on separate GameObjects and are unaffected.
            if (!Mathf.Approximately(_appliedMaxStretchMultiplier, 0f) &&
                !Mathf.Approximately(_appliedMaxStretchMultiplier, maxStretchMultiplier))
            {
                float ratio = maxStretchMultiplier / _appliedMaxStretchMultiplier;
                for (int i = 0; i < pointCount; i++)
                {
                    if (physicsPoints[i] == null) continue;
                    foreach (DistanceJoint2D leash in physicsPoints[i].GetComponents<DistanceJoint2D>())
                        leash.distance *= ratio;
                }
                _appliedMaxStretchMultiplier = maxStretchMultiplier;
            }

            // ── Chain links ─────────────────────────────────────────────────────
            if (enableChainLinks && chainLinks != null)
            {
                for (int i = 0; i < pointCount; i++)
                {
                    if (chainLinks[i] == null) continue;
                    Rigidbody2D clRb = chainLinks[i].GetComponent<Rigidbody2D>();
                    if (clRb != null)
                    {
                        clRb.mass = chainLinkMass;
                        clRb.linearDamping = chainLinkLinearDamping;
                        clRb.gravityScale = EffectivePointGravityScale;
                    }

                    CapsuleCollider2D clCol = chainLinks[i].GetComponent<CapsuleCollider2D>();
                    if (clCol != null && chainLinkMaterial != null)
                        clCol.sharedMaterial = chainLinkMaterial;

                    chainLinks[i].layer = pointLayer;
                }
            }

            Debug.Log($"[SpriteSoftBody2D] '{name}' settings applied at runtime.");

            // Rebuild morph boundary state from current live positions so toggling
            // enableMorphBounds at runtime doesn't immediately flag all points out-of-bounds.
            if (enableMorphBounds && _localSpawnPositions != null)
                BuildMorphBoundaries();
        }

        // ─── Component Override Settings ──────────────────────────────────────────

        /// <summary>
        /// Batch-applies the includeLayers / excludeLayers overrides to every generated
        /// Rigidbody2D and Collider2D in the physics ring and chain links.
        /// Only called when <see cref="useComponentOverrides"/> is true.
        /// </summary>
        private void ApplyComponentOverrides()
        {
            if (physicsPoints == null) return;

            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null) continue;

                Rigidbody2D rb = pointBodies[i];
                if (rb != null)
                {
                    rb.includeLayers = rbIncludeLayers;
                    rb.excludeLayers = rbExcludeLayers;
                }

                CircleCollider2D col = physicsPoints[i].GetComponent<CircleCollider2D>();
                if (col != null)
                {
                    col.includeLayers = colIncludeLayers;
                    col.excludeLayers = colExcludeLayers;
                    col.forceSendLayers = colForceSendLayers;
                    col.forceReceiveLayers = colForceReceiveLayers;
                }
            }

            if (_latticePoints != null)
            {
                for (int i = 0; i < _latticePoints.Length; i++)
                {
                    if (_latticePoints[i] == null) continue;

                    Rigidbody2D lrb = _latticeBodies != null && i < _latticeBodies.Length ? _latticeBodies[i] : null;
                    if (lrb != null)
                    {
                        lrb.includeLayers = latticeRbIncludeLayers;
                        lrb.excludeLayers = latticeRbExcludeLayers;
                    }

                    CircleCollider2D lcol = _latticePoints[i].GetComponent<CircleCollider2D>();
                    if (lcol != null)
                    {
                        lcol.includeLayers      = latticeColIncludeLayers;
                        lcol.excludeLayers      = latticeColExcludeLayers;
                        lcol.forceSendLayers    = latticeColForceSendLayers;
                        lcol.forceReceiveLayers = latticeColForceReceiveLayers;
                    }
                }
            }

            if (enableChainLinks && chainLinks != null)
            {
                for (int i = 0; i < pointCount; i++)
                {
                    if (chainLinks[i] == null) continue;
                    CapsuleCollider2D cap = chainLinks[i].GetComponent<CapsuleCollider2D>();
                    if (cap != null)
                    {
                        cap.includeLayers = chainColIncludeLayers;
                        cap.excludeLayers = chainColExcludeLayers;
                        cap.forceSendLayers = chainColForceSendLayers;
                        cap.forceReceiveLayers = chainColForceReceiveLayers;
                    }
                }
            }
        }

        // ─── Springs ──────────────────────────────────────────────────────────────

        private void ConnectSprings()
        {
            // Initialise per-point spring caches so ApplySettings() knows which spring
            // uses which frequency multiplier without having to reconstruct the graph.
            _neighbourSprings = new List<SpringJoint2D>[pointCount];
            _centerSprings = new List<SpringJoint2D>[pointCount];
            _crossSprings = new List<SpringJoint2D>[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                _neighbourSprings[i] = new List<SpringJoint2D>();
                _centerSprings[i] = new List<SpringJoint2D>();
                _crossSprings[i] = new List<SpringJoint2D>();
            }

            if (useSpriteSilhouette)
            {
                ConnectSpringsSilhouette();
                return;
            }

            // ── Circular ring — uniform distances derived from bodyRadius ──────────
            float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            float spawnRadius = Mathf.Max(0.01f, bodyRadius - pointRadius);
            float spawnRadiusW = spawnRadius * worldScale;
            float neighbourDistW = 2f * spawnRadiusW * Mathf.Sin(Mathf.PI / pointCount);

            for (int i = 0; i < pointCount; i++)
            {
                int next = (i + 1) % pointCount;
                AddSpring(i, physicsPoints[i], physicsPoints[next], neighbourDistW, frequency, dampingRatio, SpringKind.Neighbour);
                AddLeash(physicsPoints[i], physicsPoints[next], neighbourDistW * maxStretchMultiplier);

                // Centre point replaces the static radial spring when enabled —
                // ring points spring to the floating centre body instead of the fixed anchor.
                // Rest-position springs also replace the radial spring (per existing logic).
                if (!useRestPositionSprings && !enableCentrePoint)
                {
                    AddSpring(i, physicsPoints[i], gameObject, spawnRadiusW, frequency, dampingRatio, SpringKind.Center);
                    AddLeash(physicsPoints[i], gameObject, spawnRadiusW * maxStretchMultiplier);
                }
            }

            if (useRestPositionSprings)
            {
                ConnectRestPositionSprings();
            }
            else if (!enableCentrePoint && enableCenterSprings)
            {
                for (int i = 0; i < pointCount; i++)
                    AddSpring(i, physicsPoints[i], gameObject, spawnRadiusW, frequency * centerFrequencyScale, dampingRatio, SpringKind.Center);
            }

            if (enableCentrePoint && centrePointObject != null)
                ConnectCentreToRing();

            if (crossConnectionStep >= 2)
            {
                int step = Mathf.Clamp(crossConnectionStep, 2, pointCount / 2);
                float crossDistW = 2f * spawnRadiusW * Mathf.Sin(step * Mathf.PI / pointCount);
                for (int i = 0; i < pointCount; i++)
                {
                    int crossIdx = (i + step) % pointCount;
                    if (crossIdx == i) continue;
                    AddSpring(i, physicsPoints[i], physicsPoints[crossIdx], crossDistW, frequency * crossFrequencyScale, dampingRatio, SpringKind.Cross);
                    AddLeash(physicsPoints[i], physicsPoints[crossIdx], crossDistW * maxStretchMultiplier);
                }
            }
        }

        /// <summary>
        /// Spring connections for silhouette mode. Rest distances are measured from the actual
        /// spawned world positions so the spring network conforms to the sprite's outline shape
        /// rather than assuming a uniform circular geometry.
        /// Cross-springs are filtered: any whose Euclidean rest distance is shorter than the
        /// average neighbour edge length is skipped. On a concave outline, two points that are
        /// N steps apart on the perimeter can be nearly touching in world space — those springs
        /// would have near-zero rest distances and crush the shape inward.
        /// </summary>
        private void ConnectSpringsSilhouette()
        {
            // First pass — neighbour springs and accumulate average edge length.
            float totalNeighbourDist = 0f;
            for (int i = 0; i < pointCount; i++)
            {
                int next = (i + 1) % pointCount;

                float neighbourDist = Vector2.Distance(
                    physicsPoints[i].transform.position,
                    physicsPoints[next].transform.position);

                AddSpring(i, physicsPoints[i], physicsPoints[next], neighbourDist, frequency, dampingRatio, SpringKind.Neighbour);
                AddLeash(physicsPoints[i], physicsPoints[next], neighbourDist * maxStretchMultiplier);

                // Centre point replaces the static radial spring when enabled —
                // ring points spring to the floating centre body instead of the fixed anchor.
                // Rest-position springs also replace the radial spring (per existing logic).
                if (!useRestPositionSprings && !enableCentrePoint)
                {
                    float centerDist = Vector2.Distance(
                        physicsPoints[i].transform.position,
                        transform.position);

                    AddSpring(i, physicsPoints[i], gameObject, centerDist, frequency, dampingRatio, SpringKind.Center);
                    AddLeash(physicsPoints[i], gameObject, centerDist * maxStretchMultiplier);
                }

                totalNeighbourDist += neighbourDist;
            }

            if (useRestPositionSprings)
            {
                ConnectRestPositionSprings();
            }
            else if (!enableCentrePoint && enableCenterSprings)
            {
                for (int i = 0; i < pointCount; i++)
                {
                    float centerDist = Vector2.Distance(
                        physicsPoints[i].transform.position,
                        transform.position);
                    AddSpring(i, physicsPoints[i], gameObject, centerDist, frequency * centerFrequencyScale, dampingRatio, SpringKind.Center);
                }
            }

            if (enableCentrePoint && centrePointObject != null)
                ConnectCentreToRing();

            // Cross-springs — only add where the Euclidean distance is at least as large as
            // the average neighbour edge. Shorter than that means the two points are across a
            // concavity and the spring would collapse the shape rather than resist squishing.
            if (crossConnectionStep >= 2)
            {
                float avgEdgeLen = totalNeighbourDist / pointCount;
                int step = Mathf.Clamp(crossConnectionStep, 2, pointCount / 2);

                for (int i = 0; i < pointCount; i++)
                {
                    int crossIdx = (i + step) % pointCount;
                    if (crossIdx == i) continue;

                    float crossDist = Vector2.Distance(
                        physicsPoints[i].transform.position,
                        physicsPoints[crossIdx].transform.position);

                    // Skip degenerate concave-crossing springs.
                    if (crossDist < avgEdgeLen) continue;

                    AddSpring(i, physicsPoints[i], physicsPoints[crossIdx], crossDist, frequency * crossFrequencyScale, dampingRatio, SpringKind.Cross);
                    AddLeash(physicsPoints[i], physicsPoints[crossIdx], crossDist * maxStretchMultiplier);
                }
            }
        }

        // ─── Centre Point ─────────────────────────────────────────────────────────

        /// <summary>
        /// Spawns a free-moving Rigidbody2D at the body's centre and pins it to the anchor
        /// via one damped spring. Ring points connect to it via ConnectCentreToRing().
        /// Because the centre body has its own Rigidbody2D, any force from ring points
        /// pressing on the optional push collider goes to the centre — NOT to the character.
        /// </summary>
        private void SpawnCentrePoint()
        {
            centrePointObject = new GameObject("SoftBody_Centre");
            centrePointObject.transform.SetParent(transform);

            // Place the centre body at the physics shape's centroid in pivot-relative local space.
            // _outlineCentroid holds the centroid of GetPhysicsShape in pivot-relative units.
            // For circular mode _outlineCentroid is (0,0), so this is a no-op.
            centrePointObject.transform.localPosition = new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f);
            centrePointObject.layer = gameObject.layer;

            centreBody = centrePointObject.AddComponent<Rigidbody2D>();
            centreBody.mass = centrePointMass;
            centreBody.linearDamping = pointLinearDamping;
            centreBody.gravityScale = 0f;          // centre floats — no gravity drag
            centreBody.interpolation = pointInterpolation;
            centreBody.constraints   = RigidbodyConstraints2D.FreezeRotation;

            // One spring from the centre body to the anchor so the centre drifts with inertia
            // when the character accelerates — that lag is what produces organic squash/stretch.
            SpringJoint2D anchorSpring = centrePointObject.AddComponent<SpringJoint2D>();
            anchorSpring.connectedBody = _anchorBody;
            anchorSpring.autoConfigureDistance = false;
            anchorSpring.distance = 0f;
            anchorSpring.frequency = frequency * centreSpringFrequencyScale;
            anchorSpring.dampingRatio = centreSpringDampingRatio;
            anchorSpring.enableCollision = false;

            // Optional push collider: a CircleCollider2D that physically stops ring points
            // from collapsing through the centre. Forces go to the centre's Rigidbody2D, not
            // the character's — making this a zero-penalty internal shape constraint.
            if (centrePushCollider)
            {
                CircleCollider2D centreCol = centrePointObject.AddComponent<CircleCollider2D>();
                centreCol.radius = centreColliderRadius;
                if (surfaceMaterial != null) centreCol.sharedMaterial = surfaceMaterial;
            }
        }

        /// <summary>
        /// Adds a spring + stretch leash from every ring point to the centre body.
        /// Rest distance is measured from each point's actual spawn position to the centre —
        /// works correctly for both circular and silhouette ring layouts.
        /// </summary>
        private void ConnectCentreToRing()
        {
            if (centreBody == null) return;

            float centreFreq = frequency * centreSpringFrequencyScale;
            Vector2 centreWorldPos = centrePointObject.transform.position;

            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null) continue;

                float dist = Vector2.Distance(physicsPoints[i].transform.position, centreWorldPos);
                dist = Mathf.Max(dist, 0.01f);

                SpringJoint2D spoke = physicsPoints[i].AddComponent<SpringJoint2D>();
                spoke.connectedBody = centreBody;
                spoke.autoConfigureDistance = false;
                spoke.distance = dist;
                spoke.frequency = centreFreq;
                spoke.dampingRatio = centreSpringDampingRatio;
                spoke.enableCollision = false;   // physical contact handled by push collider

                DistanceJoint2D guard = physicsPoints[i].AddComponent<DistanceJoint2D>();
                guard.connectedBody = centreBody;
                guard.autoConfigureDistance = false;
                guard.distance = dist * centreMaxStretchMultiplier;
                guard.maxDistanceOnly = true;
                guard.enableCollision = false;
            }
        }

        // ─── Auto-Repair ──────────────────────────────────────────────────────────

        /// <summary>
        /// Called each FixedUpdate when enableAutoRepair is on.
        /// Triggers RecoverShape() if any ring point escapes the gizmo boundary circle
        /// OR if the polygon area collapses / explodes beyond the configured thresholds.
        /// A cooldown prevents oscillating back-to-back repairs.
        /// </summary>
        private void MonitorRepair()
        {
            if (!isSetup || physicsPoints == null || pointBodies == null) return;
            if (Time.time - _lastRepairTime < repairCooldown) return;

            float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            float escapeRadius = repairEscapeMultiplier * bodyRadius * worldScale;
            float escapeRadiusSq = escapeRadius * escapeRadius;
            // For silhouette bodies the ring is centred at _outlineCentroid, not the pivot.
            // SpawnLocalToWorld(Vector2.zero) = transform.TransformPoint(_outlineCentroid),
            // which equals transform.position for circular mode where _outlineCentroid is zero.
            Vector2 centre = SpawnLocalToWorld(Vector2.zero);
            bool needsRepair = false;

            // Check 1 — escape boundary: any ring point has left the gizmo circle.
            for (int i = 0; i < pointCount; i++)
            {
                if (pointBodies[i] == null || physicsPoints[i] == null) { needsRepair = true; break; }
                if (((Vector2)pointBodies[i].position - centre).sqrMagnitude > escapeRadiusSq)
                {
                    needsRepair = true;
                    break;
                }
            }

            // Check 3 — joint integrity: missing springs indicate joints were broken.
            if (!needsRepair) needsRepair = HasBrokenJoints();

            // Check 2 — area threshold: body has expanded or collapsed beyond safe range.
            if (!needsRepair && restArea > 0.0001f)
            {
                float currentArea = ComputeArea();
                if (currentArea > restArea * repairExpansionThreshold) needsRepair = true;
                else if (currentArea < restArea * repairCollapseThreshold) needsRepair = true;
            }

            if (needsRepair)
            {
                RepairJointIntegrity();
                RecoverShape();
                _lastRepairTime = Time.time;
                Debug.Log($"[SpriteSoftBody2D] '{name}': Auto-repair triggered at t={Time.time:F2}s.");
            }
        }

        /// <summary>
        /// Returns true if any ring point is missing a neighbour SpringJoint2D that it should have.
        /// Unity destroys a joint component when its breakForce/breakTorque is exceeded, so a missing
        /// component is the reliable signal that the spring network has been compromised.
        /// </summary>
        private bool HasBrokenJoints()
        {
            if (_neighbourSprings == null || physicsPoints == null) return false;
            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null) continue;
                if (_neighbourSprings[i] == null || _neighbourSprings[i].Count == 0) continue;

                // If any cached spring reference has become null, Unity destroyed the component.
                foreach (SpringJoint2D sj in _neighbourSprings[i])
                {
                    if (sj == null) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Scans all cached spring lists and removes null entries (destroyed joints).
        /// If destroyed neighbour springs are found, rebuilds the full spring network via
        /// ConnectSprings() so the body can recover coherently rather than partially.
        /// Called unconditionally on the first FixedUpdate after a sleep→wake transition,
        /// and also by MonitorRepair() when HasBrokenJoints() returns true.
        /// </summary>
        private void RepairJointIntegrity()
        {
            if (!isSetup || physicsPoints == null || _neighbourSprings == null) return;

            bool rebuildNeeded = false;

            for (int i = 0; i < pointCount; i++)
            {
                if (_neighbourSprings[i] == null) continue;

                // Prune nulls — Unity nulls out destroyed joint components.
                _neighbourSprings[i].RemoveAll(sj => sj == null);
                if (_neighbourSprings[i].Count == 0) rebuildNeeded = true;
            }

            if (_centerSprings != null)
                for (int i = 0; i < pointCount; i++)
                    if (_centerSprings[i] != null) _centerSprings[i].RemoveAll(sj => sj == null);

            if (_crossSprings != null)
                for (int i = 0; i < pointCount; i++)
                    if (_crossSprings[i] != null) _crossSprings[i].RemoveAll(sj => sj == null);

            if (!rebuildNeeded) return;

            // Full spring rebuild: strip all remaining joints first, then reconnect.
            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null) continue;
                foreach (SpringJoint2D sj in physicsPoints[i].GetComponents<SpringJoint2D>())
                    Destroy(sj);
                foreach (DistanceJoint2D dj in physicsPoints[i].GetComponents<DistanceJoint2D>())
                    Destroy(dj);
            }

            ConnectSprings();
            Debug.Log($"[SpriteSoftBody2D] '{name}': Joint integrity repair — spring network rebuilt.");
        }

        /// <summary>
        /// Adds a SpringJoint2D with an explicit rest distance so it never drifts from its
        /// initial length regardless of solver iterations or frame-rate variance.
        /// </summary>
        private void AddSpring(GameObject from, GameObject to, float restDistance, float freq, float damp)
        {
            SpringJoint2D joint = from.AddComponent<SpringJoint2D>();
            joint.connectedBody = to.GetComponent<Rigidbody2D>();
            joint.autoConfigureDistance = false;
            joint.distance = restDistance;
            joint.frequency = freq;
            joint.dampingRatio = damp;
            joint.enableCollision = false;
        }

        private enum SpringKind { Neighbour, Center, Cross }

        /// <summary>
        /// Tagged AddSpring — records the created SpringJoint2D into the appropriate per-point
        /// cache so ApplySettings() can later update each spring type with the correct frequency
        /// multiplier without having to reconstruct the graph topology.
        /// </summary>
        private void AddSpring(int fromIndex, GameObject from, GameObject to,
                               float restDistance, float freq, float damp, SpringKind kind)
        {
            SpringJoint2D joint = from.AddComponent<SpringJoint2D>();
            joint.connectedBody = to.GetComponent<Rigidbody2D>();
            joint.autoConfigureDistance = false;
            joint.distance = restDistance;
            joint.frequency = freq;
            joint.dampingRatio = damp;
            joint.enableCollision = false;

            if (fromIndex >= 0 && fromIndex < pointCount)
            {
                switch (kind)
                {
                    case SpringKind.Neighbour: _neighbourSprings[fromIndex].Add(joint); break;
                    case SpringKind.Center: _centerSprings[fromIndex].Add(joint); break;
                    case SpringKind.Cross: _crossSprings[fromIndex].Add(joint); break;
                }
            }
        }

        /// <summary>
        /// Adds a DistanceJoint2D in maxDistanceOnly mode — completely passive until the
        /// connected bodies exceed maxDist, then acts as a hard inextensible leash.
        /// enableCollision is intentionally true so the leash participates in contact resolution
        /// and does not allow ring points to tunnel through external colliders on hard impacts.
        /// </summary>
        private void AddLeash(GameObject from, GameObject to, float maxDist)
        {
            DistanceJoint2D leash = from.AddComponent<DistanceJoint2D>();
            leash.connectedBody = to.GetComponent<Rigidbody2D>();
            leash.autoConfigureDistance = false;
            leash.distance = maxDist;
            leash.maxDistanceOnly = true;
            leash.enableCollision = true;
        }

        // ─── Ripple Propagation ───────────────────────────────────────────────────

        private float[] _prevLatticeSpeeds; // parallel to _latticeBodies, for ripple detection

        private void InitRippleState()
        {
            _activeRipples = new List<RippleWave>(rippleMaxConcurrent);
            _prevPointSpeeds = new float[pointCount];
            _prevLatticeSpeeds = null; // populated lazily in DetectRippleTriggers when lattice exists
        }

        /// <summary>
        /// Checks every ring point for a sudden speed increase each FixedUpdate.
        /// When a point gains more than <see cref="rippleVelocityThreshold"/> units/s in a single
        /// step, it registers as a collision and spawns a new <see cref="RippleWave"/> from that index.
        /// </summary>
        private void DetectRippleTriggers()
        {
            if (pointBodies == null || _prevPointSpeeds == null) return;

            for (int i = 0; i < pointCount; i++)
            {
                if (pointBodies[i] == null) continue;

                float speed = pointBodies[i].linearVelocity.magnitude;
                float delta = speed - _prevPointSpeeds[i];
                _prevPointSpeeds[i] = speed;

                if (delta >= rippleVelocityThreshold)
                {
                    float normStrength = Mathf.Clamp01(delta / (rippleVelocityThreshold * 3f));
                    SpawnRipple(i, pointBodies[i].position, normStrength);
                }
            }

            // Also detect from lattice bodies — a hard lattice hit should ripple the whole body.
            if (!enableInteriorLattice || _latticeBodies == null) return;
            if (_prevLatticeSpeeds == null || _prevLatticeSpeeds.Length != _latticeBodies.Length)
                _prevLatticeSpeeds = new float[_latticeBodies.Length];

            for (int i = 0; i < _latticeBodies.Length; i++)
            {
                if (_latticeBodies[i] == null) continue;
                if (_latticePointFrozen != null && i < _latticePointFrozen.Length && _latticePointFrozen[i]) continue;

                float speed = _latticeBodies[i].linearVelocity.magnitude;
                float delta = speed - _prevLatticeSpeeds[i];
                _prevLatticeSpeeds[i] = speed;

                if (delta >= rippleVelocityThreshold)
                {
                    float normStrength = Mathf.Clamp01(delta / (rippleVelocityThreshold * 3f));
                    SpawnRipple(-1, _latticeBodies[i].position, normStrength);
                }
            }
        }

        /// <summary>
        /// Iterates all active <see cref="RippleWave"/>s and applies a travelling sine-pulse
        /// radial force to ring points as the wavefront passes through them.
        /// Expired waves (fully faded or fully propagated) are removed.
        /// </summary>
        private void ApplyRipples()
        {
            if (_activeRipples == null || _activeRipples.Count == 0) return;

            float now = Time.fixedTime;
            float halfRing = pointCount * 0.5f;

            for (int r = _activeRipples.Count - 1; r >= 0; r--)
            {
                RippleWave wave = _activeRipples[r];
                float elapsed = now - wave.StartTime;
                float timeFade = Mathf.Exp(-elapsed * rippleTimeFade);

                // Expire when the wave has died out or fully travelled to the far side.
                float waveFront = elapsed * ripplePropagationSpeed;
                if (timeFade < 0.005f || waveFront > halfRing + rippleWaveWidth)
                {
                    _activeRipples.RemoveAt(r);
                    continue;
                }

                // ── Outer ring (ring-index distance) ──────────────────────────────
                for (int j = 0; j < pointCount; j++)
                {
                    if (pointBodies[j] == null) continue;

                    int diff = Mathf.Abs(j - wave.OriginIndex);
                    float ringDist = wave.OriginIndex >= 0
                        ? Mathf.Min(diff, pointCount - diff)
                        : (pointBodies[j].position - wave.OriginWorld).magnitude * ripplePropagationSpeed;

                    float phase = waveFront - ringDist;
                    if (phase <= 0f || phase >= rippleWaveWidth) continue;

                    float sineVal = Mathf.Sin(Mathf.PI * phase / rippleWaveWidth);
                    float spatialDecay = Mathf.Exp(-ringDist * rippleSpatialDecay);
                    float forceMag = rippleForce * wave.Strength * sineVal * spatialDecay * timeFade;

                    Vector2 outDir = pointBodies[j].position - (Vector2)transform.position;
                    if (outDir.sqrMagnitude < 0.0001f) outDir = Vector2.up;
                    else outDir.Normalize();

                    pointBodies[j].AddForce(outDir * forceMag);
                }

                // ── Lattice bodies (world-space distance falloff) ─────────────────
                if (!enableInteriorLattice || _latticeBodies == null) continue;
                for (int j = 0; j < _latticeBodies.Length; j++)
                {
                    if (_latticeBodies[j] == null) continue;
                    if (_latticePointFrozen != null && j < _latticePointFrozen.Length && _latticePointFrozen[j]) continue;

                    // Use world distance from the ripple origin, converted to a ring-equivalent distance.
                    float worldDist = (_latticeBodies[j].position - wave.OriginWorld).magnitude;
                    float ringEquiv = worldDist * ripplePropagationSpeed;

                    float phase = waveFront - ringEquiv;
                    if (phase <= 0f || phase >= rippleWaveWidth) continue;

                    float sineVal = Mathf.Sin(Mathf.PI * phase / rippleWaveWidth);
                    float spatialDecay = Mathf.Exp(-ringEquiv * rippleSpatialDecay);
                    float forceMag = rippleForce * wave.Strength * sineVal * spatialDecay * timeFade;

                    Vector2 outDir = _latticeBodies[j].position - (Vector2)transform.position;
                    if (outDir.sqrMagnitude < 0.0001f) outDir = Vector2.up;
                    else outDir.Normalize();

                    _latticeBodies[j].AddForce(outDir * forceMag);
                }
            }
        }

        private void SpawnRipple(int originIndex, Vector2 originWorld, float normStrength)
        {
            if (_activeRipples.Count >= rippleMaxConcurrent)
                _activeRipples.RemoveAt(0);

            _activeRipples.Add(new RippleWave
            {
                OriginIndex = originIndex,
                OriginWorld = originWorld,
                StartTime = Time.fixedTime,
                Strength = normStrength,
            });
        }

        /// <summary>
        /// Manually triggers a ripple wave from the ring point closest to <paramref name="worldPos"/>
        /// with the given normalised <paramref name="strength"/> (0–1). Call this from gameplay events
        /// such as taking damage, landing after a jump, or receiving a projectile impact.
        /// Has no effect when <see cref="enableRipple"/> is false or the body is not yet set up.
        /// </summary>
        public void TriggerRippleAt(Vector2 worldPos, float strength = 1f)
        {
            if (!isSetup || !enableRipple || physicsPoints == null) return;

            int nearest = 0;
            float nearD2 = float.MaxValue;
            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null) continue;
                float d2 = ((Vector2)physicsPoints[i].transform.position - worldPos).sqrMagnitude;
                if (d2 < nearD2) { nearD2 = d2; nearest = i; }
            }
            SpawnRipple(nearest, (Vector2)physicsPoints[nearest].transform.position, Mathf.Clamp01(strength));
        }

        /// <summary>
        /// Manually triggers a ripple wave from ring point <paramref name="pointIndex"/>
        /// with the given normalised <paramref name="strength"/> (0–1).
        /// Has no effect when <see cref="enableRipple"/> is false or the body is not yet set up.
        /// </summary>
        public void TriggerRippleAtPoint(int pointIndex, float strength = 1f)
        {
            if (!isSetup || !enableRipple || physicsPoints == null) return;
            if (pointIndex < 0 || pointIndex >= pointCount) return;
            SpawnRipple(pointIndex, (Vector2)physicsPoints[pointIndex].transform.position, Mathf.Clamp01(strength));
        }

        // ─── Pressure ─────────────────────────────────────────────────────────────

        private void ApplyPressure()
        {
            if (!isSetup || physicsPoints == null || pointBodies == null) return;

            float area = ComputeArea();
            if (area < 0f) return; // a null point was hit inside ComputeArea — skip this tick

            float pressure = pressureStrength * (restArea - area) / Mathf.Max(restArea, 0.0001f);

            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null || pointBodies[i] == null) continue;
                int next = (i + 1) % pointCount;
                if (physicsPoints[next] == null || pointBodies[next] == null) continue;

                Vector2 a = physicsPoints[i].transform.position;
                Vector2 b = physicsPoints[next].transform.position;
                Vector2 edge = b - a;
                Vector2 normal = new Vector2(-edge.y, edge.x).normalized;
                float edgeLen = edge.magnitude;

                Vector2 force = normal * pressure * edgeLen * (1f - pressureDamping);
                pointBodies[i].AddForce(force);
                pointBodies[next].AddForce(force);
            }
        }

        /// <summary>
        /// Applies velocity-squared drag to every ring point each FixedUpdate.
        /// Unlike linear Rigidbody2D damping, this scales with speed so it barely
        /// affects slow wobble but strongly kills fast oscillation — giving the
        /// 'thud and stop' quality of flesh rather than endless jelly ringing.
        /// </summary>
        private void ApplyViscousDamping()
        {
            if (pointBodies == null) return;
            for (int i = 0; i < pointCount; i++)
            {
                if (pointBodies[i] == null) continue;
                Vector2 velocity = pointBodies[i].linearVelocity;
                float speed = velocity.magnitude;
                if (speed > 0f)
                    pointBodies[i].AddForce(-velocity * (viscousDamping * speed));
            }

            // Extend to lattice bodies (skip frozen kinematic nodes).
            if (!enableInteriorLattice || _latticeBodies == null) return;
            for (int i = 0; i < _latticeBodies.Length; i++)
            {
                if (_latticeBodies[i] == null) continue;
                if (_latticePointFrozen != null && i < _latticePointFrozen.Length && _latticePointFrozen[i]) continue;
                Vector2 velocity = _latticeBodies[i].linearVelocity;
                float speed = velocity.magnitude;
                if (speed > 0f)
                    _latticeBodies[i].AddForce(-velocity * (viscousDamping * speed));
            }
        }

        /// <summary>
        /// Measures each neighbour, center, and cross spring's current length versus its
        /// rest distance. If the deviation exceeds hardeningThreshold, an extra force is
        /// applied to each connected ring point along the spring axis, scaling as the square
        /// of the excess stretch. This nonlinear stiffness is the defining property of
        /// biological tissue — soft under gentle deformation, very firm under large deformation.
        /// </summary>
        private void ApplyStiffnessHardening()
        {
            if (pointBodies == null) return;

            ApplyHardeningToCache(_neighbourSprings);
            ApplyHardeningToCache(_centerSprings);
            ApplyHardeningToCache(_crossSprings);

            // Extend to lattice spring cache (skip frozen kinematic nodes as sources).
            if (!enableInteriorLattice || _latticeSprings == null) return;
            for (int i = 0; i < _latticeSprings.Length; i++)
            {
                if (_latticeSprings[i] == null) continue;
                if (_latticeBodies[i] == null) continue;
                if (_latticePointFrozen != null && i < _latticePointFrozen.Length && _latticePointFrozen[i]) continue;

                foreach (SpringJoint2D sj in _latticeSprings[i])
                {
                    if (sj == null || sj.connectedBody == null) continue;

                    Vector2 fromPos = sj.transform.position;
                    Vector2 toPos = sj.connectedBody.position;
                    Vector2 delta = toPos - fromPos;
                    float currentLen = delta.magnitude;
                    if (currentLen < 0.0001f) continue;

                    float restLen = sj.distance;
                    float stretch = currentLen - restLen;
                    float threshold = restLen * hardeningThreshold;
                    float excess = Mathf.Abs(stretch) - threshold;
                    if (excess <= 0f) continue;

                    Vector2 axis = delta / currentLen;
                    float forceMag = stiffnessHardening * excess * excess;
                    Vector2 force = axis * (stretch > 0f ? forceMag : -forceMag);

                    _latticeBodies[i].AddForce(force);
                    if (sj.connectedBody.bodyType == RigidbodyType2D.Dynamic)
                        sj.connectedBody.AddForce(-force);
                }
            }
        }

        private void ApplyHardeningToCache(List<SpringJoint2D>[] cache)
        {
            if (cache == null) return;
            for (int i = 0; i < pointCount; i++)
            {
                if (cache[i] == null || pointBodies[i] == null) continue;

                foreach (SpringJoint2D sj in cache[i])
                {
                    if (sj == null || sj.connectedBody == null) continue;

                    Vector2 fromPos = sj.transform.position;
                    Vector2 toPos = sj.connectedBody.position;
                    Vector2 delta = toPos - fromPos;
                    float currentLen = delta.magnitude;

                    if (currentLen < 0.0001f) continue;

                    float restLen = sj.distance;
                    float stretch = currentLen - restLen;
                    float threshold = restLen * hardeningThreshold;
                    float excess = Mathf.Abs(stretch) - threshold;

                    if (excess <= 0f) continue;

                    Vector2 axis = delta / currentLen;
                    float forceMag = stiffnessHardening * excess * excess;
                    Vector2 force = axis * (stretch > 0f ? forceMag : -forceMag);

                    pointBodies[i].AddForce(force);
                    if (sj.connectedBody.gameObject != gameObject)
                        sj.connectedBody.AddForce(-force);
                }
            }
        }

        private float ComputeArea()
        {
            float area = 0f;
            for (int i = 0; i < pointCount; i++)
            {
                // Return a sentinel that ApplyPressure uses to skip the tick safely.
                if (physicsPoints[i] == null) return -1f;
                int next = (i + 1) % pointCount;
                if (physicsPoints[next] == null) return -1f;
                Vector2 a = physicsPoints[i].transform.position;
                Vector2 b = physicsPoints[next].transform.position;
                area += a.x * b.y - b.x * a.y;
            }
            return Mathf.Abs(area) * 0.5f;
        }

        // ─── Mesh Child ───────────────────────────────────────────────────────────

        private void BuildMeshChild()
        {
            var sr = GetComponent<SpriteRenderer>();
            if (sr == null || sr.sprite == null)
            {
                Debug.LogWarning($"[SpriteSoftBody2D] '{name}': No SpriteRenderer or Sprite found — mesh child not created.");
                return;
            }
            if (_localSpawnPositions == null || _localSpawnPositions.Length < 3)
            {
                Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Ring positions not ready — ensure SpawnPhysicsPoints ran first.");
                return;
            }

            Sprite sprite = sr.sprite;

            // ── Why ring-point vertices + ear-clipping ───────────────────────────
            // Two prior approaches both had problems:
            //
            //  sprite.vertices + sprite.triangles:
            //    Correct shape, but sprite mesh vertices don't coincide with physics ring
            //    points. With mappingSharpness ≥ 4, each sprite vertex is dominated by
            //    whichever ring point is accidentally nearest. Adjacent sprite vertices can
            //    track non-adjacent ring points that move independently → diagonal slash
            //    artefacts as triangles shear apart during deformation.
            //
            //  Hub-and-spoke (centre + N ring points, N fan triangles):
            //    Perfect deformation (ring vertices sit exactly on physics points → distance
            //    = ε → near-infinite weight → exclusive tracking). But creates invalid
            //    triangles for non-convex outlines, leaving visible gaps in the mesh.
            //
            // Solution — ring vertices + ear-clipping:
            //    Use _localSpawnPositions as the ONLY mesh vertices (N points). Each vertex
            //    sits exactly at a physics ring point → deformation is perfect (identical to
            //    SoftBody2D). Use ear-clipping to triangulate the outline polygon, which
            //    handles convex AND concave shapes without gaps. Triangle interiors deform by
            //    linearly interpolating between their 3 ring vertices — smooth and correct.

            // ── UV lookup setup ──────────────────────────────────────────────────
            // Ring point positions are centroid-relative (_localSpawnPositions).
            // sprite.vertices are pivot-relative. We convert ring positions back to pivot-
            // relative space by adding outlineCentroid, then blend the 3 nearest sprite UVs.
            Vector2[] spriteVerts = sprite.vertices;
            Vector2[] spriteUVs = sprite.uv;

            // _localSpawnPositions are now in pivot-relative space (no centroid subtraction).
            // outlineCentroid = centroid of the physics shape, stored for callers that need it.
            Vector2 outlineCentroid = Vector2.zero;
            if (useSpriteSilhouette && sprite.GetPhysicsOutlineCount() > 0)
            {
                Vector2[] outline = SampleSpriteOutline(sprite, pointCount);
                foreach (var p in outline) outlineCentroid += p;
                outlineCentroid /= outline.Length;
            }
            _outlineCentroid = outlineCentroid;

            const int kNeighbours = 3;
            Vector2 RingPosToUV(Vector2 pivotPos)
            {
                // _localSpawnPositions are already pivot-relative — use directly.
                Vector2 pivotRelPos = pivotPos;

                float[] nearDists = new float[kNeighbours];
                int[] nearIdxs = new int[kNeighbours];
                for (int k = 0; k < kNeighbours; k++) { nearDists[k] = float.MaxValue; nearIdxs[k] = 0; }

                for (int j = 0; j < spriteVerts.Length; j++)
                {
                    float d = (spriteVerts[j] - pivotRelPos).sqrMagnitude;
                    for (int k = 0; k < kNeighbours; k++)
                    {
                        if (d < nearDists[k])
                        {
                            for (int m = kNeighbours - 1; m > k; m--)
                            { nearDists[m] = nearDists[m - 1]; nearIdxs[m] = nearIdxs[m - 1]; }
                            nearDists[k] = d; nearIdxs[k] = j;
                            break;
                        }
                    }
                }

                Vector2 uvResult = Vector2.zero;
                float totalW = 0f;
                for (int k = 0; k < kNeighbours; k++)
                {
                    float w = 1f / (nearDists[k] + 1e-6f);
                    uvResult += spriteUVs[nearIdxs[k]] * w;
                    totalW += w;
                }
                return totalW > 0f ? uvResult / totalW : spriteUVs[0];
            }

            // ── Build vertices and triangulate ───────────────────────────────────
            // When the interior lattice is enabled we build the mesh from physics handles
            // directly — puppet-bone style. Vertices are:
            //   0..pointCount-1            → outer ring (_localSpawnPositions, centroid-relative)
            //   pointCount..pointCount+L-1 → lattice rings (same formula as SetupLattice)
            // All are triangulated via Bowyer-Watson Delaunay, outside triangles are discarded,
            // and UVs are looked up via exact barycentric interpolation inside the sprite's own
            // mesh — which guarantees correct atlas UVs for every interior point.
            //
            // When the lattice is off we keep the cheaper ring-only ear-clip mesh (N vertices
            // exactly on physics ring points → perfect per-point tracking at zero offset).
            if (enableInteriorLattice)
            {
                if (latticeArrangement == LatticeArrangement.UniformGrid ||
                    latticeArrangement == LatticeArrangement.SkinnedMeshVertices)
                {
                    // ── Uniform Grid path ─────────────────────────────────────────
                    // BuildInteriorGridMesh generates the mesh using the same grid positions
                    // that SetupLattice (grid mode) spawns physics points at, guaranteeing
                    // the 1:1 vertex→handle mapping required by BuildLatticeVertexMap.
                    // It accepts a pivot-relative UV lookup function matching PivotPosToUV below.
                    ushort[] stri = sprite.triangles;
                    Vector2 PivotPosToUVGrid(Vector2 centroidPos)
                    {
                        Vector2 pivotPos = centroidPos + outlineCentroid;
                        for (int t = 0; t < stri.Length; t += 3)
                        {
                            Vector2 ta = spriteVerts[stri[t]];
                            Vector2 tb = spriteVerts[stri[t + 1]];
                            Vector2 tc = spriteVerts[stri[t + 2]];
                            float denom = (tb.y - tc.y) * (ta.x - tc.x) + (tc.x - tb.x) * (ta.y - tc.y);
                            if (Mathf.Abs(denom) < 1e-8f) continue;
                            float u = ((tb.y - tc.y) * (pivotPos.x - tc.x) + (tc.x - tb.x) * (pivotPos.y - tc.y)) / denom;
                            float v = ((tc.y - ta.y) * (pivotPos.x - tc.x) + (ta.x - tc.x) * (pivotPos.y - tc.y)) / denom;
                            float w = 1f - u - v;
                            if (u >= -0.001f && v >= -0.001f && w >= -0.001f)
                                return spriteUVs[stri[t]] * u + spriteUVs[stri[t + 1]] * v + spriteUVs[stri[t + 2]] * w;
                        }
                        // Fallback: IDW from nearest 3 sprite vertices
                        float d0 = float.MaxValue, d1 = float.MaxValue, d2 = float.MaxValue;
                        int i0 = 0, i1 = 1, i2 = 2;
                        for (int j = 0; j < spriteVerts.Length; j++)
                        {
                            float d = (spriteVerts[j] - pivotPos).sqrMagnitude;
                            if (d < d0) { d2 = d1; i2 = i1; d1 = d0; i1 = i0; d0 = d; i0 = j; }
                            else if (d < d1) { d2 = d1; i2 = i1; d1 = d; i1 = j; }
                            else if (d < d2) { d2 = d; i2 = j; }
                        }
                        float w0 = 1f / (d0 + 1e-6f), w1 = 1f / (d1 + 1e-6f), w2 = 1f / (d2 + 1e-6f);
                        float tw = w0 + w1 + w2;
                        return (spriteUVs[i0] * w0 + spriteUVs[i1] * w1 + spriteUVs[i2] * w2) / tw;
                    }
                    BuildInteriorGridMesh(outlineCentroid, spriteVerts, spriteUVs, PivotPosToUVGrid);
                }
                else
                {
                    // ── Radial path (concentric rings) ────────────────────────────
                    // Collect all handle positions (pivot-relative) so UVs can be looked up
                    // directly against sprite.vertices. The deformation path converts back to
                    // centroid-relative via _outlineCentroid.
                    var pivotPts = new List<Vector2>(pointCount * 4);

                    // Outer ring — convert centroid-relative → pivot-relative
                    for (int i = 0; i < pointCount; i++)
                        pivotPts.Add(_localSpawnPositions[i] + outlineCentroid);

                    // Lattice rings — identical formula to SetupLattice so indices match at runtime
                    var latticeRingCounts = new int[latticeRingCount];
                    for (int r = 0; r < latticeRingCount; r++)
                    {
                        float t = (r + 1f) / (latticeRingCount + 1f);
                        float radiusFrac = 1f - t;
                        int rCount = Mathf.Max(3, Mathf.RoundToInt(pointCount * radiusFrac));
                        latticeRingCounts[r] = rCount;
                        // SampleScaledOutline works in centroid-relative space → convert result
                        Vector2[] ringPos = SampleScaledOutline(_localSpawnPositions, rCount, radiusFrac);
                        for (int j = 0; j < rCount; j++)
                            pivotPts.Add(ringPos[j] + outlineCentroid);
                    }

                    // Bowyer-Watson Delaunay triangulation
                    List<(int a, int b, int c)> dtris = BowyerWatson2D(pivotPts);

                    // Build UV lookup from sprite's own triangle mesh using barycentric interpolation.
                    ushort[] stri = sprite.triangles;
                    Vector2 PivotPosToUV(Vector2 pivotPos)
                    {
                        for (int t = 0; t < stri.Length; t += 3)
                        {
                            Vector2 ta = spriteVerts[stri[t]];
                            Vector2 tb = spriteVerts[stri[t + 1]];
                            Vector2 tc = spriteVerts[stri[t + 2]];
                            float denom = (tb.y - tc.y) * (ta.x - tc.x) + (tc.x - tb.x) * (ta.y - tc.y);
                            if (Mathf.Abs(denom) < 1e-8f) continue;
                            float u = ((tb.y - tc.y) * (pivotPos.x - tc.x) + (tc.x - tb.x) * (pivotPos.y - tc.y)) / denom;
                            float v = ((tc.y - ta.y) * (pivotPos.x - tc.x) + (ta.x - tc.x) * (pivotPos.y - tc.y)) / denom;
                            float w = 1f - u - v;
                            if (u >= -0.001f && v >= -0.001f && w >= -0.001f)
                                return spriteUVs[stri[t]] * u + spriteUVs[stri[t + 1]] * v + spriteUVs[stri[t + 2]] * w;
                        }
                        // Fallback: IDW from nearest 3 sprite vertices
                        float d0 = float.MaxValue, d1 = float.MaxValue, d2 = float.MaxValue;
                        int i0 = 0, i1 = 1, i2 = 2;
                        for (int j = 0; j < spriteVerts.Length; j++)
                        {
                            float d = (spriteVerts[j] - pivotPos).sqrMagnitude;
                            if (d < d0) { d2 = d1; i2 = i1; d1 = d0; i1 = i0; d0 = d; i0 = j; }
                            else if (d < d1) { d2 = d1; i2 = i1; d1 = d; i1 = j; }
                            else if (d < d2) { d2 = d; i2 = j; }
                        }
                        float w0 = 1f / (d0 + 1e-6f), w1 = 1f / (d1 + 1e-6f), w2 = 1f / (d2 + 1e-6f);
                        float tw = w0 + w1 + w2;
                        return (spriteUVs[i0] * w0 + spriteUVs[i1] * w1 + spriteUVs[i2] * w2) / tw;
                    }

                    // Build outline polygon for triangle filtering (pivot-relative)
                    var pivotOutline = new Vector2[pointCount];
                    for (int i = 0; i < pointCount; i++)
                        pivotOutline[i] = _localSpawnPositions[i] + outlineCentroid;

                    // Assemble mesh arrays — baseVertices in centroid-relative space
                    int totalVerts = pivotPts.Count;
                    var latTris = new List<int>(dtris.Count * 3);

                    baseVertices = new Vector3[totalVerts];
                    var latUvs = new Vector2[totalVerts];
                    for (int i = 0; i < totalVerts; i++)
                    {
                        baseVertices[i] = new Vector3(pivotPts[i].x - outlineCentroid.x,
                                                      pivotPts[i].y - outlineCentroid.y, 0f);
                        latUvs[i] = PivotPosToUV(pivotPts[i]);
                    }

                    // Filter and wind triangles
                    float centroidTol = 0.01f;
                    foreach (var (a, b, c) in dtris)
                    {
                        Vector2 centroid = (pivotPts[a] + pivotPts[b] + pivotPts[c]) / 3f;
                        if (!PointInPolygon2D(centroid, pivotOutline)
                            && DistToPolygon2D(centroid, pivotOutline) > centroidTol) continue;

                        Vector2 va = pivotPts[a], vb = pivotPts[b], vc = pivotPts[c];
                        float cross = (vb.x - va.x) * (vc.y - va.y) - (vb.y - va.y) * (vc.x - va.x);
                        if (cross > 0f) { latTris.Add(a); latTris.Add(b); latTris.Add(c); }
                        else if (cross < 0f) { latTris.Add(a); latTris.Add(c); latTris.Add(b); }
                    }

                    if (latTris.Count == 0)
                    {
                        Debug.LogWarning($"[SpriteSoftBody2D] '{name}' Lattice Delaunay produced no triangles — falling back to ear-clip.");
                        latTris.AddRange(EarClipTriangulate(pivotOutline));
                    }

                    vertexCount = totalVerts;
                    softMesh = new Mesh { name = "SpriteSoftBody2DMesh" };
                    softMesh.vertices = baseVertices;
                    softMesh.triangles = latTris.ToArray();
                    softMesh.uv = latUvs;
                    softMesh.RecalculateNormals();
                    softMesh.RecalculateBounds();

                    int totalLatticeVerts = totalVerts - pointCount;
                    Debug.Log($"[SpriteSoftBody2D] '{name}' Lattice mesh (Radial): {totalVerts} vertices " +
                              $"({pointCount} outer + {totalLatticeVerts} inner), " +
                              $"{latTris.Count / 3} triangles.");
                }
            }
            else
            {
                // ── No-lattice ring path ──────────────────────────────────────────────
                //
                // We always use sprite.vertices + sprite.triangles as the rendered mesh,
                // not an ear-clipped version of the ring polygon.
                //
                // Why: the ring-polygon ear-clip creates a solid filled polygon whose UV
                // space linearly interpolates across the interior. For sprites packed inside
                // a Multiple-mode atlas the adjacent sprites sit immediately beside this
                // sprite in UV space, so interpolated UVs inside the ring polygon sample
                // neighbouring clouds / objects from the atlas, producing the "bleed-through"
                // where unrelated content is visible inside the soft body.
                //
                // Using sprite.vertices + sprite.triangles gives us the tight mesh that
                // Unity's own SpriteRenderer uses: it clips to the opaque sprite boundary
                // and maps UVs verbatim from sprite.uv (already atlas-space), so no
                // neighbouring sprite can bleed through. The mesh is then IDW-deformed
                // by the ring physics points via MapMeshToPoints(), giving the same
                // deformation quality as the classic path for convex sprites while
                // correctly handling the tighter silhouette of multi-sprite atlases.

                int svCount = spriteVerts.Length;
                baseVertices = new Vector3[svCount];
                var uvs = new Vector2[svCount];
                for (int i = 0; i < svCount; i++)
                {
                    // sprite.vertices are pivot-relative; subtract centroid to match the
                    // centroid-relative coordinate convention used by DeformMesh.
                    baseVertices[i] = new Vector3(
                        spriteVerts[i].x - outlineCentroid.x,
                        spriteVerts[i].y - outlineCentroid.y, 0f);
                    uvs[i] = spriteUVs[i];
                }

                ushort[] rawTris = sprite.triangles;
                int[] tris = new int[rawTris.Length];
                for (int i = 0; i < rawTris.Length; i++) tris[i] = rawTris[i];

                vertexCount = svCount;
                softMesh = new Mesh { name = "SpriteSoftBody2DMesh" };
                softMesh.vertices = baseVertices;
                softMesh.triangles = tris;
                softMesh.uv = uvs;
                softMesh.RecalculateNormals();
                softMesh.RecalculateBounds();

                Debug.Log($"[SpriteSoftBody2D] '{name}' Ring mesh (sprite-direct): {svCount} vertices, " +
                          $"{tris.Length / 3} triangles. IDW binding via MapMeshToPoints.");
            }

            meshChild = new GameObject("SoftBody_Mesh");
            meshChild.transform.SetParent(transform);
            // Shift by _outlineCentroid so centroid-relative mesh vertices render at the same
            // world positions as the physics points (which also add _outlineCentroid before
            // TransformPoint via SpawnLocalToWorld). For circular mode _outlineCentroid is zero
            // so this is a no-op and behaviour is identical to the original zero offset.
            meshChild.transform.localPosition = new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f);
            meshChild.transform.localRotation = Quaternion.identity;
            meshChild.transform.localScale = Vector3.one;
            meshChild.layer = gameObject.layer;

            MeshFilter mf = meshChild.AddComponent<MeshFilter>();

            // Persist the clean, undeformed mesh to disk so prefab references survive domain reloads.
            TrySaveMeshAsset(sprite);

            // Assign the saved (or in-memory) asset to the MeshFilter.  The prefab serialises
            // this reference, so after any domain reload the MeshFilter still points at the
            // correct asset on disk.
            mf.sharedMesh = softMesh;

            // In EDIT MODE MeshFilter.mesh is an exact alias for MeshFilter.sharedMesh — assigning
            // it would silently replace the saved asset reference with an in-memory Instantiate'd
            // clone that has no asset backing, causing sharedMesh to become null on the next domain
            // reload or prefab drag.  The runtime clone is therefore only created in PLAY MODE,
            // where the distinction between mesh and sharedMesh is real and DeformMesh() needs a
            // mutable copy so it never writes back into the project asset on disk.
#if UNITY_EDITOR
            if (Application.isPlaying)
            {
                softMesh = Instantiate(softMesh);
                softMesh.name = mf.sharedMesh.name + "_Runtime";
                mf.mesh = softMesh;
            }
            // else: leave sharedMesh as-is; TryReconnectExistingSetup will clone on Play.
#else
            softMesh = Instantiate(softMesh);
            softMesh.name = mf.sharedMesh.name + "_Runtime";
            mf.mesh = softMesh;
#endif

            MeshRenderer mr = meshChild.AddComponent<MeshRenderer>();

            // SpriteRenderer injects the sprite texture via an internal MaterialPropertyBlock at
            // draw time — it is NEVER baked into sharedMaterial. Copying sharedMaterial alone
            // gives the MeshRenderer the correct shader but a blank _MainTex → white mesh.
            //
            // Fix: clone the SpriteRenderer's material and explicitly set the sprite texture.
            // sprite.texture always returns the source Texture2D (full atlas for packed sprites).
            // sprite.uv already contains atlas-space UVs, so the mesh samples the correct region.
            {
                Shader spriteShader = sr.sharedMaterial != null
                    ? sr.sharedMaterial.shader
                    : (Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")
                       ?? Shader.Find("Sprites/Default"));

                var mat = sr.sharedMaterial != null
                    ? new Material(sr.sharedMaterial)   // clone: keeps all shader keywords / properties
                    : new Material(spriteShader);

                mat.name = $"{name}_SoftBodyMesh";

                // Assign the sprite texture explicitly — this is what the SpriteRenderer normally
                // injects at draw time and what the MeshRenderer would otherwise never receive.
                if (sprite.texture != null)
                {
                    mat.mainTexture = sprite.texture;

                    // Some URP sprite shaders use _BaseMap instead of (or in addition to) _MainTex.
                    if (mat.HasProperty("_BaseMap"))
                        mat.SetTexture("_BaseMap", sprite.texture);
                }

                // Persist the material as a project asset so prefab references survive
                // domain reloads and prefab drag-and-drop. Without this, sharedMaterial is
                // a runtime-only object that Unity cannot serialize → blank on next use.
                // _softBodyFillMaterial is updated by TrySaveMaterialAsset to point at the
                // saved asset (or stays as 'mat' if saving failed / not in Editor).
                _softBodyFillMaterial = mat;
                TrySaveMaterialAsset(mat, sprite);

                mr.sharedMaterial = _softBodyFillMaterial;
            }

            mr.sortingLayerID = sr.sortingLayerID;
            mr.sortingOrder = sr.sortingOrder;

            sr.enabled = false;

            restArea = ComputeArea();
        }

        /// <summary>
        /// Attempts to save <see cref="softMesh"/> as a persistent .mesh asset inside the
        /// configured <see cref="meshCacheFolder"/>. If the folder does not exist or we are
        /// not in the Editor, the mesh stays as an in-memory object (original behaviour).
        ///
        /// File name format: <c>{SpriteName}_{yyyyMMdd_HHmmss}.mesh</c>
        /// If an asset with that exact name already exists it is overwritten so that
        /// repeated Setup() calls on the same GameObject in the same second don't accumulate files.
        /// </summary>
        private void TrySaveMeshAsset(Sprite sprite)
        {
#if UNITY_EDITOR
            if (softMesh == null) return;

            string folder = string.IsNullOrWhiteSpace(meshCacheFolder)
                ? DefaultMeshCacheFolder
                : meshCacheFolder.TrimEnd('/', '\\');

            // Validate the folder exists as a project asset directory.
            if (!UnityEditor.AssetDatabase.IsValidFolder(folder))
            {
                Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Mesh cache folder '{folder}' not found. " +
                                 $"Mesh will be in-memory only (prefab save may fail). " +
                                 $"Create the folder or set a valid path in the Inspector.");
                return;
            }

            string spriteName = sprite != null ? sprite.name : name;
            // Sanitise name — remove characters Unity's AssetDatabase rejects.
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                spriteName = spriteName.Replace(c, '_');

            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string assetPath = $"{folder}/{spriteName}_{timestamp}.mesh";

            // If an asset at this exact path already exists, overwrite it cleanly.
            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                UnityEditor.EditorUtility.CopySerialized(softMesh, existing);
                UnityEditor.AssetDatabase.SaveAssets();
                softMesh = existing;
            }
            else
            {
                UnityEditor.AssetDatabase.CreateAsset(softMesh, assetPath);
                UnityEditor.AssetDatabase.SaveAssets();
            }

            Debug.Log($"[SpriteSoftBody2D] '{name}': Mesh saved → {assetPath}");
#endif
        }

        /// <summary>
        /// Attempts to save <paramref name="mat"/> as a persistent .mat asset inside the
        /// configured <see cref="materialCacheFolder"/>. Mirrors <see cref="TrySaveMeshAsset"/>.
        /// If the asset already exists it is overwritten so repeated Setup() calls on the
        /// same GameObject in the same second don't accumulate files.
        /// After saving, <paramref name="mat"/> is replaced with the on-disk asset so that
        /// the MeshRenderer's sharedMaterial reference survives domain reloads and prefab drag.
        /// </summary>
        private void TrySaveMaterialAsset(Material mat, Sprite sprite)
        {
#if UNITY_EDITOR
            if (mat == null) return;

            string folder = string.IsNullOrWhiteSpace(materialCacheFolder)
                ? DefaultMaterialCacheFolder
                : materialCacheFolder.TrimEnd('/', '\\');

            if (!UnityEditor.AssetDatabase.IsValidFolder(folder))
            {
                Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Material cache folder '{folder}' not found. " +
                                 $"Material will be in-memory only (prefab save may fail). " +
                                 $"Create the folder or set a valid path in the Inspector.");
                return;
            }

            string spriteName = sprite != null ? sprite.name : name;
            foreach (char c in System.IO.Path.GetInvalidFileNameChars())
                spriteName = spriteName.Replace(c, '_');

            string timestamp = System.DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string assetPath = $"{folder}/{spriteName}_{timestamp}_Mat.mat";

            var existing = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                UnityEditor.EditorUtility.CopySerialized(mat, existing);
                UnityEditor.AssetDatabase.SaveAssets();
                // Replace the runtime clone with the on-disk asset so the MeshRenderer
                // reference is serializable.
                _softBodyFillMaterial = existing;
            }
            else
            {
                UnityEditor.AssetDatabase.CreateAsset(mat, assetPath);
                UnityEditor.AssetDatabase.SaveAssets();
                // mat is now the asset itself (CreateAsset takes ownership).
                _softBodyFillMaterial = mat;
            }

            Debug.Log($"[SpriteSoftBody2D] '{name}': Material saved → {assetPath}");
#endif
        }

        /// <summary>
        /// Ear-clipping triangulation for a simple closed polygon (no self-intersections).
        /// Handles both CCW and CW input; always outputs CCW triangles for Unity's renderer.
        /// Returns indices into the input polygon array.
        /// </summary>
        private static int[] EarClipTriangulate(Vector2[] polygon)
        {
            int n = polygon.Length;
            if (n < 3) return new int[0];
            if (n == 3) return new int[] { 0, 1, 2 };

            // Shoelace formula to determine winding.
            float signedArea = 0f;
            for (int i = 0; i < n; i++)
            {
                int j = (i + 1) % n;
                signedArea += polygon[i].x * polygon[j].y - polygon[j].x * polygon[i].y;
            }
            bool isCCW = signedArea > 0f;

            var remaining = new List<int>(n);
            for (int i = 0; i < n; i++) remaining.Add(i);

            var result = new List<int>((n - 2) * 3);
            int maxIter = n * n;
            int iter = 0;

            while (remaining.Count > 3 && iter++ < maxIter)
            {
                bool earFound = false;
                int count = remaining.Count;

                for (int i = 0; i < count; i++)
                {
                    int iPrev = (i - 1 + count) % count;
                    int iNext = (i + 1) % count;

                    int ia = remaining[iPrev];
                    int ib = remaining[i];
                    int ic = remaining[iNext];

                    Vector2 a = polygon[ia];
                    Vector2 b = polygon[ib];
                    Vector2 c = polygon[ic];

                    // Check convexity: cross product (b-a)×(c-a).
                    float cross = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
                    bool convex = isCCW ? (cross > 0f) : (cross < 0f);
                    if (!convex) continue;

                    // No other polygon vertex inside triangle (a, b, c).
                    bool isEar = true;
                    for (int j = 0; j < count; j++)
                    {
                        if (j == iPrev || j == i || j == iNext) continue;
                        if (EarClipPointInTriangle(polygon[remaining[j]], a, b, c))
                        {
                            isEar = false;
                            break;
                        }
                    }

                    if (!isEar) continue;

                    // Emit CCW triangle regardless of input winding.
                    if (isCCW) { result.Add(ia); result.Add(ib); result.Add(ic); }
                    else { result.Add(ia); result.Add(ic); result.Add(ib); }

                    remaining.RemoveAt(i);
                    earFound = true;
                    break;
                }

                if (!earFound) break; // degenerate polygon
            }

            if (remaining.Count == 3)
            {
                int ia = remaining[0], ib = remaining[1], ic = remaining[2];
                if (isCCW) { result.Add(ia); result.Add(ib); result.Add(ic); }
                else { result.Add(ia); result.Add(ic); result.Add(ib); }
            }

            return result.ToArray();
        }

        private static bool EarClipPointInTriangle(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = EarClipSign(p, a, b);
            float d2 = EarClipSign(p, b, c);
            float d3 = EarClipSign(p, c, a);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        private static float EarClipSign(Vector2 p1, Vector2 p2, Vector2 p3)
            => (p1.x - p3.x) * (p2.y - p3.y) - (p2.x - p3.x) * (p1.y - p3.y);


        // ─── SpriteShape Spline ───────────────────────────────────────────────────

        /// <summary>
        /// Rebuilds the SpriteShapeController's spline with exactly pointCount control points
        /// placed at the initial ring positions.
        /// SpriteShapeRenderer conflicts with SpriteRenderer on the same GameObject, so the
        /// controller lives on an auto-created child called "SoftBody_SpriteShape" — identical
        /// to how SoftBody_Mesh works in MeshDeformation mode.
        /// </summary>
        private void InitSpriteShape()
        {
            // Auto-create the child if no controller was manually assigned.
            // Never place SpriteShapeController on the root — SpriteShapeRenderer
            // conflicts with SpriteRenderer exactly as MeshRenderer does.
            if (spriteShapeController == null)
            {
                GameObject shapeChild = new GameObject("SoftBody_SpriteShape");
                shapeChild.transform.SetParent(transform);
                shapeChild.transform.localPosition = Vector3.zero;
                shapeChild.transform.localRotation = Quaternion.identity;
                shapeChild.transform.localScale = Vector3.one;
                shapeChild.layer = gameObject.layer;
                spriteShapeController = shapeChild.AddComponent<SpriteShapeController>();

                // Assign the optional profile to suppress the "Assign a SpriteShapeProfile" warning.
                if (spriteShapeProfile != null)
                    spriteShapeController.spriteShape = spriteShapeProfile;

                // Copy sorting from the SpriteRenderer so the shape draws on the same layer.
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    var ssr = shapeChild.GetComponent<SpriteShapeRenderer>();
                    if (ssr != null)
                    {
                        ssr.sortingLayerID = sr.sortingLayerID;
                        ssr.sortingOrder = sr.sortingOrder;
                    }
                }
            }

            // Disable the SpriteRenderer — the SpriteShapeController renders the body instead.
            var spriteRend = GetComponent<SpriteRenderer>();
            if (spriteRend != null) spriteRend.enabled = false;

            // Prevent the SpriteShape from generating its own polygon collider —
            // the physics ring points handle all collision.
            spriteShapeController.autoUpdateCollider = false;

            // Match the fill texture tiling to the source sprite's pixels-per-unit so the
            // texture covers the shape at the correct scale without unintended tiling.
            var fillSr = GetComponent<SpriteRenderer>();
            if (fillSr != null && fillSr.sprite != null)
                spriteShapeController.fillPixelsPerUnit = fillSr.sprite.pixelsPerUnit;

            // Build the runtime fill material from the custom SoftBodyFill shader.
            // This shader rotates the UV in the fragment stage so the texture follows
            // Rigidbody2D.rotation without rotating the child transform (which would
            // destabilise the spline triangulation and cause the pink-square artefact).
            if (_softBodyFillMaterial == null)
            {
                Shader fillShader = Shader.Find("Custom/SoftBodyFill");
                if (fillShader != null)
                {
                    _softBodyFillMaterial = new Material(fillShader);
                    _softBodyFillMaterial.name = "SoftBodyFill_Runtime";

                    // Assign the sprite texture to the fill material.
                    var sourceSr = GetComponent<SpriteRenderer>();
                    if (sourceSr != null && sourceSr.sprite != null)
                        _softBodyFillMaterial.mainTexture = sourceSr.sprite.texture;
                }
                else
                {
                    Debug.LogWarning("[SpriteSoftBody2D] 'Custom/SoftBodyFill' shader not found. " +
                                     "Ensure SoftBodyFill.shader is in the project.");
                }
            }

            _fillPropertyBlock = new MaterialPropertyBlock();

            // Assign the fill material to slot 0 of the renderer's materials array.
            // SpriteShapeRenderer convention: index 0 = fill, index 1 = edge.
            var shapeRenderer = spriteShapeController.GetComponent<SpriteShapeRenderer>();
            if (shapeRenderer != null && _softBodyFillMaterial != null)
            {
                // Preserve the existing edge material (index 1) while replacing only the fill.
                Material[] mats = shapeRenderer.sharedMaterials;
                if (mats.Length > 0)
                    mats[0] = _softBodyFillMaterial;
                else
                    mats = new Material[] { _softBodyFillMaterial };
                shapeRenderer.sharedMaterials = mats;
            }

            Spline spline = spriteShapeController.spline;
            spline.isOpenEnded = false;

            // Clear all existing control points.
            while (spline.GetPointCount() > 2)
                spline.RemovePointAt(spline.GetPointCount() - 1);
            if (spline.GetPointCount() > 0)
                spline.Clear();

            // Child stays world-aligned (identity). UV rotation is driven by the shader,
            // not by transforming the child — this keeps InverseTransformPoint stable.
            spriteShapeController.transform.rotation = Quaternion.identity;

            // Seed the spline directly from the already-spawned physics point positions,
            // converted into the SpriteShapeController child's local space — not the root's.
            Transform splineTransform = spriteShapeController.transform;
            for (int i = 0; i < pointCount; i++)
            {
                Vector3 worldPos = physicsPoints[i].transform.position;
                Vector2 localPos2D = splineTransform.InverseTransformPoint(worldPos);

                // Offset inward by pointRadius so the visible edge aligns with the collider surface.
                Vector2 towardCenter = (-localPos2D).normalized;
                Vector3 pos3 = new Vector3(
                    localPos2D.x + towardCenter.x * pointRadius,
                    localPos2D.y + towardCenter.y * pointRadius, 0f);

                spline.InsertPointAt(i, pos3);
                spline.SetTangentMode(i, ShapeTangentMode.Continuous);

                // Catmull-Rom tangents from prev → next (same formula as UpdateSpriteShape).
                Vector2 prev = splineTransform.InverseTransformPoint(physicsPoints[(i - 1 + pointCount) % pointCount].transform.position);
                Vector2 next = splineTransform.InverseTransformPoint(physicsPoints[(i + 1) % pointCount].transform.position);
                Vector2 tangent = (next - prev) * splineTangentStrength;
                spline.SetRightTangent(i, new Vector3(tangent.x, tangent.y, 0f));
                spline.SetLeftTangent(i, new Vector3(-tangent.x, -tangent.y, 0f));
            }
        }
        /// <summary>
        /// Called every Update in SpriteShapeSpline mode. Pushes the current physics point
        /// positions into the SpriteShapeController's spline, offsetting each control point
        /// inward by the collider radius so the visible edge aligns with the outer ring surface.
        /// Catmull-Rom tangents are recomputed each frame for smooth curves.
        /// </summary>
        private void UpdateSpriteShape()
        {
            Spline spline = spriteShapeController.spline;
            if (spline.GetPointCount() != pointCount) return;

            // Push the body's physics rotation into the fill shader via MaterialPropertyBlock.
            // The shader rotates the UV in the fragment stage — the child transform stays at
            // identity so InverseTransformPoint always works in a stable world-aligned frame.
            if (_fillPropertyBlock != null && _anchorBody != null)
            {
                var shapeRenderer = spriteShapeController.GetComponent<SpriteShapeRenderer>();
                if (shapeRenderer != null)
                {
                    float bodyRad = _anchorBody.rotation * Mathf.Deg2Rad;
                    _fillPropertyBlock.SetFloat("_Rotation", bodyRad);
                    shapeRenderer.SetPropertyBlock(_fillPropertyBlock, 0); // 0 = fill material index
                }
            }

            // Gather all local positions first — needed for tangent calculation.
            Transform splineTransform = spriteShapeController.transform;
            Vector2[] localPositions = new Vector2[pointCount];
            for (int i = 0; i < pointCount; i++)
            {
                // Priority order matches DeformMesh:
                //  1. Partial Soft Body frozen arc → rest point world pos.
                //  2. Morph Bounds clamped → stored local pos converted back to world for spline.
                //  3. Live physics point.
                Vector3 worldPos;
                if (usePartialSoftBody && useRestPositionSprings
                    && restPoints != null && restPoints[i] != null
                    && IsPointFrozen(i, pointCount))
                    worldPos = restPoints[i].transform.position;
                else if (enableMorphBounds
                    && _pointOutOfMorphBounds != null && _pointOutOfMorphBounds[i])
                {
                    if (restPoints != null && restPoints[i] != null)
                        worldPos = restPoints[i].transform.position;
                    else if (_lastGoodLocalPositions != null)
                        worldPos = transform.TransformPoint(new Vector3(
                            _lastGoodLocalPositions[i].x + _outlineCentroid.x,
                            _lastGoodLocalPositions[i].y + _outlineCentroid.y, 0f));
                    else
                        worldPos = physicsPoints[i].transform.position;
                }
                else
                    worldPos = physicsPoints[i].transform.position;

                Vector2 localPos = splineTransform.InverseTransformPoint(worldPos);

                // Offset the spline vertex inward by the collider radius so the circle collider
                // edge (outer surface) aligns with the visible shape boundary.
                Vector2 towardsCenter = ((Vector2)Vector3.zero - localPos).normalized;
                localPositions[i] = localPos + towardsCenter * pointRadius;
            }

            for (int i = 0; i < pointCount; i++)
            {
                Vector3 pos3 = new Vector3(localPositions[i].x, localPositions[i].y, 0f);

                // SetPosition throws if points are too close — skip the update for that point.
                try { spline.SetPosition(i, pos3); }
                catch (System.ArgumentException) { continue; }

                // Catmull-Rom tangent: direction from prev to next, scaled by strength.
                Vector2 prev = localPositions[(i - 1 + pointCount) % pointCount];
                Vector2 next = localPositions[(i + 1) % pointCount];
                Vector2 tangent = (next - prev) * splineTangentStrength;

                spline.SetRightTangent(i, new Vector3(tangent.x, tangent.y, 0f));
                spline.SetLeftTangent(i, new Vector3(-tangent.x, -tangent.y, 0f));
            }
        }

        // ─── Deformation ──────────────────────────────────────────────────────────

        /// <summary>
        /// Builds the per-vertex deformation map.
        /// When the lattice is active, BuildUnifiedVoronoiMap() assigns each vertex
        /// exclusively to its nearest handle (outer ring OR lattice point).
        /// Without the lattice the classic IDW soft-weight path is used.
        /// </summary>
        private void MapMeshToPoints()
        {
            if (baseVertices == null || physicsPoints == null) return;

            // Bake rest tangent angles now — valid for both classic IDW and lattice Voronoi paths.
            BakeRingRestTangents();

            bool useLatticeVoronoi = enableInteriorLattice
                                     && _latticePoints != null
                                     && _latticePoints.Length > 0;

            if (useLatticeVoronoi)
            {
                // Voronoi map is built explicitly by BuildLatticeVertexMap() / ReconnectLattice().
                // Allocate the legacy arrays so the outer-ring fallback branch in DeformMesh
                // does not crash, but they are unused while Voronoi is active.
                vertexOffsets = new Vector3[vertexCount, pointCount];
                vertexWeights = new float[vertexCount, pointCount];
                return;
            }

            // ── Classic IDW path (no lattice) ────────────────────────────────────
            vertexOffsets = new Vector3[vertexCount, pointCount];
            vertexWeights = new float[vertexCount, pointCount];

            for (int v = 0; v < vertexCount; v++)
            {
                float totalWeight = 0f;
                for (int p = 0; p < pointCount; p++)
                {
                    if (physicsPoints[p] == null) continue;

                    Vector3 localPt = transform.InverseTransformPoint(physicsPoints[p].transform.position);
                    vertexOffsets[v, p] = baseVertices[v] - localPt;
                    float dist = vertexOffsets[v, p].magnitude + 0.0001f;
                    vertexWeights[v, p] = 1f / Mathf.Pow(dist, mappingSharpness);
                    totalWeight += vertexWeights[v, p];
                }

                if (totalWeight > 0f)
                {
                    for (int p = 0; p < pointCount; p++)
                        vertexWeights[v, p] /= totalWeight;
                }
            }

            BuildMeshNeighbors();
        }

        /// <summary>
        /// Bakes the rest-pose tangent angle for each ring handle from the spawn ring positions.
        /// Called once at setup via <see cref="MapMeshToPoints"/> so DeformMesh can compute a
        /// per-frame delta angle and rotate the baked vertex offset accordingly — mimicking the
        /// rotation component of a Linear Blend Skinning bone matrix.
        ///
        /// Tangent at handle p = direction from spawn[p-1] to spawn[p+1], expressed as an angle
        /// in radians. Uses centroid-relative _localSpawnPositions; centroid cancels in the
        /// subtraction so the resulting direction (and angle) is identical in any coordinate frame.
        /// </summary>
        private void BakeRingRestTangents()
        {
            if (_localSpawnPositions == null || _localSpawnPositions.Length < pointCount || pointCount < 3)
            {
                _ringRestTangentAngles = null;
                return;
            }

            _ringRestTangentAngles = new float[pointCount];
            for (int p = 0; p < pointCount; p++)
            {
                int prev = (p - 1 + pointCount) % pointCount;
                int next = (p + 1) % pointCount;
                Vector2 tangent = _localSpawnPositions[next] - _localSpawnPositions[prev];
                _ringRestTangentAngles[p] = Mathf.Atan2(tangent.y, tangent.x);
            }
        }

        /// <summary>
        /// Restores runtime-only mesh deformation buffers after a domain reload or partial setup reconnection.
        /// </summary>
        private bool EnsureDeformationMapping()
        {
            if (softMesh == null || physicsPoints == null || physicsPoints.Length < pointCount)
                return false;

            int meshVertexCount = softMesh.vertexCount;
            if (meshVertexCount <= 0)
                return false;

            if (baseVertices == null || baseVertices.Length != meshVertexCount)
                baseVertices = (Vector3[])softMesh.vertices.Clone();

            vertexCount = meshVertexCount;

            bool mappingIsValid = vertexOffsets != null
                                  && vertexWeights != null
                                  && vertexOffsets.GetLength(0) == vertexCount
                                  && vertexOffsets.GetLength(1) == pointCount
                                  && vertexWeights.GetLength(0) == vertexCount
                                  && vertexWeights.GetLength(1) == pointCount;

            if (!mappingIsValid)
                MapMeshToPoints();

            return vertexOffsets != null && vertexWeights != null;
        }

        private void DeformMesh()
        {
            // Painted pins require exact rest vertices (including after smoothing). Keep the
            // existing GPU path for meshes that have no painted ring pins.
            if (VisualSeamGrid != null && _physicsCurrentlySleeping && hasGpuVisualMesh) return;

            bool hasPartialPins = CollectPartialVertexPins();
#if GOOEY_GPU_STITCHING
            bool stitchOnGpu = VisualSeamGrid != null && VisualSeamGrid.AllowsGpuVisualStitching &&
                !_physicsCurrentlySleeping && !gpuStitchFailed;
#else
            const bool stitchOnGpu = false;
#endif
            if (useGPUForVisualInterpolation && !hasPartialPins && (VisualSeamGrid == null || stitchOnGpu) &&
                TryDeformMeshOnGPU(stitchOnGpu)) return;
            if (_gpuResourcesReady) ReleaseGPUVisualInterpolationResources();

            if (!EnsureDeformationMapping()) return;

            bool hasVoronoi = enableInteriorLattice
                              && _voronoiOwner != null
                              && _voronoiOffset != null
                              && _voronoiWeight != null
                              && _latticePoints != null;

            // Reuse the pre-allocated buffer — only reallocate when vertexCount changes.
            if (_deformVerts == null || _deformVerts.Length != vertexCount)
                _deformVerts = new Vector3[vertexCount];

            if (hasVoronoi)
            {
                int outerEnd = pointCount;
                int lCount   = _latticePoints.Length;
                var centroidShift = new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f);

                if (latticeArrangement == LatticeArrangement.UniformGrid ||
                    latticeArrangement == LatticeArrangement.SkinnedMeshVertices)
                {
                    // ── Grid / SkinnedMeshVertices IDW skinning path ───────────────
                    // Pre-gather all handle current positions (centroid-relative) once,
                    // then blend per sprite-vertex using baked IDW weights + rest offsets.
                    //
                    // Formula: _deformVerts[v] = Σ_k weight[k] * (handlePos[k] + restOffset[k])
                    // At rest handlePos[k] == handleRestPos[k], so the sum equals baseVertices[v].
                    int hCount = outerEnd + lCount;

                    // Reuse the pre-allocated handle buffer — only reallocate when size changes.
                    if (_handleCurrent == null || _handleCurrent.Length != hCount)
                        _handleCurrent = new Vector3[hCount];

                    for (int p = 0; p < outerEnd; p++)
                    {
                        if (physicsPoints[p] == null) { _handleCurrent[p] = new Vector3(_localSpawnPositions[p].x, _localSpawnPositions[p].y, 0f); continue; }

                        if (usePartialSoftBody && useRestPositionSprings
                            && restPoints != null && restPoints[p] != null
                            && IsPointFrozen(p, pointCount))
                        {
                            _handleCurrent[p] = transform.InverseTransformPoint(restPoints[p].transform.position) - centroidShift;
                        }
                        else if (enableMorphBounds
                            && _pointOutOfMorphBounds != null && _pointOutOfMorphBounds[p])
                        {
                            if (restPoints != null && restPoints[p] != null)
                                _handleCurrent[p] = transform.InverseTransformPoint(restPoints[p].transform.position) - centroidShift;
                            else if (_lastGoodLocalPositions != null)
                                _handleCurrent[p] = new Vector3(_lastGoodLocalPositions[p].x + _outlineCentroid.x,
                                                                 _lastGoodLocalPositions[p].y + _outlineCentroid.y, 0f) - centroidShift;
                        }
                        else
                        {
                            _handleCurrent[p] = transform.InverseTransformPoint(physicsPoints[p].transform.position) - centroidShift;
                        }
                    }

                    for (int l = 0; l < lCount; l++)
                    {
                        int h = outerEnd + l;
                        if (_latticePoints[l] == null)
                        {
                            _handleCurrent[h] = (_latticeLocalRestPositions != null && l < _latticeLocalRestPositions.Length)
                                ? new Vector3(_latticeLocalRestPositions[l].x, _latticeLocalRestPositions[l].y, 0f)
                                : Vector3.zero;
                        }
                        else if (enableMorphBounds
                            && _latticePointOutOfMorphBounds != null && l < _latticePointOutOfMorphBounds.Length
                            && _latticePointOutOfMorphBounds[l])
                        {
                            if (_latticeRestPoints != null && l < _latticeRestPoints.Length && _latticeRestPoints[l] != null)
                                _handleCurrent[h] = transform.InverseTransformPoint(_latticeRestPoints[l].transform.position) - centroidShift;
                            else if (_latticeLastGoodLocalPositions != null)
                                _handleCurrent[h] = new Vector3(_latticeLastGoodLocalPositions[l].x, _latticeLastGoodLocalPositions[l].y, 0f);
                        }
                        else
                        {
                            // InverseTransformPoint gives pivot-relative; subtract centroid to match centroid-relative baseVertices.
                            _handleCurrent[h] = (Vector3)transform.InverseTransformPoint(_latticePoints[l].transform.position) - centroidShift;
                        }
                    }

                    // ── Option B: Ring Handle Spatial Smoothing ──────────────────────────
                    // Blend each ring point's effective position with its immediate neighbours
                    // before the IDW vertex loop reads it, reducing seams between influence zones.
                    if (enableRingSmoothing && ringSmoothStrength > 0f && outerEnd > 2)
                    {
                        if (_ringSmoothBuffer == null || _ringSmoothBuffer.Length < outerEnd)
                            _ringSmoothBuffer = new Vector3[outerEnd];

                        // Jacobi pass: read from _handleCurrent, write to _ringSmoothBuffer.
                        for (int p = 0; p < outerEnd; p++)
                        {
                            int prev = (p - 1 + outerEnd) % outerEnd;
                            int next = (p + 1) % outerEnd;
                            _ringSmoothBuffer[p] = Vector3.Lerp(
                                _handleCurrent[p],
                                (_handleCurrent[prev] + _handleCurrent[p] + _handleCurrent[next]) * (1f / 3f),
                                ringSmoothStrength);
                        }

                        // Copy smoothed ring positions back into _handleCurrent.
                        System.Array.Copy(_ringSmoothBuffer, _handleCurrent, outerEnd);
                    }

                    // ── Tangent Rotation: per-handle delta angles from live ring segment directions ──
                    // Each ring handle's baked vertex offsets are rotated by the delta between their
                    // rest tangent angle and the current live tangent angle, adding the LBS rotation
                    // term that positional IDW blending alone cannot provide.
                    bool doTangentRot = enableTangentRotation && tangentRotationStrength > 0f
                        && _ringRestTangentAngles != null && outerEnd >= 3;
                    if (doTangentRot)
                    {
                        if (_ringDeltaAngles == null || _ringDeltaAngles.Length < outerEnd)
                            _ringDeltaAngles = new float[outerEnd];
                        for (int p = 0; p < outerEnd; p++)
                        {
                            int prev = (p - 1 + outerEnd) % outerEnd;
                            int next = (p + 1) % outerEnd;
                            // _handleCurrent is centroid-relative; the centroid cancels in the
                            // difference so the tangent direction and angle are coordinate-frame-agnostic.
                            Vector3 tang = _handleCurrent[next] - _handleCurrent[prev];
                            float liveAngle = Mathf.Atan2(tang.y, tang.x);
                            _ringDeltaAngles[p] = Mathf.DeltaAngle(
                                _ringRestTangentAngles[p] * Mathf.Rad2Deg,
                                liveAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                        }
                    }

                    for (int v = 0; v < vertexCount; v++)
                    {
                        int[]     owners  = _voronoiOwner[v];
                        float[]   weights = _voronoiWeight[v];
                        Vector3[] offsets = _voronoiOffset[v];

                        Vector3 pos      = Vector3.zero;
                        float   totalW   = 0f;
                        for (int k = 0; k < owners.Length; k++)
                        {
                            int h = owners[k];
                            if (h < 0 || h >= hCount) continue;
                            // Apply tangent rotation to the baked offset for ring handles only.
                            // Lattice interior handles (h >= outerEnd) have no ring-segment tangent.
                            Vector3 eff = offsets[k];
                            if (doTangentRot && h < outerEnd)
                                eff = Rotate2D(eff, _ringDeltaAngles[h] * tangentRotationStrength);
                            pos    += weights[k] * (_handleCurrent[h] + eff);
                            totalW += weights[k];
                        }

                        // If no valid handle contributed (e.g. stale indices after re-setup),
                        // fall back to the baked rest position so the vertex doesn't snap to origin.
                        _deformVerts[v] = (totalW > 1e-6f) ? pos : baseVertices[v];
                    }
                }
                else
                {
                    // ── Radial direct-mapping path ─────────────────────────────────
                    // Each vertex maps 1:1 to its physics handle (weight=1, offset=zero).
                    // verts[v] = centroid-relative current position of handle v.
                    for (int v = 0; v < vertexCount; v++)
                    {
                        int owner = _voronoiOwner[v][0];

                        if (owner < outerEnd)
                        {
                            int p = owner;
                            if (physicsPoints[p] == null) { _deformVerts[v] = baseVertices[v]; continue; }

                            Vector3 lp;
                            if (usePartialSoftBody && useRestPositionSprings
                                && restPoints != null && restPoints[p] != null
                                && IsPointFrozen(p, pointCount))
                            {
                                lp = transform.InverseTransformPoint(restPoints[p].transform.position) - centroidShift;
                            }
                            else if (enableMorphBounds
                                && _pointOutOfMorphBounds != null && _pointOutOfMorphBounds[p])
                            {
                                if (restPoints != null && restPoints[p] != null)
                                    lp = transform.InverseTransformPoint(restPoints[p].transform.position) - centroidShift;
                                else if (_lastGoodLocalPositions != null)
                                    lp = new Vector3(_lastGoodLocalPositions[p].x, _lastGoodLocalPositions[p].y, 0f);
                                else
                                    lp = transform.InverseTransformPoint(physicsPoints[p].transform.position) - centroidShift;
                            }
                            else
                            {
                                lp = transform.InverseTransformPoint(physicsPoints[p].transform.position) - centroidShift;
                            }

                            _deformVerts[v] = lp;
                        }
                        else
                        {
                            int l = owner - outerEnd;
                            if (l >= lCount || _latticePoints[l] == null) { _deformVerts[v] = baseVertices[v]; continue; }

                            if (enableMorphBounds
                                && _latticePointOutOfMorphBounds != null && l < _latticePointOutOfMorphBounds.Length
                                && _latticePointOutOfMorphBounds[l])
                            {
                                if (_latticeRestPoints != null && l < _latticeRestPoints.Length && _latticeRestPoints[l] != null)
                                    _deformVerts[v] = (Vector3)transform.InverseTransformPoint(_latticeRestPoints[l].transform.position) - centroidShift;
                                else if (_latticeLastGoodLocalPositions != null)
                                    _deformVerts[v] = new Vector3(_latticeLastGoodLocalPositions[l].x, _latticeLastGoodLocalPositions[l].y, 0f);
                                else
                                    _deformVerts[v] = (Vector3)transform.InverseTransformPoint(_latticePoints[l].transform.position) - centroidShift;
                            }
                            else
                                // InverseTransformPoint gives pivot-relative; subtract centroid to match centroid-relative baseVertices.
                                _deformVerts[v] = (Vector3)transform.InverseTransformPoint(_latticePoints[l].transform.position) - centroidShift;
                        }
                    }
                }
            }
            else
            {
                // ── Classic IDW path (no lattice) ─────────────────────────────────
                bool doClassicSmooth = enableRingSmoothing && ringSmoothStrength > 0f && pointCount > 2;
                // Tangent rotation is shared across both branches of the classic IDW path.
                bool doTangentRotClassic = enableTangentRotation && tangentRotationStrength > 0f
                    && _ringRestTangentAngles != null && pointCount >= 3;
                if (doClassicSmooth)
                {
                    // Option B: pre-compute ring handle positions so they can be smoothed
                    // before the vertex blending loop reads them.
                    var cShift = new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f);
                    if (_ringCurrentSmoothed == null || _ringCurrentSmoothed.Length != pointCount)
                        _ringCurrentSmoothed = new Vector3[pointCount];

                    for (int p = 0; p < pointCount; p++)
                    {
                        if (physicsPoints[p] == null)
                        {
                            _ringCurrentSmoothed[p] = _localSpawnPositions != null
                                ? new Vector3(_localSpawnPositions[p].x, _localSpawnPositions[p].y, 0f)
                                : Vector3.zero;
                            continue;
                        }
                        if (usePartialSoftBody && useRestPositionSprings
                            && restPoints != null && restPoints[p] != null
                            && IsPointFrozen(p, pointCount))
                        {
                            _ringCurrentSmoothed[p] = transform.InverseTransformPoint(restPoints[p].transform.position) - cShift;
                        }
                        else if (enableMorphBounds && _pointOutOfMorphBounds != null && _pointOutOfMorphBounds[p])
                        {
                            if (restPoints != null && restPoints[p] != null)
                                _ringCurrentSmoothed[p] = transform.InverseTransformPoint(restPoints[p].transform.position) - cShift;
                            else if (_lastGoodLocalPositions != null)
                                _ringCurrentSmoothed[p] = new Vector3(_lastGoodLocalPositions[p].x + _outlineCentroid.x,
                                                                       _lastGoodLocalPositions[p].y + _outlineCentroid.y, 0f);
                            else
                                _ringCurrentSmoothed[p] = transform.InverseTransformPoint(physicsPoints[p].transform.position);
                        }
                        else
                        {
                            _ringCurrentSmoothed[p] = transform.InverseTransformPoint(physicsPoints[p].transform.position);
                        }
                    }

                    // Jacobi smooth: read from _ringCurrentSmoothed, write to _ringSmoothBuffer, copy back.
                    if (_ringSmoothBuffer == null || _ringSmoothBuffer.Length < pointCount)
                        _ringSmoothBuffer = new Vector3[pointCount];
                    for (int p = 0; p < pointCount; p++)
                    {
                        int prev = (p - 1 + pointCount) % pointCount;
                        int next = (p + 1) % pointCount;
                        _ringSmoothBuffer[p] = Vector3.Lerp(
                            _ringCurrentSmoothed[p],
                            (_ringCurrentSmoothed[prev] + _ringCurrentSmoothed[p] + _ringCurrentSmoothed[next]) * (1f / 3f),
                            ringSmoothStrength);
                    }
                    System.Array.Copy(_ringSmoothBuffer, _ringCurrentSmoothed, pointCount);

                    // ── Tangent Rotation: delta angles from smoothed ring positions ─────────────
                    // After the Jacobi pass _ringCurrentSmoothed holds the positions the vertex
                    // loop will blend from, so tangents computed here are consistent with the blend.
                    if (doTangentRotClassic)
                    {
                        if (_ringDeltaAngles == null || _ringDeltaAngles.Length < pointCount)
                            _ringDeltaAngles = new float[pointCount];
                        for (int p = 0; p < pointCount; p++)
                        {
                            int prev = (p - 1 + pointCount) % pointCount;
                            int next = (p + 1) % pointCount;
                            Vector3 tang = _ringCurrentSmoothed[next] - _ringCurrentSmoothed[prev];
                            float liveAngle = Mathf.Atan2(tang.y, tang.x);
                            _ringDeltaAngles[p] = Mathf.DeltaAngle(
                                _ringRestTangentAngles[p] * Mathf.Rad2Deg,
                                liveAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                        }
                    }

                    for (int v = 0; v < vertexCount; v++)
                    {
                        _deformVerts[v] = Vector3.zero;
                        for (int p = 0; p < pointCount; p++)
                        {
                            if (physicsPoints[p] == null) continue;
                            Vector3 off = vertexOffsets[v, p];
                            if (doTangentRotClassic)
                                off = Rotate2D(off, _ringDeltaAngles[p] * tangentRotationStrength);
                            _deformVerts[v] += vertexWeights[v, p] * (_ringCurrentSmoothed[p] + off);
                        }
                    }
                }
                else
                {
                    // ── Tangent Rotation: pre-gather live ring positions for delta angles ──────
                    // Ring smoothing is off so there is no _ringCurrentSmoothed buffer.
                    // Reuse _ringSmoothBuffer (safe — it is not needed by the Jacobi pass here)
                    // as a temporary position store for the tangent computation pass.
                    if (doTangentRotClassic)
                    {
                        if (_ringDeltaAngles == null || _ringDeltaAngles.Length < pointCount)
                            _ringDeltaAngles = new float[pointCount];
                        if (_ringSmoothBuffer == null || _ringSmoothBuffer.Length < pointCount)
                            _ringSmoothBuffer = new Vector3[pointCount];
                        for (int p = 0; p < pointCount; p++)
                            _ringSmoothBuffer[p] = physicsPoints[p] != null
                                ? (Vector3)transform.InverseTransformPoint(physicsPoints[p].transform.position)
                                : Vector3.zero;
                        for (int p = 0; p < pointCount; p++)
                        {
                            int prev = (p - 1 + pointCount) % pointCount;
                            int next = (p + 1) % pointCount;
                            Vector3 tang = _ringSmoothBuffer[next] - _ringSmoothBuffer[prev];
                            float liveAngle = Mathf.Atan2(tang.y, tang.x);
                            _ringDeltaAngles[p] = Mathf.DeltaAngle(
                                _ringRestTangentAngles[p] * Mathf.Rad2Deg,
                                liveAngle * Mathf.Rad2Deg) * Mathf.Deg2Rad;
                        }
                    }

                    for (int v = 0; v < vertexCount; v++)
                    {
                        _deformVerts[v] = Vector3.zero;
                        for (int p = 0; p < pointCount; p++)
                        {
                            if (physicsPoints[p] == null) continue;

                            Vector3 lp;
                            if (usePartialSoftBody && useRestPositionSprings
                                && restPoints != null && restPoints[p] != null
                                && IsPointFrozen(p, pointCount))
                            {
                                lp = transform.InverseTransformPoint(restPoints[p].transform.position)
                                     - new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f);
                            }
                            else if (enableMorphBounds
                                && _pointOutOfMorphBounds != null && _pointOutOfMorphBounds[p])
                            {
                                if (restPoints != null && restPoints[p] != null)
                                    lp = transform.InverseTransformPoint(restPoints[p].transform.position)
                                         - new Vector3(_outlineCentroid.x, _outlineCentroid.y, 0f);
                                else if (_lastGoodLocalPositions != null)
                                    lp = new Vector3(_lastGoodLocalPositions[p].x + _outlineCentroid.x,
                                                     _lastGoodLocalPositions[p].y + _outlineCentroid.y, 0f);
                                else
                                    lp = transform.InverseTransformPoint(physicsPoints[p].transform.position);
                            }
                            else
                            {
                                lp = transform.InverseTransformPoint(physicsPoints[p].transform.position);
                            }

                            Vector3 off = vertexOffsets[v, p];
                            if (doTangentRotClassic)
                                off = Rotate2D(off, _ringDeltaAngles[p] * tangentRotationStrength);
                            _deformVerts[v] += vertexWeights[v, p] * (lp + off);
                        }
                    }
                }
            }

            if (hasPartialPins)
                PinPartialMeshVertices(hasVoronoi);

            // ── Option D: Laplacian Mesh Smoothing ───────────────────────────────────
            // Post-process: nudge every vertex towards its mesh-topology neighbours,
            // removing high-frequency stepping without affecting the physics simulation.
            if (enableLaplacianSmoothing && _meshNeighbors != null && laplacianStrength > 0f)
            {
                if (_laplacianBuffer == null || _laplacianBuffer.Length != vertexCount)
                    _laplacianBuffer = new Vector3[vertexCount];

                for (int iter = 0; iter < laplacianIterations; iter++)
                {
                    System.Array.Copy(_deformVerts, _laplacianBuffer, vertexCount);
                    for (int v = 0; v < vertexCount; v++)
                    {
                        if (hasPartialPins && IsPinnedPartialVertex(v)) continue;
                        int[] nb = _meshNeighbors[v];
                        if (nb == null || nb.Length == 0) continue;
                        Vector3 avg = Vector3.zero;
                        for (int n = 0; n < nb.Length; n++)
                            avg += _laplacianBuffer[nb[n]];
                        avg /= nb.Length;
                        _deformVerts[v] = Vector3.Lerp(_laplacianBuffer[v], avg, laplacianStrength);
                    }
                }
            }

            if (VisualSeamGrid != null && !_physicsCurrentlySleeping)
            {
                visualSeamFrame = Time.frameCount;
                return; // The grid stitches both meshes before uploading the frame.
            }

            softMesh.vertices = _deformVerts;
            hasGpuVisualMesh = false;
            VisualSeamGeometryVersion++;
            // RecalculateNormals is omitted — normals are unused by 2D unlit shaders and
            // the per-frame cost across many soft bodies is significant.
            // RecalculateBounds only when the physics simulation is running — a sleeping body
            // has frozen vertices so the bounds cannot change.
            if (!_physicsCurrentlySleeping)
                softMesh.RecalculateBounds();
        }

        // ─── Outline ──────────────────────────────────────────────────────────────

        private void InitOutlineRenderer()
        {
            if (outlineRenderer == null)
            {
                GameObject lineObj = new GameObject("SoftBody_Outline");
                lineObj.transform.SetParent(transform);
                lineObj.transform.localPosition = Vector3.zero;
                outlineRenderer = lineObj.AddComponent<LineRenderer>();
            }

            _outlineContourOffsets = null; // Re-Setup also picks up edits to the source sprite's physics shape.
            RefreshOutline();
        }

        /// <summary>Refreshes the assigned LineRenderer from the current ring pose.</summary>
        public void RefreshOutline()
        {
            if (enableOutline)
                UpdateOutline();
        }

        private Sprite _outlineSourceSprite;
        private Vector2[] _outlineContourOffsets;
        private Vector3[] _outlineLocalRing;
        private int _outlineCachedSubdivisions;
        private float _outlineCachedTension;

        private void UpdateOutline()
        {
            if (outlineRenderer == null || physicsPoints == null || physicsPoints.Length < 3) return;

            int ringCount = physicsPoints.Length;
            int subdivisions = Mathf.Max(1, outlineSubdivisions);
            int sampleCount = ringCount * subdivisions;
            Sprite sprite = useSpriteSilhouette ? GetComponent<SpriteRenderer>()?.sprite : null;
            if (_outlineContourOffsets == null || _outlineLocalRing.Length != ringCount ||
                _outlineCachedSubdivisions != subdivisions || _outlineCachedTension != catmullRomTension ||
                _outlineSourceSprite != sprite)
            {
                // The ring and outline use the same arc-length origin and winding. The dimensionless
                // offsets inherit outline scale, centroid, and offset from the live ring positions.
                Vector2[] contour = sprite != null && sprite.GetPhysicsOutlineCount() > 0
                    ? SampleSpriteOutline(sprite, sampleCount)
                    : null;
                _outlineContourOffsets = SoftBodyOutlineCurve.Bake(contour, ringCount, subdivisions, catmullRomTension);
                _outlineLocalRing = new Vector3[ringCount];
                outlinePoints = new Vector3[sampleCount + 1];
                _outlineSourceSprite = sprite;
                _outlineCachedSubdivisions = subdivisions;
                _outlineCachedTension = catmullRomTension;
            }

            Matrix4x4 worldToLocal = transform.worldToLocalMatrix;
            Matrix4x4 localToWorld = transform.localToWorldMatrix;
            for (int i = 0; i < ringCount; i++)
            {
                if (physicsPoints[i] == null) return;
                _outlineLocalRing[i] = worldToLocal.MultiplyPoint3x4(physicsPoints[i].transform.position);
            }

            for (int i = 0; i < ringCount; i++)
            {
                SoftBodyOutlineCurve.WriteSegment(_outlineLocalRing[(i + ringCount - 1) % ringCount],
                    _outlineLocalRing[i], _outlineLocalRing[(i + 1) % ringCount], _outlineLocalRing[(i + 2) % ringCount],
                    _outlineContourOffsets, i, subdivisions, catmullRomTension, localToWorld, outlinePoints);
            }

            outlinePoints[sampleCount] = outlinePoints[0];
            if (!outlineRenderer.useWorldSpace) outlineRenderer.useWorldSpace = true;
            if (outlineRenderer.loop) outlineRenderer.loop = false;
            if (outlineRenderer.positionCount != outlinePoints.Length)
                outlineRenderer.positionCount = outlinePoints.Length;
            outlineRenderer.SetPositions(outlinePoints);
        }

        /// <summary>
        /// Rotates a 2D vector (preserving the z component) by <paramref name="angleRad"/> radians
        /// in the XY plane using a standard 2D rotation matrix.
        ///
        /// Used by the tangent-rotation deformation path to pivot baked vertex offsets with their
        /// ring-segment orientation each frame, closely mimicking the rotation contribution of a
        /// Linear Blend Skinning bone matrix without requiring the ring point Rigidbody2D to rotate.
        /// </summary>
        [System.Runtime.CompilerServices.MethodImpl(
            System.Runtime.CompilerServices.MethodImplOptions.AggressiveInlining)]
        private static Vector3 Rotate2D(Vector3 v, float angleRad)
        {
            float cos = Mathf.Cos(angleRad);
            float sin = Mathf.Sin(angleRad);
            return new Vector3(cos * v.x - sin * v.y, sin * v.x + cos * v.y, v.z);
        }

        // ─── Morph Bounds ─────────────────────────────────────────────────────────

        /// <summary>
        /// Builds the continuous sprite-derived contour and seeds per-point last-good local caches.
        /// The contour follows live rest anchors; cached fallback positions travel with the character.
        /// </summary>
        private void BuildMorphBoundaries()
        {
            if (_localSpawnPositions == null || _localSpawnPositions.Length == 0) return;

            int n = _localSpawnPositions.Length;

            BuildMorphOutline(_localSpawnPositions);

            // Seed the per-point cache from current live positions so the first UpdateMorphBounds
            // call does not immediately flag everything as out-of-bounds.
            // _lastGoodLocalPositions = current physics point position (centroid-relative local).
            // _pointOutOfMorphBounds  = all false — everything is in-bounds right now by definition.
            _lastGoodLocalPositions = new Vector2[n];
            _pointOutOfMorphBounds = new bool[n];
            for (int i = 0; i < n; i++)
            {
                // Seed from the PHYSICS point's current position — this is where the mesh actually
                // is right now, so it is trivially "in bounds" and won't cause a first-frame snap.
                if (physicsPoints != null && physicsPoints[i] != null)
                    _lastGoodLocalPositions[i] = (Vector2)transform.InverseTransformPoint(physicsPoints[i].transform.position) - _outlineCentroid;
                else if (restPoints != null && i < restPoints.Length && restPoints[i] != null)
                    _lastGoodLocalPositions[i] = (Vector2)transform.InverseTransformPoint(restPoints[i].transform.position) - _outlineCentroid;
                else
                    _lastGoodLocalPositions[i] = _localSpawnPositions[i];
                _pointOutOfMorphBounds[i] = false;
            }

            // Seed morph-bounds state for interior lattice points (if lattice is active).
            if (enableInteriorLattice && _latticePoints != null && _latticePoints.Length > 0)
            {
                int ln = _latticePoints.Length;
                _latticeLastGoodLocalPositions = new Vector2[ln];
                _latticePointOutOfMorphBounds  = new bool[ln];
                for (int i = 0; i < ln; i++)
                {
                    // Prefer the lattice REST anchor (bone-driven) for the seed so the first-frame
                    // "last good" position already reflects the current bone pose.
                    // Use Rigidbody2D.position for lattice rest anchors — same reason as ring points:
                    // MovePosition updates rb.position before Update, transform.position lags.
                    if (useBoneTracking && _latticeRestPoints != null && i < _latticeRestPoints.Length && _latticeRestPoints[i] != null)
                        _latticeLastGoodLocalPositions[i] = (Vector2)transform.InverseTransformPoint(_latticeRestPoints[i].transform.position) - _outlineCentroid;
                    else if (_latticePoints[i] != null)
                        _latticeLastGoodLocalPositions[i] = (Vector2)transform.InverseTransformPoint(_latticePoints[i].transform.position) - _outlineCentroid;
                    else
                        _latticeLastGoodLocalPositions[i] = Vector2.zero;
                    _latticePointOutOfMorphBounds[i] = false;
                }
            }
            else
            {
                _latticeLastGoodLocalPositions = null;
                _latticePointOutOfMorphBounds  = null;
            }

            // Defer auto-calibration of morphPointRadius to the first UpdateMorphBounds call.
            // At Build time the bones may not yet be in their animated pose and springs have had
            // zero frames to settle, so current distances are useless for calibration.
            // UpdateMorphBounds will measure real live distances on its first execution instead.
            _morphBoundsNeedsCalibration = (morphBoundsMode == MorphBoundsMode.PerPointRadius);
        }

        /// <summary>
        /// Called every Update (before the mesh/spline) when Morph Bounds is active.
        /// Determines whether each ring/lattice point is within its allowed zone and sets
        /// _pointOutOfMorphBounds accordingly.  DeformMesh/UpdateSpriteShape read this flag
        /// and, when true, read the rest anchor world position LIVE rather than using a cache.
        ///
        /// For PerPointRadius + bone tracking the check is a plain world-space distance from
        /// the rest body — no local-space coordinate conversion, no cached "last good" position.
        /// This means the constraint zone is literally centred on the rest anchor every frame.
        ///
        /// For the non-bone PerPointRadius and SpriteOutline modes _lastGoodLocalPositions is
        /// still maintained as a centroid-relative fallback for DeformMesh.
        /// </summary>
        private void UpdateMorphBounds()
        {
            float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));

            // ── Deferred auto-calibration (first call only) ───────────────────────
            // Runs on the first UpdateMorphBounds frame so bones are in their live animated
            // pose and springs have had at least one FixedUpdate to start converging.
            // Sets radius/offsets to max(current value, largest live physics-to-rest distance × 1.2)
            // so morph bounds never immediately clamp a naturally jiggling soft body.
            if (_morphBoundsNeedsCalibration && restPoints != null && physicsPoints != null)
            {
                float maxDist = 0f;
                for (int i = 0; i < pointCount; i++)
                {
                    if (physicsPoints[i] == null) continue;
                    if (restPoints[i] == null) continue;
                    float d = Vector2.Distance(physicsPoints[i].transform.position,
                                               restPoints[i].transform.position) / worldScale;
                    if (d > maxDist) maxDist = d;
                }
                float calibrated = maxDist * MorphRadiusCalibrationMultiplier;
                if (morphBoundsMode == MorphBoundsMode.PerPointRadius && calibrated > morphPointRadius)
                    morphPointRadius = calibrated;
                _morphBoundsNeedsCalibration = false;
            }

            float worldRadius = morphPointRadius * worldScale;
            Vector2 centroid = _outlineCentroid;
            if (morphBoundsMode == MorphBoundsMode.SpriteOutline)
            {
                if (_morphSourceOutline == null) BuildMorphOutline(_localSpawnPositions);
                RefreshMorphOutline(_localSpawnPositions, true);
            }

            // SpriteOutline always uses the shared silhouette, even when rest anchors exist.
            // PerPointRadius retains independent circles around each live rest anchor.
            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null) continue;

                bool hasRestPoint = restPoints != null
                    && i < restPoints.Length
                    && restPoints[i] != null;

                bool inBounds;

                Vector2 localPos = (Vector2)transform.InverseTransformPoint(
                    physicsPoints[i].transform.position) - centroid;
                if (morphBoundsMode == MorphBoundsMode.SpriteOutline)
                {
                    inBounds = IsWithinMorphOutline(localPos, false);
                }
                else if (hasRestPoint)
                {
                    inBounds = Vector2.Distance(physicsPoints[i].transform.position,
                        restPoints[i].transform.position) <= worldRadius;
                }
                else
                {
                    inBounds = (localPos - _localSpawnPositions[i]).sqrMagnitude
                        <= morphPointRadius * morphPointRadius;
                }
                if (inBounds) _lastGoodLocalPositions[i] = localPos;

                _pointOutOfMorphBounds[i] = !inBounds;
            }

            // ── Lattice points ────────────────────────────────────────────────────
            if (!enableInteriorLattice
                || _latticeBodies == null
                || _latticeLastGoodLocalPositions == null
                || _latticePointOutOfMorphBounds == null) return;

            for (int i = 0; i < _latticeBodies.Length; i++)
            {
                if (_latticeBodies[i] == null) continue;

                bool hasLatticeRest = _latticeRestPoints != null
                    && i < _latticeRestPoints.Length
                    && _latticeRestPoints[i] != null;

                bool inBounds;

                Vector2 localPos = (Vector2)transform.InverseTransformPoint(
                    _latticeBodies[i].position) - centroid;
                if (morphBoundsMode == MorphBoundsMode.SpriteOutline)
                {
                    // Interior handles are valid throughout the body, not just its outline band.
                    inBounds = IsWithinMorphOutline(localPos, true);
                }
                else if (hasLatticeRest)
                {
                    inBounds = Vector2.Distance(_latticeBodies[i].position,
                        _latticeRestPoints[i].transform.position) <= worldRadius;
                }
                else
                {
                    Vector2 restLocal = (_latticeLocalRestPositions != null
                        && i < _latticeLocalRestPositions.Length)
                        ? _latticeLocalRestPositions[i] : localPos;
                    inBounds = (localPos - restLocal).sqrMagnitude
                        <= morphPointRadius * morphPointRadius;
                }
                if (inBounds) _latticeLastGoodLocalPositions[i] = localPos;

                _latticePointOutOfMorphBounds[i] = !inBounds;
            }
        }

        /// <summary>
        /// Ray-casting point-in-polygon test. Works for both convex and concave simple polygons.
        /// Returns true when <paramref name="point"/> is strictly inside <paramref name="polygon"/>.
        /// </summary>
        private static bool IsInsidePolygon(Vector2 point, Vector2[] polygon)
        {
            bool inside = false;
            int n = polygon.Length;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                if (((polygon[i].y > point.y) != (polygon[j].y > point.y)) &&
                    (point.x < (polygon[j].x - polygon[i].x) * (point.y - polygon[i].y)
                               / (polygon[j].y - polygon[i].y) + polygon[i].x))
                    inside = !inside;
            }
            return inside;
        }

        // SpriteOutline gizmos are generated from the shared signed-distance field in the partial.
        public int GetPointIndexClosestToDirection(Vector2 worldDirection)
        {
            if (!isSetup || physicsPoints == null) return 0;

            int best = 0;
            float bestDot = float.MinValue;
            Vector2 centre = transform.position;

            for (int i = 0; i < pointCount; i++)
            {
                Vector2 toPoint = ((Vector2)physicsPoints[i].transform.position - centre).normalized;
                float dot = Vector2.Dot(toPoint, worldDirection);
                if (dot > bestDot) { bestDot = dot; best = i; }
            }

            return best;
        }

        /// <summary>
        /// Applies an outward force to the ring point at the given index.
        /// </summary>
        public void PushPoint(int pointIndex, float force, ForceMode2D mode = ForceMode2D.Force)
        {
            if (!isSetup || pointBodies == null) return;

            pointIndex = Mathf.Clamp(pointIndex, 0, pointCount - 1);
            Vector2 centre = transform.position;
            Vector2 outDir = ((Vector2)physicsPoints[pointIndex].transform.position - centre).normalized;
            pointBodies[pointIndex].AddForce(outDir * force, mode);
        }

        /// <summary>
        /// Applies an outward force to the ring point nearest to the given world-space direction.
        /// </summary>
        public void PushPointInDirection(Vector2 worldDirection, float force, ForceMode2D mode = ForceMode2D.Force)
        {
            PushPoint(GetPointIndexClosestToDirection(worldDirection), force, mode);
        }

        /// <summary>
        /// Holds a ring point extended outward for the given duration by repeatedly applying
        /// an outward force each FixedUpdate, then releases it.
        /// </summary>
        public void ExtendPoint(int pointIndex, float force, float duration)
        {
            if (!isSetup || pointBodies == null) return;
            pointIndex = Mathf.Clamp(pointIndex, 0, pointCount - 1);
            StartCoroutine(ExtendPointRoutine(pointIndex, force, duration));
        }

        /// <summary>
        /// Extends the ring point nearest to the given world-space direction.
        /// </summary>
        public void ExtendPointInDirection(Vector2 worldDirection, float force, float duration)
        {
            ExtendPoint(GetPointIndexClosestToDirection(worldDirection), force, duration);
        }

        private IEnumerator ExtendPointRoutine(int index, float force, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                yield return new WaitForFixedUpdate();
                elapsed += Time.fixedDeltaTime;
                if (pointBodies == null || pointBodies[index] == null) yield break;

                Vector2 centre = transform.position;
                Vector2 outDir = ((Vector2)physicsPoints[index].transform.position - centre).normalized;
                pointBodies[index].AddForce(outDir * force, ForceMode2D.Force);
            }
        }

        // ─── Gizmos ───────────────────────────────────────────────────────────────

        /// <summary>
        /// Returns world-space ring positions for gizmo drawing without touching runtime state.
        /// Mirrors ResolveSpawnPositions() exactly — silhouette path when enabled and a physics
        /// shape exists, circular fallback otherwise — then converts each local position to world
        /// space via TransformPoint so scale, rotation and position are all baked in correctly.
        /// outlineScale and outlineOffset are applied identically to ResolveSpawnPositions() so the
        /// yellow gizmo always matches where points will actually land after Setup().
        /// </summary>
        private Vector3[] ResolveGizmoWorldPositions()
        {
            Vector2[] local;
            Vector2 centroid = Vector2.zero;

            if (useSpriteSilhouette)
            {
                var sr = GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null && sr.sprite.GetPhysicsOutlineCount() > 0)
                {
                    // Sample raw pivot-relative positions then subtract centroid, exactly mirroring
                    // ResolveSpawnPositions. This puts local[] in centroid-relative space so that
                    // outlineScale contracts around the shape's own centroid (not the pivot) and
                    // outlineOffset shifts within centroid-relative space — identical to spawn path.
                    local = SampleSpriteOutline(sr.sprite, pointCount);
                    foreach (var p in local) centroid += p;
                    centroid /= local.Length;
                    for (int i = 0; i < local.Length; i++)
                        local[i] -= centroid;
                }
                else
                {
                    local = CircularSpawnPositions();
                }
            }
            else
            {
                local = CircularSpawnPositions();
            }

            // Apply scale and offset in centroid-relative space (mirrors ResolveSpawnPositions).
            if (!Mathf.Approximately(outlineScale, 1f) || outlineOffset != Vector2.zero)
            {
                for (int i = 0; i < local.Length; i++)
                    local[i] = local[i] * outlineScale + outlineOffset;
            }

            // Convert centroid-relative → pivot-relative → world, mirroring SpawnLocalToWorld.
            var world = new Vector3[local.Length];
            for (int i = 0; i < local.Length; i++)
            {
                Vector2 pivotLocal = local[i] + centroid;
                world[i] = transform.TransformPoint(new Vector3(pivotLocal.x, pivotLocal.y, 0f));
            }

            return world;
        }

        private void OnDrawGizmos()
        {
            if (!showGizmos) return;

            if (isSetup && physicsPoints != null && physicsPoints.Length >= pointCount)
            {
#if UNITY_EDITOR
                // ── Sleep-state debug overlay (Play Mode only) ────────────────────
                // Draws a filled semi-transparent polygon (or circle) over the body
                // so you can see at a glance which bodies are active vs sleeping.
                // Only shown when physics sleep is enabled and the game is running.
                if (Application.isPlaying && enablePhysicsSleep)
                {
                    Color overlayColor = _physicsCurrentlySleeping
                        ? new Color(1.00f, 0.20f, 0.10f, 0.35f)   // red = sleeping
                        : new Color(0.15f, 1.00f, 0.30f, 0.30f);  // green = active

                    // Collect live ring-point world positions for a convex fill.
                    // Gizmos are rendered in world space so we read directly from transforms.
                    var polyPts = new System.Collections.Generic.List<Vector3>(pointCount);
                    for (int i = 0; i < pointCount; i++)
                    {
                        if (physicsPoints[i] != null)
                            polyPts.Add(physicsPoints[i].transform.position);
                    }

                    UnityEditor.Handles.color = overlayColor;

                    if (polyPts.Count >= 3)
                    {
                        // Filled polygon that follows the actual deformed ring shape.
                        UnityEditor.Handles.DrawAAConvexPolygon(polyPts.ToArray());

                        // Solid border line for extra clarity.
                        Color borderColor = _physicsCurrentlySleeping
                            ? new Color(1.00f, 0.25f, 0.10f, 0.85f)
                            : new Color(0.20f, 1.00f, 0.35f, 0.80f);
                        UnityEditor.Handles.color = borderColor;
                        for (int i = 0; i < polyPts.Count; i++)
                            UnityEditor.Handles.DrawLine(polyPts[i], polyPts[(i + 1) % polyPts.Count], 2.5f);
                    }
                    else
                    {
                        // Fallback: filled disc encompassing the body.
                        float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
                        UnityEditor.Handles.DrawSolidDisc(transform.position, Vector3.back, bodyRadius * worldScale * 1.1f);
                    }
                }
#endif
                // ── Ring outline: points and connecting edges ─────────────────────
                for (int i = 0; i < pointCount; i++)
                {
                    if (physicsPoints[i] == null) continue;

                    bool frozen = IsPointFrozen(i, pointCount);
                    bool nextFrozen = IsPointFrozen((i + 1) % pointCount, pointCount);

                    // Point disc: cyan = soft, white = frozen.
                    Gizmos.color = frozen ? Color.white : Color.cyan;
                    Gizmos.DrawSphere(physicsPoints[i].transform.position, pointRadius);

                    // Edge: colour driven by the state of both endpoints.
                    int next = (i + 1) % pointCount;
                    if (physicsPoints[next] == null) continue;
                    Gizmos.color = (frozen || nextFrozen) ? Color.white : Color.cyan;
                    Gizmos.DrawLine(physicsPoints[i].transform.position,
                                    physicsPoints[next].transform.position);
                }

                // ── Ring-offset origin marker ─────────────────────────────────────
                if (usePartialSoftBody && useRestPositionSprings)
                {
                    int originIdx = Mathf.RoundToInt(partialRingOffset * pointCount) % pointCount;
                    if (physicsPoints[originIdx] != null)
                    {
                        Gizmos.color = Color.magenta;
                        Gizmos.DrawSphere(physicsPoints[originIdx].transform.position, pointRadius * 1.6f);
                    }
                }
                if (enableChainLinks && chainLinks != null)
                {
                    Gizmos.color = new Color(1f, 0.6f, 0f, 0.8f);
                    for (int i = 0; i < pointCount; i++)
                    {
                        if (chainLinks[i] == null || physicsPoints[i] == null) continue;
                        int next = (i + 1) % pointCount;
                        if (physicsPoints[next] != null)
                            Gizmos.DrawLine(physicsPoints[i].transform.position,
                                            physicsPoints[next].transform.position);
                    }
                }

                // ── Centre point gizmo ────────────────────────────────────────────
                if (enableCentrePoint && centrePointObject != null)
                {
                    // Floating centre body position
                    Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.9f);
                    Gizmos.DrawWireSphere(centrePointObject.transform.position, pointRadius * 1.4f);

                    // Push collider boundary
                    if (centrePushCollider)
                    {
                        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.5f);
                        Gizmos.DrawWireSphere(centrePointObject.transform.position, centreColliderRadius);
                    }

                    // Spokes from centre to ring points
                    Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.35f);
                    foreach (var pt in physicsPoints)
                    {
                        if (pt != null)
                            Gizmos.DrawLine(centrePointObject.transform.position, pt.transform.position);
                    }
                }

                // ── Auto-repair boundary circle ───────────────────────────────────
                if (enableAutoRepair)
                {
                    float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
                    float escapeRadius = repairEscapeMultiplier * bodyRadius * worldScale;
                    Gizmos.color = new Color(1f, 0.5f, 0f, 0.7f);
                    DrawGizmoCircle(SpawnLocalToWorld(Vector2.zero), escapeRadius, 48);
                }

                // ── Morph Bounds polygons ─────────────────────────────────────────
                if (enableMorphBounds && _localSpawnPositions != null)
                {
                    float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));

                    if (morphBoundsMode == MorphBoundsMode.PerPointRadius)
                    {
                        // Per-point drawable radius circles centred on each rest point's CURRENT position.
                        // When bone tracking is active the rest anchor has moved with the bone, so we read
                        // its live world position instead of the baked spawn position.
                        for (int i = 0; i < _localSpawnPositions.Length; i++)
                        {
                            // Always centre on the rest point's live world position when available.
                            // restPoints are parented in the hierarchy so transform.position is always current.
                            // Fall back to baked spawn position only when no rest points exist.
                            Vector3 restWorld = (restPoints != null && i < restPoints.Length && restPoints[i] != null)
                                ? (Vector3)restPoints[i].transform.position
                                : SpawnLocalToWorld(_localSpawnPositions[i]);

                            bool oob = _pointOutOfMorphBounds != null && i < _pointOutOfMorphBounds.Length && _pointOutOfMorphBounds[i];
                            // Circle colour: yellow = in bounds, red = currently clamped.
                            Gizmos.color = oob ? new Color(1f, 0.15f, 0.15f, 0.9f) : new Color(1f, 0.85f, 0f, 0.6f);
                            DrawGizmoCircle(restWorld, morphPointRadius * worldScale, 20);

                            // Also mark the clamped physics point itself in red.
                            if (oob && physicsPoints != null && i < physicsPoints.Length && physicsPoints[i] != null)
                            {
                                Gizmos.color = Color.red;
                                Gizmos.DrawWireSphere(physicsPoints[i].transform.position, pointRadius * 1.8f);
                            }
                        }
                    }
                    else // SpriteOutline
                    {
                        if (_morphSourceOutline == null) BuildMorphOutline(_localSpawnPositions);
                        RefreshMorphOutline(_localSpawnPositions, true);
                        DrawMorphOutlineContours();
                        if (_pointOutOfMorphBounds != null && physicsPoints != null)
                        {
                            Gizmos.color = Color.red;
                            for (int i = 0; i < _pointOutOfMorphBounds.Length && i < physicsPoints.Length; i++)
                            {
                                if (_pointOutOfMorphBounds[i] && physicsPoints[i] != null)
                                    Gizmos.DrawWireSphere(physicsPoints[i].transform.position, pointRadius * 1.8f);
                            }
                        }
                    }
                }
            }
            else
            {
                // ── Edit-mode preview ─────────────────────────────────────────────
                Vector3[] previewWorld = ResolveGizmoWorldPositions();
                if (previewWorld == null || previewWorld.Length == 0) return;

                int n = previewWorld.Length;
                float worldPointR = pointRadius * Mathf.Abs(transform.lossyScale.x);

                // ── Ring outline ──────────────────────────────────────────────────
                for (int i = 0; i < n; i++)
                {
                    bool frozen = IsPointFrozen(i, n);
                    bool nextFrozen = IsPointFrozen((i + 1) % n, n);

                    // Point disc: cyan/yellow = soft, white = frozen.
                    Gizmos.color = frozen
                        ? new Color(1f, 1f, 1f, 0.9f)
                        : new Color(1f, 1f, 0f, 0.9f);
                    Gizmos.DrawSphere(previewWorld[i], worldPointR);

                    // Edge connecting this point to the next — completes the ring outline.
                    Gizmos.color = (frozen || nextFrozen)
                        ? new Color(1f, 1f, 1f, 0.8f)
                        : new Color(0.4f, 1f, 0.4f, 0.8f);
                    Gizmos.DrawLine(previewWorld[i], previewWorld[(i + 1) % n]);
                }

                // ── Ring-offset origin marker ─────────────────────────────────────
                // Solid magenta sphere at the point that counts as "index 0".
                if (usePartialSoftBody && useRestPositionSprings)
                {
                    int originIdx = Mathf.RoundToInt(partialRingOffset * n) % n;
                    Gizmos.color = Color.magenta;
                    Gizmos.DrawSphere(previewWorld[originIdx], worldPointR * 1.6f);
                }

                // ── Chain link preview ────────────────────────────────────────────
                if (enableChainLinks)
                {
                    Gizmos.color = new Color(1f, 0.6f, 0f, 0.6f);
                    for (int i = 0; i < n; i++)
                        Gizmos.DrawLine(previewWorld[i], previewWorld[(i + 1) % n]);
                }

                // ── Centre point preview ──────────────────────────────────────────
                if (enableCentrePoint)
                {
                    // Push collider boundary at the body's world centre
                    if (centrePushCollider)
                    {
                        float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
                        Gizmos.color = new Color(0.3f, 0.6f, 1f, 0.5f);
                        DrawGizmoCircle(transform.position, centreColliderRadius * worldScale, 32);
                    }

                    // Spokes from centre to preview ring points
                    Gizmos.color = new Color(0.5f, 0.8f, 1f, 0.3f);
                    foreach (var wp in previewWorld)
                        Gizmos.DrawLine(transform.position, wp);
                }

                // ── Auto-repair boundary preview ──────────────────────────────────
                if (enableAutoRepair)
                {
                    float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
                    float escapeRadius = repairEscapeMultiplier * bodyRadius * worldScale;
                    Gizmos.color = new Color(1f, 0.5f, 0f, 0.5f);
                    DrawGizmoCircle(SpawnLocalToWorld(Vector2.zero), escapeRadius, 48);
                }

                // ── Morph Bounds preview polygons ─────────────────────────────────
                if (enableMorphBounds)
                {
                    float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));

                    if (morphBoundsMode == MorphBoundsMode.PerPointRadius)
                    {
                        // Small yellow circles at each preview ring point position.
                        Gizmos.color = new Color(1f, 0.85f, 0f, 0.55f);
                        foreach (Vector3 wp in previewWorld)
                            DrawGizmoCircle(wp, morphPointRadius * worldScale, 20);
                    }
                    else // SpriteOutline
                    {
                        // Rebuild from current settings so the edit-mode preview updates immediately.
                        Vector2[] previewSpawnPositions = ResolveSpawnPositions();
                        BuildMorphOutline(previewSpawnPositions);
                        DrawMorphOutlineContours();
                    }
                }
            }

            // ── Interior Lattice gizmos ───────────────────────────────────────────
            OnDrawGizmosLattice();
            // Influence-map overlay is drawn via Handles in OnSceneGUI (editor only).
        }

        /// <summary>Draws a wire circle in the Scene view using Gizmos.DrawLine segments.</summary>
        private static void DrawGizmoCircle(Vector3 centre, float radius, int segments)
        {
            float step = Mathf.PI * 2f / segments;
            Vector3 prev = centre + new Vector3(radius, 0f, 0f);
            for (int i = 1; i <= segments; i++)
            {
                float angle = i * step;
                Vector3 next = centre + new Vector3(Mathf.Cos(angle) * radius, Mathf.Sin(angle) * radius, 0f);
                Gizmos.DrawLine(prev, next);
                prev = next;
            }
        }
    }

    // ═════════════════════════════════════════════════════════════════════════════
    // Visibility Proxy — defined in SoftBodyVisibilityProxy.cs (own file required
    // so Unity can resolve the MonoBehaviour script reference). Do not move the
    // class back into this file or it will appear as "Missing Script" in prefabs.
    // ═════════════════════════════════════════════════════════════════════════════

#if UNITY_EDITOR
    // ─────────────────────────────────────────────────────────────────────────────
    // Prefab Save Guard
    // ─────────────────────────────────────────────────────────────────────────────
    // SoftBodyVisibilityProxy is a runtime-only component added by Setup() and
    // destroyed by Cleanup(). If the user applies changes to a prefab while the
    // soft body is active in the scene, Unity tries to serialise the proxy into
    // the prefab asset and rejects it with "missing script on SoftBody_Mesh".
    //
    // Fix: hook PrefabUtility.prefabInstanceApplying which fires BEFORE Unity
    // copies the scene instance into the asset. At that point we destroy the proxy
    // on the SCENE instance so it is never included in the serialised prefab.
    // We also guard via AssetModificationProcessor.OnWillSaveAssets as a second
    // line of defence (handles manual prefab saves / drag-to-project-window).
    // ─────────────────────────────────────────────────────────────────────────────

    [UnityEditor.InitializeOnLoad]
    internal static class SoftBodyPrefabSaveGuard
    {
        static SoftBodyPrefabSaveGuard()
        {
            // Primary guard: fires before the scene instance is applied to the prefab asset.
            // instanceRoot is the live scene GameObject — strip the proxy here so it is
            // never serialised into the prefab.
            UnityEditor.PrefabUtility.prefabInstanceApplying += OnPrefabInstanceApplying;
        }

        private static void OnPrefabInstanceApplying(UnityEngine.GameObject instanceRoot)
        {
            if (instanceRoot == null) return;
            StripProxiesFrom(instanceRoot, allowDestroyingAssets: false);
        }

        /// <summary>
        /// Secondary guard via AssetModificationProcessor — catches saves that do not
        /// go through ApplyPrefabInstance (e.g. dragging a GameObject to the Project window
        /// to create a new prefab asset, or Ctrl+S while in Prefab Mode).
        /// </summary>
        internal sealed class AssetSaveProcessor : UnityEditor.AssetModificationProcessor
        {
            private static string[] OnWillSaveAssets(string[] paths)
            {
                foreach (string path in paths)
                {
                    if (!path.EndsWith(".prefab", System.StringComparison.OrdinalIgnoreCase))
                        continue;

                    // When saving a prefab asset that is open in Prefab Mode, the prefab root
                    // is accessible through PrefabStageUtility; strip proxies from it directly.
                    var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
                    if (stage != null && stage.assetPath == path)
                    {
                        StripProxiesFrom(stage.prefabContentsRoot, allowDestroyingAssets: false);
                        continue;
                    }

                    // Fallback: load the prefab asset from disk and strip any proxies that
                    // were baked into it in a previous (failed) save attempt.
                    var asset = UnityEditor.AssetDatabase.LoadAssetAtPath<UnityEngine.GameObject>(path);
                    if (asset == null) continue;
                    StripProxiesFrom(asset, allowDestroyingAssets: true);
                }
                return paths;
            }
        }

        private static void StripProxiesFrom(UnityEngine.GameObject root, bool allowDestroyingAssets)
        {
            var proxies = root.GetComponentsInChildren<SoftBodyVisibilityProxy>(includeInactive: true);
            foreach (var proxy in proxies)
                UnityEngine.Object.DestroyImmediate(proxy, allowDestroyingAssets);
        }
    }
#endif

} // namespace RoundBoxGames.SpriteSoftBody2D

// ═════════════════════════════════════════════════════════════════════════════
//  EXPERIMENTAL — Interior Lattice
//
//  Self-contained partial class that adds optional internal physics points
//  arranged in concentric rings and connected in a web-like grid to the outer
//  ring.  This code is intentionally isolated at the bottom of the file so it
//  can be deleted as a single block without touching anything above.
//
//  HOW TO REMOVE: delete everything from this comment to the end of the file.
//
//  Performance note: each inner ring adds ~ringCount × innerRingCount
//  Rigidbody2Ds and a matching number of SpringJoint2Ds.  A 24-point outer ring
//  with 2 inner rings (12 and 6 points) creates 42 extra physics bodies and
//  ~126 extra springs — roughly 3× the joint budget.  Test carefully.
// ═════════════════════════════════════════════════════════════════════════════

namespace RoundBoxGames.SpriteSoftBody2D
{
    public partial class SpriteSoftBody2D
    {
        // ── Lattice serialized fields ─────────────────────────────────────────────

        [Header("Interior Lattice (Experimental)")]
        [SerializeField, Tooltip(
            "EXPERIMENTAL — Spawns one or more concentric rings of physics points inside the body " +
            "and connects them to each other and to the outer ring with springs, creating a web-like " +
            "internal scaffolding.\n\n" +
            "Intended to improve ripple propagation by giving the wave a volumetric path through " +
            "the body interior, rather than only around the outer ring.\n\n" +
            "WARNING: significantly increases physics cost. Each inner ring multiplies the joint " +
            "count by approximately 3×. Enable, tune, test — and disable if performance drops " +
            "below your budget.\n\n" +
            "Requires Re-Setup. Remove this entire feature by deleting the Experimental block " +
            "at the bottom of SpriteSoftBody2D.cs.")]
        private bool enableInteriorLattice = false;

        /// <summary>How interior lattice physics points are arranged inside the body.</summary>
        public enum LatticeArrangement
        {
            /// <summary>Concentric rings that conform to the sprite's outline shape. Best for round or organic sprites.</summary>
            Radial,
            /// <summary>Uniform Cartesian grid clipped to the sprite outline. Best for rectangular or boxy shapes.</summary>
            UniformGrid,
            /// <summary>One physics point per sprite mesh vertex that falls inside the inset boundary. Maximum fidelity for rigged, complex-silhouette sprites.</summary>
            SkinnedMeshVertices,
        }

        [SerializeField, Tooltip(
            "Radial — concentric rings shrunk from the sprite outline inward. Naturally conforms to the " +
            "body shape. Best for round, organic, or blob-like sprites.\n\n" +
            "Uniform Grid — Cartesian grid clipped to the sprite outline. Gives even interior point " +
            "density and deforms more predictably for rectangular or boxy shapes such as water pools, " +
            "blocks, or pillows.\n\n" +
            "Skinned Mesh Vertices — places one physics point on every sprite mesh vertex that falls " +
            "inside the inset boundary. Point positions exactly match the mesh triangulation, making " +
            "it ideal for rigged SpriteSkin characters whose mesh vertices are already authored to " +
            "follow the silhouette. Adjust Lattice Inset to control which vertices are included.\n\n" +
            "Requires Re-Setup.")]
        private LatticeArrangement latticeArrangement = LatticeArrangement.Radial;

        [SerializeField, Range(1, 3), Tooltip(
            "Radial arrangement only — number of concentric inner rings.\n\n" +
            "1 = one ring at 50% radius (light web, ~×2 joints).\n" +
            "2 = rings at 66% and 33% radius (medium web, ~×3 joints).\n" +
            "3 = rings at 75%, 50%, 25% radius (dense web, ~×4 joints).\n" +
            "Start with 1 — add more only if the ripple benefit justifies the cost.")]
        private int latticeRingCount = 1;

        [SerializeField, Range(0f, 2f), Tooltip(
            "Spring frequency for lattice springs (ring↔ring and ring↔outer) as a multiplier " +
            "of the main Frequency.\n\n" +
            "1.0 = same stiffness as neighbour springs.\n" +
            "0.5 = softer lattice (more ripple-friendly, less shape-retaining).\n" +
            "Recommended: 0.4–0.8.")]
        private float latticeFrequencyScale = 0.6f;

        [SerializeField, Range(0f, 1f), Tooltip(
            "Damping ratio for lattice springs. Recommended: match main Damping Ratio (0.3–0.7).")]
        private float latticeDampingRatio = 0.5f;

        [SerializeField, Tooltip(
            "Mass of each interior lattice Rigidbody2D.\n\n" +
            "Keep lighter than ring point mass so interior points move freely and transmit wave " +
            "energy without overpowering the outer ring.\n" +
            "Recommended: 30–60 % of Point Mass.")]
        private float latticePointMass = 0.15f;

        [SerializeField, Range(0.005f, 0.2f), Tooltip(
            "Radius of each interior lattice point's CircleCollider2D.\n\n" +
            "Set this smaller than Point Radius so lattice bodies fit inside the outer ring without " +
            "physically overlapping it. Recommended: 50–70% of Point Radius.\n\n" +
            "Requires Re-Setup.")]
        private float latticePointRadius = 0.035f;

        [SerializeField, Range(2, 32), Tooltip(
            "Number of grid columns (X axis) for the Uniform Grid lattice.\n\n" +
            "Controls how many physics points are placed horizontally inside the sprite.\n" +
            "For wide sprites increase this; for tall sprites use a smaller value.\n\n" +
            "Requires Re-Setup.")]
        private int latticeGridResX = 8;

        [SerializeField, Range(2, 32), Tooltip(
            "Number of grid rows (Y axis) for the Uniform Grid lattice.\n\n" +
            "Controls how many physics points are placed vertically inside the sprite.\n" +
            "For tall sprites increase this; for wide flat sprites use a smaller value.\n\n" +
            "Requires Re-Setup.")]
        private int latticeGridResY = 4;

        [SerializeField, Tooltip(
            "When enabled, grid lattice points are only spawned where the sprite texture " +
            "has visible pixels (alpha ≥ threshold). Points that fall in fully transparent " +
            "regions — such as holes in a pretzel or gaps in a letter — are skipped, " +
            "reducing unnecessary physics bodies.\n\n" +
            "Requires the sprite texture to have Read/Write enabled in its Import Settings.\n\n" +
            "Requires Re-Setup.")]
        private bool latticeGridAlphaClip = true;

        [SerializeField, Range(0f, 1f), Tooltip(
            "Alpha value below which a grid point is considered to be in empty space and " +
            "is skipped when Sprite Alpha Clip is enabled.\n\n" +
            "0.1 = skip nearly-transparent pixels.\n" +
            "0.5 = skip anything less than half-opaque.\n\n" +
            "Requires Re-Setup.")]
        private float latticeGridAlphaThreshold = 0.1f;

        [SerializeField, Tooltip(
            "When enabled, each lattice point gets its own kinematic rest anchor — " +
            "a spring with distance=0 pulls it back toward its spawn position. " +
            "Gives interior lattice points shape memory independent of the outer ring. " +
            "Requires Re-Setup.")]
        private bool useLatticeRestSprings = false;

        [SerializeField, Range(0.5f, 20f), Tooltip(
            "Spring frequency for lattice rest-position springs. Higher = snappier return. " +
            "Recommended: 4–10 (softer than the outer ring to allow interior flex).")]
        private float latticeRestFrequency = 5f;

        [SerializeField, Range(0f, 1f), Tooltip(
            "Damping ratio for lattice rest-position springs. " +
            "Recommended: match main Damping Ratio (0.3–0.7).")]
        private float latticeRestDampingRatio = 0.6f;

        [SerializeField, Range(0f, 0.9f), Tooltip(
            "Pulls all lattice points inward away from the sprite outline, leaving a clear band " +
            "between the outer physics ring and the nearest lattice point.\n\n" +
            "0 = lattice fills the full interior (default).\n" +
            "0.25 = inner 75 % of the interior is used.\n" +
            "0.5 = inner 50 % only — useful for keeping lattice well away from the skin.\n\n" +
            "Radial: compresses all ring radii inward by this fraction.\n" +
            "Uniform Grid: shrinks the clipping polygon toward its centroid by this fraction.\n\n" +
            "Requires Re-Setup.")]
        private float latticeInsetFraction = 0f;

        [SerializeField, Tooltip(
            "When enabled, lattice points whose normalised radial distance from the centroid is " +
            "greater than this threshold are frozen kinematic — they follow their rest position " +
            "rigidly while inner points remain fully dynamic.\n\n" +
            "0 = all lattice points are dynamic (feature off).\n" +
            "0.5 = the outer half of the lattice is frozen.\n" +
            "1 = entire lattice frozen (not useful).\n\n" +
            "Works for both Radial and Uniform Grid arrangements. " +
            "Requires Re-Setup.")]
        private bool usePartialLattice = false;

        [SerializeField, Range(0f, 1f), Tooltip(
            "Normalised radial threshold for partial lattice freezing (0 = centre, 1 = outer edge).\n\n" +
            "Lattice points with (restPos.magnitude / outerRadius) > this value are frozen kinematic.\n" +
            "E.g. 0.6 = the outermost 40 % of the lattice interior is locked rigid.\n\n" +
            "Requires Re-Setup.")]
        private float latticeFrozenRadiusFraction = 0.6f;

        // ── Lattice paint mask (per-point frozen overrides) ───────────────────────

        /// <summary>
        /// Per-point paint-mode frozen overrides. When length matches the lattice
        /// point count, this array takes precedence over <see cref="latticeFrozenRadiusFraction"/>.
        /// Populated by the Scene-view paint tool in the custom editor.
        /// True = frozen (kinematic), false = dynamic.
        /// </summary>
        [HideInInspector, SerializeField]
        private bool[] latticePaintMask;

        // ── Lattice private state ─────────────────────────────────────────────────

        [SerializeField, HideInInspector]
        private GameObject _latticeContainer;

        // Serialized so Unity preserves direct object references across domain reloads and
        // scene loads, making the reconnect path a safety net rather than the primary recovery.
        [SerializeField, HideInInspector]
        private GameObject[] _latticePoints;       // all inner lattice points, flat array
        [SerializeField, HideInInspector]
        private Rigidbody2D[] _latticeBodies;
        [SerializeField, HideInInspector]
        private int[] _latticeRingSizes;    // how many points per inner ring
        [SerializeField, HideInInspector]
        private bool[] _latticePointFrozen;  // parallel to _latticeBodies: kinematic frozen?

        [SerializeField, HideInInspector]
        private GameObject _latticeRestContainer;
        [SerializeField, HideInInspector]
        private GameObject[] _latticeRestPoints;   // kinematic rest anchors, parallel to _latticePoints
        [SerializeField, HideInInspector]
        private Rigidbody2D[] _latticeRestBodies;
        [SerializeField, HideInInspector]
        private Vector2[] _latticeLocalRestPositions; // local-space rest positions for RecoverLattice

        // Spring cache for Flesh Feel (stiffness hardening) applied to lattice.
        // Populated during SetupLattice — each entry is the list of SpringJoint2D on that lattice point.
        private List<SpringJoint2D>[] _latticeSprings;

        // Voronoi deformation map — see BuildLatticeVertexMap() and _voronoiOwner/_voronoiOffset
        // declared alongside the mesh fields at the top of the Deformation region.
        // (The old _latticeVertexOffsets / _latticeVertexWeights 2-D arrays are no longer used.)

        // ── Lattice Setup ─────────────────────────────────────────────────────────

        /// <summary>
        /// Spawns concentric inner rings of physics points and connects them to each
        /// other and to the outer ring with springs. Called from Setup() when
        /// <see cref="enableInteriorLattice"/> is true.
        ///
        /// Each inner ring is built by scaling the sprite outline inward toward its
        /// centroid by a ring-fraction t, so the lattice conforms to the sprite shape
        /// instead of being a plain circle.  Falls back to a uniform circle only when
        /// no sprite physics outline is available (same behaviour as the outer ring).
        /// </summary>
        private void SetupLattice()
        {
            if (_localSpawnPositions == null || pointBodies == null) return;

            _latticeContainer = new GameObject("SoftBody_Lattice");
            _latticeContainer.transform.SetParent(transform);
            _latticeContainer.transform.localPosition = Vector3.zero;
            _latticeContainer.transform.localRotation = Quaternion.identity;
            _latticeContainer.transform.localScale = Vector3.one;

            if (useLatticeRestSprings)
            {
                _latticeRestContainer = new GameObject("SoftBody_LatticeRest");
                _latticeRestContainer.transform.SetParent(transform);
                _latticeRestContainer.transform.localPosition = Vector3.zero;
                _latticeRestContainer.transform.localRotation = Quaternion.identity;
                _latticeRestContainer.transform.localScale = Vector3.one;
            }

            float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
            float colliderRadius = latticePointRadius * worldScale;

            // ── Resolve the sprite outline for shaped rings ────────────────────────
            // Use the same outline the outer ring sampled, or fall back to a circle.
            // We centre it at the origin (centroid already subtracted in ResolveSpawnPositions).
            Vector2[] outerOutline = _localSpawnPositions; // already centroid-centred local positions

            if (latticeArrangement == LatticeArrangement.UniformGrid)
            {
                // ── Uniform Grid path ─────────────────────────────────────────────
                // Spawn one Rigidbody2D per grid point generated by GenerateGridInteriorPoints,
                // using the same pivot-relative polygon and iteration order as BuildInteriorGridMesh.
                // This guarantees that physicsPoint index (pointCount + i) matches mesh vertex
                // (pointCount + i) so the 1:1 mapping in BuildLatticeVertexMap is valid.
                var pivotPolygon = new Vector2[pointCount];
                for (int i = 0; i < pointCount; i++)
                    pivotPolygon[i] = _localSpawnPositions[i] + _outlineCentroid;

                // Shrink the polygon inward by the sum of the outer-ring collider radius and
                // the lattice collider radius (both equal to colliderRadius) so lattice bodies
                // cannot physically overlap the outer soft-body ring. The margin is in local
                // units (world radius divided by lossy scale).
                float localRadiusMargin = (colliderRadius * 2f) / worldScale;
                Vector2[] clippingPolygon = ShrinkPolygonByWorldUnits(
                    InsetPolygon(pivotPolygon, latticeInsetFraction), localRadiusMargin);

                List<Vector2> gridPivotPts = GenerateGridInteriorPoints(clippingPolygon);

                _latticeRingSizes = new int[] { gridPivotPts.Count }; // treat grid as a single "ring"
                var gridPoints = new List<GameObject>(gridPivotPts.Count);
                var gridBodies = new List<Rigidbody2D>(gridPivotPts.Count);
                var gridColliders = new List<CircleCollider2D>(gridPivotPts.Count);
                var gridRestPos = new List<Vector2>(gridPivotPts.Count);

                for (int i = 0; i < gridPivotPts.Count; i++)
                {
                    // gridPivotPts[i] is pivot-relative. Convert to centroid-relative for storage,
                    // then use SpawnLocalToWorld (which adds _outlineCentroid back) for world placement.
                    Vector2 centroidRelPos = gridPivotPts[i] - _outlineCentroid;
                    Vector3 worldPos = SpawnLocalToWorld(centroidRelPos);

                    GameObject lp = new GameObject($"LatticePoint_G{i}");
                    lp.transform.SetParent(_latticeContainer.transform);
                    lp.transform.position = worldPos;
                    lp.layer = pointLayer;
                    TrySetTag(lp, latticePointTag);

                    Rigidbody2D rb = lp.AddComponent<Rigidbody2D>();
                    rb.mass = latticePointMass;
                    rb.linearDamping = pointLinearDamping;
                    rb.gravityScale = pointGravityScale;
                    rb.interpolation = pointInterpolation;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                    CircleCollider2D col = lp.AddComponent<CircleCollider2D>();
                    col.radius = colliderRadius;
                    if (surfaceMaterial != null) col.sharedMaterial = surfaceMaterial;

                    gridPoints.Add(lp);
                    gridBodies.Add(rb);
                    gridColliders.Add(col);
                    gridRestPos.Add(centroidRelPos);
                }

                _latticePoints = gridPoints.ToArray();
                _latticeBodies = gridBodies.ToArray();
                _latticeLocalRestPositions = gridRestPos.ToArray();

                // ── Suppress internal collisions ──────────────────────────────────
                if (ignoreInternalCollisions)
                {
                    for (int i = 0; i < gridColliders.Count; i++)
                        for (int j = i + 1; j < gridColliders.Count; j++)
                            if (gridColliders[i] != null && gridColliders[j] != null)
                                Physics2D.IgnoreCollision(gridColliders[i], gridColliders[j], true);
                    for (int i = 0; i < gridColliders.Count; i++)
                    {
                        if (gridColliders[i] == null) continue;
                        for (int p = 0; p < pointCount; p++)
                        {
                            CircleCollider2D outerCol = physicsPoints[p].GetComponent<CircleCollider2D>();
                            if (outerCol != null)
                                Physics2D.IgnoreCollision(gridColliders[i], outerCol, true);
                        }
                    }
                }

                // ── Spawn rest anchors ─────────────────────────────────────────────
                if (useLatticeRestSprings && _latticeRestContainer != null)
                {
                    _latticeRestPoints = new GameObject[_latticePoints.Length];
                    _latticeRestBodies = new Rigidbody2D[_latticePoints.Length];
                    for (int i = 0; i < _latticePoints.Length; i++)
                    {
                        GameObject ra = new GameObject($"LatticeRest_{i}");
                        ra.transform.SetParent(_latticeRestContainer.transform);
                        ra.transform.position = _latticePoints[i].transform.position;
                        Rigidbody2D rb = ra.AddComponent<Rigidbody2D>();
                        rb.bodyType = RigidbodyType2D.Kinematic;
                        rb.simulated = true;
                        _latticeRestPoints[i] = ra;
                        _latticeRestBodies[i] = rb;
                    }
                }

                // ── Springs: connect every grid point to every other point/outer ring within radius ──
                float springFreqGrid = frequency * latticeFrequencyScale;
                float avgOuterSpacingGrid = 0f;
                for (int i = 0; i < pointCount; i++)
                {
                    int next = (i + 1) % pointCount;
                    avgOuterSpacingGrid += (physicsPoints[next].transform.position -
                                            physicsPoints[i].transform.position).magnitude;
                }
                avgOuterSpacingGrid /= Mathf.Max(1, pointCount);
                float connRadius = avgOuterSpacingGrid * 1.6f;
                float connRadiusSq = connRadius * connRadius;

                // Grid ↔ outer ring (bidirectional; AddLatticeSpring deduplicates direction)
                for (int i = 0; i < _latticePoints.Length; i++)
                {
                    Vector3 gPos = _latticePoints[i].transform.position;
                    bool anyHit = false;
                    for (int p = 0; p < pointCount; p++)
                    {
                        if (physicsPoints[p] == null) continue;
                        if ((physicsPoints[p].transform.position - gPos).sqrMagnitude <= connRadiusSq)
                        {
                            AddLatticeSpring(_latticePoints[i], physicsPoints[p], springFreqGrid);
                            anyHit = true;
                        }
                    }
                    if (!anyHit)
                    {
                        int nearest = LatticeNearestOuterPoint(gPos);
                        AddLatticeSpring(_latticePoints[i], physicsPoints[nearest], springFreqGrid);
                    }
                }

                // Grid ↔ grid (avoid duplicate pairs with i < j guard)
                for (int i = 0; i < _latticePoints.Length; i++)
                {
                    Vector3 posI = _latticePoints[i].transform.position;
                    for (int j = i + 1; j < _latticePoints.Length; j++)
                    {
                        if ((_latticePoints[j].transform.position - posI).sqrMagnitude <= connRadiusSq)
                            AddLatticeSpring(_latticePoints[i], _latticePoints[j], springFreqGrid);
                    }
                }

                // ── Rest springs ───────────────────────────────────────────────────
                if (useLatticeRestSprings && _latticeRestPoints != null)
                {
                    for (int i = 0; i < _latticePoints.Length; i++)
                    {
                        SpringJoint2D sj = _latticePoints[i].AddComponent<SpringJoint2D>();
                        sj.connectedBody = _latticeRestBodies[i];
                        sj.autoConfigureDistance = false;
                        sj.distance = 0f;
                        sj.frequency = latticeRestFrequency;
                        sj.dampingRatio = latticeRestDampingRatio;
                        sj.enableCollision = false;
                    }
                }

                Debug.Log($"[SpriteSoftBody2D] '{name}' Interior Lattice (Grid): {_latticePoints.Length} grid nodes, " +
                          $"restSprings={useLatticeRestSprings}.");

                FinaliseLatticeSetup();

                if (renderMode == SoftBodyRenderMode.MeshDeformation && softMesh != null)
                    BuildLatticeVertexMap();

                return; // skip the radial code below
            }

            // ── SkinnedMeshVertices path ──────────────────────────────────────────
            // Places one physics point on every sprite mesh vertex that falls inside
            // the inset clipping polygon. The resulting handle set exactly matches the
            // sprite's own triangulation, giving maximum deformation fidelity for
            // rigged SpriteSkin characters.
            if (latticeArrangement == LatticeArrangement.SkinnedMeshVertices)
            {
                Sprite spriteAsset = GetComponent<SpriteRenderer>()?.sprite;
                if (spriteAsset == null || spriteAsset.vertices == null || spriteAsset.vertices.Length == 0)
                {
                    Debug.LogWarning($"[SpriteSoftBody2D] '{name}' SkinnedMeshVertices lattice: " +
                                     "SpriteRenderer has no sprite or the sprite has no mesh vertices. Re-Setup aborted.");
                    return;
                }

                // Use ALL sprite mesh vertices — no polygon clipping.
                // The whole point of SkinnedMeshVertices is one physics handle per mesh vertex.
                // Collision suppression between the outer ring and lattice bodies already prevents
                // physics conflicts, so we don't need to inset/shrink here.
                Vector2[] sverts = spriteAsset.vertices;
                var svFiltered = new List<Vector2>(sverts);

                if (svFiltered.Count == 0)
                {
                    Debug.LogWarning($"[SpriteSoftBody2D] '{name}' SkinnedMeshVertices: sprite has no mesh vertices.");
                    return;
                }

                _latticeRingSizes = new int[] { svFiltered.Count };
                var svPoints    = new List<GameObject>(svFiltered.Count);
                var svBodies    = new List<Rigidbody2D>(svFiltered.Count);
                var svColliders = new List<CircleCollider2D>(svFiltered.Count);
                var svRestPos   = new List<Vector2>(svFiltered.Count);

                for (int i = 0; i < svFiltered.Count; i++)
                {
                    Vector2 centroidRelPos = svFiltered[i] - _outlineCentroid; // centroid-relative
                    Vector3 worldPos = SpawnLocalToWorld(centroidRelPos);

                    GameObject lp = new GameObject($"LatticePoint_V{i}");
                    lp.transform.SetParent(_latticeContainer.transform);
                    lp.transform.position = worldPos;
                    lp.layer = pointLayer;
                    TrySetTag(lp, latticePointTag);

                    Rigidbody2D rb = lp.AddComponent<Rigidbody2D>();
                    rb.mass = latticePointMass;
                    rb.linearDamping = pointLinearDamping;
                    rb.gravityScale = pointGravityScale;
                    rb.interpolation = pointInterpolation;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                    CircleCollider2D col = lp.AddComponent<CircleCollider2D>();
                    col.radius = colliderRadius;
                    if (surfaceMaterial != null) col.sharedMaterial = surfaceMaterial;

                    svPoints.Add(lp);
                    svBodies.Add(rb);
                    svColliders.Add(col);
                    svRestPos.Add(centroidRelPos);
                }

                _latticePoints               = svPoints.ToArray();
                _latticeBodies               = svBodies.ToArray();
                _latticeLocalRestPositions   = svRestPos.ToArray();

                // ── Suppress internal collisions ──────────────────────────────────
                if (ignoreInternalCollisions)
                {
                    for (int i = 0; i < svColliders.Count; i++)
                        for (int j = i + 1; j < svColliders.Count; j++)
                            if (svColliders[i] != null && svColliders[j] != null)
                                Physics2D.IgnoreCollision(svColliders[i], svColliders[j], true);

                    for (int i = 0; i < svColliders.Count; i++)
                    {
                        if (svColliders[i] == null) continue;
                        for (int p = 0; p < pointCount; p++)
                        {
                            CircleCollider2D outerCol = physicsPoints[p].GetComponent<CircleCollider2D>();
                            if (outerCol != null)
                                Physics2D.IgnoreCollision(svColliders[i], outerCol, true);
                        }
                    }
                }

                // ── Spawn rest anchors (optional) ─────────────────────────────────
                if (useLatticeRestSprings && _latticeRestContainer != null)
                {
                    _latticeRestPoints = new GameObject[_latticePoints.Length];
                    _latticeRestBodies = new Rigidbody2D[_latticePoints.Length];
                    for (int i = 0; i < _latticePoints.Length; i++)
                    {
                        GameObject ra = new GameObject($"LatticeRest_{i}");
                        ra.transform.SetParent(_latticeRestContainer.transform);
                        ra.transform.position = _latticePoints[i].transform.position;
                        Rigidbody2D rb = ra.AddComponent<Rigidbody2D>();
                        rb.bodyType = RigidbodyType2D.Kinematic;
                        rb.simulated = true;
                        _latticeRestPoints[i] = ra;
                        _latticeRestBodies[i] = rb;
                    }
                }

                // ── Springs: radius-based connections (same as Grid) ──────────────
                float springFreqSV = frequency * latticeFrequencyScale;
                float avgOuterSpacingSV = 0f;
                for (int i = 0; i < pointCount; i++)
                {
                    int next = (i + 1) % pointCount;
                    avgOuterSpacingSV += (physicsPoints[next].transform.position -
                                          physicsPoints[i].transform.position).magnitude;
                }
                avgOuterSpacingSV /= Mathf.Max(1, pointCount);
                float connRadiusSV   = avgOuterSpacingSV * 1.6f;
                float connRadiusSqSV = connRadiusSV * connRadiusSV;

                for (int i = 0; i < _latticePoints.Length; i++)
                {
                    Vector3 gPos = _latticePoints[i].transform.position;
                    bool anyHit = false;
                    for (int p = 0; p < pointCount; p++)
                    {
                        if (physicsPoints[p] == null) continue;
                        if ((physicsPoints[p].transform.position - gPos).sqrMagnitude <= connRadiusSqSV)
                        {
                            AddLatticeSpring(_latticePoints[i], physicsPoints[p], springFreqSV);
                            anyHit = true;
                        }
                    }
                    if (!anyHit)
                    {
                        int nearest = LatticeNearestOuterPoint(gPos);
                        AddLatticeSpring(_latticePoints[i], physicsPoints[nearest], springFreqSV);
                    }
                }

                for (int i = 0; i < _latticePoints.Length; i++)
                {
                    Vector3 posI = _latticePoints[i].transform.position;
                    for (int j = i + 1; j < _latticePoints.Length; j++)
                    {
                        if ((_latticePoints[j].transform.position - posI).sqrMagnitude <= connRadiusSqSV)
                            AddLatticeSpring(_latticePoints[i], _latticePoints[j], springFreqSV);
                    }
                }

                if (useLatticeRestSprings && _latticeRestPoints != null)
                {
                    for (int i = 0; i < _latticePoints.Length; i++)
                    {
                        SpringJoint2D sj = _latticePoints[i].AddComponent<SpringJoint2D>();
                        sj.connectedBody = _latticeRestBodies[i];
                        sj.autoConfigureDistance = false;
                        sj.distance = 0f;
                        sj.frequency = latticeRestFrequency;
                        sj.dampingRatio = latticeRestDampingRatio;
                        sj.enableCollision = false;
                    }
                }

                Debug.Log($"[SpriteSoftBody2D] '{name}' Interior Lattice (SkinnedMeshVertices): " +
                          $"{_latticePoints.Length} vertex nodes from {sverts.Length} sprite verts, " +
                          $"restSprings={useLatticeRestSprings}.");

                FinaliseLatticeSetup();

                if (renderMode == SoftBodyRenderMode.MeshDeformation && softMesh != null)
                    BuildLatticeVertexMap();

                return;
            }

            // ── Radial path (concentric rings) ─────────────────────────────────────
            // Build inner rings: each ring shrinks the outline toward the centroid.
            _latticeRingSizes = new int[latticeRingCount];
            var allPoints = new List<GameObject>();
            var allBodies = new List<Rigidbody2D>();
            var allColliders = new List<CircleCollider2D>();
            var allRestPositions = new List<Vector2>();

            // Track which flat index marks the start of each ring for spring connections.
            int[] ringStarts = new int[latticeRingCount];

            for (int r = 0; r < latticeRingCount; r++)
            {
                // radiusFrac: fraction of the outer outline radius used for this ring.
                // Distribute rings between centre and the inset boundary, never touching either.
                // latticeInsetFraction shrinks the outer ceiling: 0 = full radius, 0.5 = half radius max.
                float t = (r + 1f) / (latticeRingCount + 1f);        // 0 < t < 1
                float outerCeiling = 1f - latticeInsetFraction;      // max radius any ring can reach
                float radiusFrac = outerCeiling * (1f - t);          // rings distributed inward from ceiling

                // Point count: scale down with radius to keep areal density roughly constant.
                int rCount = Mathf.Max(3, Mathf.RoundToInt(pointCount * radiusFrac));
                _latticeRingSizes[r] = rCount;
                ringStarts[r] = allPoints.Count;

                // Sample rCount evenly-spaced local positions on the scaled outline.
                // If the outline is the sprite silhouette, each inner ring is a smaller
                // version of the sprite shape centred at the origin.
                Vector2[] ringLocalPositions = SampleScaledOutline(outerOutline, rCount, radiusFrac);

                for (int i = 0; i < rCount; i++)
                {
                    Vector2 localPos = ringLocalPositions[i];
                    // localPos is centroid-relative (sampled from outerOutline which is centroid-relative).
                    // Use SpawnLocalToWorld to add _outlineCentroid before TransformPoint so the lattice
                    // ring lands at the same world location as the outer physics ring.
                    Vector3 worldPos = SpawnLocalToWorld(localPos);

                    GameObject lp = new GameObject($"LatticePoint_R{r}_P{i}");
                    lp.transform.SetParent(_latticeContainer.transform);
                    lp.transform.position = worldPos;
                    lp.layer = pointLayer;
                    TrySetTag(lp, latticePointTag);

                    Rigidbody2D rb = lp.AddComponent<Rigidbody2D>();
                    rb.mass = latticePointMass;
                    rb.linearDamping = pointLinearDamping;
                    rb.gravityScale = pointGravityScale;
                    rb.interpolation = pointInterpolation;
                    rb.constraints = RigidbodyConstraints2D.FreezeRotation;

                    // Add a collider so lattice points interact with the environment.
                    // Internal collisions (lattice↔lattice, lattice↔outer ring) are suppressed below.
                    CircleCollider2D col = lp.AddComponent<CircleCollider2D>();
                    col.radius = colliderRadius;
                    if (surfaceMaterial != null) col.sharedMaterial = surfaceMaterial;

                    allPoints.Add(lp);
                    allBodies.Add(rb);
                    allColliders.Add(col);
                    allRestPositions.Add(localPos);
                }
            }

            _latticePoints = allPoints.ToArray();
            _latticeBodies = allBodies.ToArray();
            _latticeLocalRestPositions = allRestPositions.ToArray();

            // ── Suppress internal collisions ──────────────────────────────────────
            // Lattice points must not collide with each other or with outer ring points —
            // only with the external world (terrain, enemies, etc.).
            if (ignoreInternalCollisions)
            {
                var latticeColliders = allColliders;

                // Lattice ↔ lattice
                for (int i = 0; i < latticeColliders.Count; i++)
                    for (int j = i + 1; j < latticeColliders.Count; j++)
                        if (latticeColliders[i] != null && latticeColliders[j] != null)
                            Physics2D.IgnoreCollision(latticeColliders[i], latticeColliders[j], true);

                // Lattice ↔ outer ring
                for (int i = 0; i < latticeColliders.Count; i++)
                {
                    if (latticeColliders[i] == null) continue;
                    for (int p = 0; p < pointCount; p++)
                    {
                        CircleCollider2D outerCol = physicsPoints[p].GetComponent<CircleCollider2D>();
                        if (outerCol != null)
                            Physics2D.IgnoreCollision(latticeColliders[i], outerCol, true);
                    }
                }
            }

            // ── Spawn kinematic rest anchors (optional) ────────────────────────────
            if (useLatticeRestSprings && _latticeRestContainer != null)
            {
                _latticeRestPoints = new GameObject[_latticePoints.Length];
                _latticeRestBodies = new Rigidbody2D[_latticePoints.Length];

                for (int i = 0; i < _latticePoints.Length; i++)
                {
                    GameObject ra = new GameObject($"LatticeRest_{i}");
                    ra.transform.SetParent(_latticeRestContainer.transform);
                    ra.transform.position = _latticePoints[i].transform.position;

                    Rigidbody2D rb = ra.AddComponent<Rigidbody2D>();
                    rb.bodyType = RigidbodyType2D.Kinematic;
                    rb.simulated = true;

                    _latticeRestPoints[i] = ra;
                    _latticeRestBodies[i] = rb;
                }
            }

            // ── Connect springs ────────────────────────────────────────────────────
            float springFreq = frequency * latticeFrequencyScale;

            // ── Compute an adaptive connection radius ──────────────────────────────
            // Use the average distance between adjacent outer-ring points as the
            // baseline, then scale it by a multiplier (1.6×) so the threshold covers
            // just over one "cell" of spacing.  This means any two points that are
            // within ~1.6 inter-point distances of each other get a spring, which
            // self-adapts to the sprite's size, density, and non-circular shape.
            float avgOuterSpacing = 0f;
            for (int i = 0; i < pointCount; i++)
            {
                int next = (i + 1) % pointCount;
                avgOuterSpacing += (physicsPoints[next].transform.position -
                                    physicsPoints[i].transform.position).magnitude;
            }
            avgOuterSpacing /= Mathf.Max(1, pointCount);

            // latticeConnectionRadiusScale can be exposed as a serialized field later.
            // For now 1.6 is a good default: tight enough to avoid cross-bracing distant
            // rings, loose enough to guarantee every lattice point is reachable.
            const float latticeConnectionRadiusScale = 1.6f;
            float connectionRadius = avgOuterSpacing * latticeConnectionRadiusScale;
            float connectionRadiusSq = connectionRadius * connectionRadius;

            // ── Spokes: outer ring ↔ outermost lattice ring (adaptive web) ────────
            if (latticeRingCount > 0)
            {
                int outerCount = _latticeRingSizes[0];
                int outerStart = ringStarts[0];

                // Outer ring → all outermost lattice points within the connection radius.
                // Fall back to the single nearest if none are in range (very sparse sprites).
                for (int i = 0; i < pointCount; i++)
                {
                    Vector3 pos = physicsPoints[i].transform.position;
                    bool anyHit = false;

                    for (int j = outerStart; j < outerStart + outerCount; j++)
                    {
                        float sq = (_latticePoints[j].transform.position - pos).sqrMagnitude;
                        if (sq <= connectionRadiusSq)
                        {
                            AddLatticeSpring(physicsPoints[i], _latticePoints[j], springFreq);
                            anyHit = true;
                        }
                    }

                    if (!anyHit)
                    {
                        // Guarantee at least one spoke so no outer ring point is disconnected.
                        int nearest = LatticeNearestPoint(pos, outerStart, outerCount);
                        AddLatticeSpring(physicsPoints[i], _latticePoints[nearest], springFreq);
                    }
                }

                // Outermost lattice ring → all outer ring points within the connection radius.
                // Fall back to the single nearest if none are in range.
                for (int i = 0; i < outerCount; i++)
                {
                    Vector3 pos = _latticePoints[outerStart + i].transform.position;
                    bool anyHit = false;

                    for (int p = 0; p < pointCount; p++)
                    {
                        if (physicsPoints[p] == null) continue;
                        float sq = (physicsPoints[p].transform.position - pos).sqrMagnitude;
                        if (sq <= connectionRadiusSq)
                        {
                            AddLatticeSpring(_latticePoints[outerStart + i], physicsPoints[p], springFreq);
                            anyHit = true;
                        }
                    }

                    if (!anyHit)
                    {
                        int nearest = LatticeNearestOuterPoint(pos);
                        AddLatticeSpring(_latticePoints[outerStart + i], physicsPoints[nearest], springFreq);
                    }
                }

                // Circumferential springs within the outermost inner ring.
                for (int i = 0; i < outerCount; i++)
                {
                    int next = outerStart + (i + 1) % outerCount;
                    int cur = outerStart + i;
                    AddLatticeSpring(_latticePoints[cur], _latticePoints[next], springFreq);
                }
            }

            // ── Inner ring → inner ring (adaptive radial spokes + circumferential) ─
            for (int r = 1; r < latticeRingCount; r++)
            {
                int innerCount = _latticeRingSizes[r];
                int innerStart = ringStarts[r];
                int prevCount = _latticeRingSizes[r - 1];
                int prevStart = ringStarts[r - 1];

                // Each previous-ring point → all points in this ring within radius.
                // Fall back to single nearest to guarantee the web has no isolated nodes.
                for (int i = 0; i < prevCount; i++)
                {
                    Vector3 pos = _latticePoints[prevStart + i].transform.position;
                    bool anyHit = false;

                    for (int j = innerStart; j < innerStart + innerCount; j++)
                    {
                        float sq = (_latticePoints[j].transform.position - pos).sqrMagnitude;
                        if (sq <= connectionRadiusSq)
                        {
                            AddLatticeSpring(_latticePoints[prevStart + i], _latticePoints[j], springFreq);
                            anyHit = true;
                        }
                    }

                    if (!anyHit)
                    {
                        int nearest = LatticeNearestPoint(pos, innerStart, innerCount);
                        AddLatticeSpring(_latticePoints[prevStart + i], _latticePoints[nearest], springFreq);
                    }
                }

                // Reverse spokes: each inner-ring point back up to previous ring within radius.
                for (int i = 0; i < innerCount; i++)
                {
                    Vector3 pos = _latticePoints[innerStart + i].transform.position;
                    bool anyHit = false;

                    for (int j = prevStart; j < prevStart + prevCount; j++)
                    {
                        float sq = (_latticePoints[j].transform.position - pos).sqrMagnitude;
                        if (sq <= connectionRadiusSq)
                        {
                            AddLatticeSpring(_latticePoints[innerStart + i], _latticePoints[j], springFreq);
                            anyHit = true;
                        }
                    }

                    if (!anyHit)
                    {
                        int nearest = LatticeNearestPoint(pos, prevStart, prevCount);
                        AddLatticeSpring(_latticePoints[innerStart + i], _latticePoints[nearest], springFreq);
                    }
                }

                // Circumferential springs within this ring.
                for (int i = 0; i < innerCount; i++)
                {
                    int next = innerStart + (i + 1) % innerCount;
                    int cur = innerStart + i;
                    AddLatticeSpring(_latticePoints[cur], _latticePoints[next], springFreq);
                }
            }

            // ── Innermost ring → body centroid anchor ─────────────────────────────
            if (latticeRingCount > 0)
            {
                int innermostRing = latticeRingCount - 1;
                int innermostStart = ringStarts[innermostRing];
                int innermostCount = _latticeRingSizes[innermostRing];
                for (int i = 0; i < innermostCount; i++)
                {
                    SpringJoint2D sj = _latticePoints[innermostStart + i].AddComponent<SpringJoint2D>();
                    sj.connectedBody = GetComponent<Rigidbody2D>();
                    sj.autoConfigureDistance = true;
                    sj.frequency = springFreq;
                    sj.dampingRatio = latticeDampingRatio;
                    sj.enableCollision = false;
                }
            }

            // ── Rest-position springs (optional) ──────────────────────────────────
            if (useLatticeRestSprings && _latticeRestPoints != null)
            {
                for (int i = 0; i < _latticePoints.Length; i++)
                {
                    SpringJoint2D sj = _latticePoints[i].AddComponent<SpringJoint2D>();
                    sj.connectedBody = _latticeRestBodies[i];
                    sj.autoConfigureDistance = false;
                    sj.distance = 0f;
                    sj.frequency = latticeRestFrequency;
                    sj.dampingRatio = latticeRestDampingRatio;
                    sj.enableCollision = false;
                }
            }

            Debug.Log($"[SpriteSoftBody2D] '{name}' Interior Lattice: {_latticePoints.Length} inner nodes, " +
                      $"{latticeRingCount} rings, restSprings={useLatticeRestSprings}.");

            FinaliseLatticeSetup();

            // Build the Voronoi ownership map so every grid vertex is assigned to its
            // nearest physics handle (outer ring OR lattice point).
            if (renderMode == SoftBodyRenderMode.MeshDeformation && softMesh != null)
            {
                BuildLatticeVertexMap();
            }
        }

        /// <summary>
        /// Called at the end of both SetupLattice paths (Grid and Radial) after all springs
        /// have been added. Collects the spring cache used by stiffness hardening, and applies
        /// partial-lattice kinematic freezing to outer-shell points if enabled.
        /// </summary>
        private void FinaliseLatticeSetup()
        {
            if (_latticePoints == null || _latticeBodies == null) return;

            int n = _latticePoints.Length;

            // ── 1. Build spring cache for Flesh Feel stiffness hardening ─────────
            _latticeSprings = new List<SpringJoint2D>[n];
            _latticePointFrozen = new bool[n];
            for (int i = 0; i < n; i++)
            {
                if (_latticePoints[i] == null) continue;
                _latticeSprings[i] = new List<SpringJoint2D>(
                    _latticePoints[i].GetComponents<SpringJoint2D>());
            }

            // ── 2. Partial lattice: freeze nodes ─────────────────────────────────
            if (!usePartialLattice || _latticeLocalRestPositions == null) return;

            bool paintMaskActive = latticePaintMask != null && latticePaintMask.Length == n;

            // When no paint mask exists, fall back to the radius-fraction heuristic.
            float outerRadius = 0f;
            if (!paintMaskActive)
            {
                if (_localSpawnPositions != null && _localSpawnPositions.Length > 0)
                {
                    foreach (var p in _localSpawnPositions) outerRadius += p.magnitude;
                    outerRadius /= _localSpawnPositions.Length;
                }
                if (outerRadius < 0.0001f) return;
            }

            int frozenCount = 0;
            for (int i = 0; i < n; i++)
            {
                if (_latticeBodies[i] == null) continue;

                bool shouldFreeze = paintMaskActive
                    ? latticePaintMask[i]
                    : _latticeLocalRestPositions[i].magnitude / outerRadius > latticeFrozenRadiusFraction;

                if (shouldFreeze)
                {
                    _latticeBodies[i].bodyType = RigidbodyType2D.Kinematic;
                    _latticePointFrozen[i] = true;
                    frozenCount++;

                    // Reparent under the nearest bone so the frozen point travels with the
                    // bone when it moves — same pattern used for outer rest anchors in
                    // SetupBoneTracking. worldPositionStays:true keeps the point in place.
                    if (useBoneTracking && _boneTransforms != null && _boneTransforms.Length > 0)
                    {
                        Transform best = null;
                        float bestDist = float.MaxValue;
                        foreach (Transform b in _boneTransforms)
                        {
                            if (b == null) continue;
                            float d = Vector3.Distance(_latticePoints[i].transform.position, b.position);
                            if (d < bestDist) { bestDist = d; best = b; }
                        }
                        if (best != null)
                            _latticePoints[i].transform.SetParent(best, true);
                    }
                }
            }

            string source = paintMaskActive ? "paint mask" : $"threshold {latticeFrozenRadiusFraction:P0}";
            Debug.Log($"[SpriteSoftBody2D] '{name}' Partial Lattice: {frozenCount}/{n} nodes frozen ({source}).");
        }

        /// <summary>
        /// Samples <paramref name="count"/> evenly-spaced positions on <paramref name="outline"/>
        /// (a closed polygon in local space) scaled toward the centroid (origin) by
        /// <paramref name="radiusFrac"/>. Used to place lattice rings conforming to the sprite shape.
        /// </summary>
        private Vector2[] SampleScaledOutline(Vector2[] outline, int count, float radiusFrac)
        {
            // Build a cumulative arc-length table around the scaled outline.
            int n = outline.Length;
            float[] cumLen = new float[n + 1];
            cumLen[0] = 0f;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = outline[i] * radiusFrac;
                Vector2 b = outline[(i + 1) % n] * radiusFrac;
                cumLen[i + 1] = cumLen[i] + Vector2.Distance(a, b);
            }
            float totalLen = cumLen[n];

            Vector2[] result = new Vector2[count];
            for (int i = 0; i < count; i++)
            {
                float target = (float)i / count * totalLen;
                int edge = n - 1;
                for (int j = 0; j < n; j++)
                {
                    if (cumLen[j + 1] >= target) { edge = j; break; }
                }
                float segLen = cumLen[edge + 1] - cumLen[edge];
                float t = segLen > 0f ? (target - cumLen[edge]) / segLen : 0f;
                result[i] = Vector2.Lerp(outline[edge] * radiusFrac,
                                            outline[(edge + 1) % n] * radiusFrac, t);
            }
            return result;
        }

        /// <summary>
        /// Shrinks <paramref name="pivotPolygon"/> toward its centroid by <paramref name="insetFraction"/>.
        /// Returns the original array unchanged when <paramref name="insetFraction"/> is zero.
        /// </summary>
        private static Vector2[] InsetPolygon(Vector2[] pivotPolygon, float insetFraction)
        {
            if (insetFraction <= 0f) return pivotPolygon;
            Vector2 centroid = Vector2.zero;
            foreach (var p in pivotPolygon) centroid += p;
            centroid /= pivotPolygon.Length;
            float scale = 1f - insetFraction;
            var inset = new Vector2[pivotPolygon.Length];
            for (int i = 0; i < pivotPolygon.Length; i++)
                inset[i] = centroid + (pivotPolygon[i] - centroid) * scale;
            return inset;
        }

        /// <summary>
        /// Shrinks each vertex of <paramref name="pivotPolygon"/> inward along the per-vertex
        /// normal by <paramref name="worldUnitMargin"/> (in local / pivot-relative units).
        /// This guarantees lattice points keep at least <paramref name="worldUnitMargin"/> of
        /// clearance from the polygon boundary regardless of polygon shape or scale.
        /// </summary>
        private static Vector2[] ShrinkPolygonByWorldUnits(Vector2[] pivotPolygon, float worldUnitMargin)
        {
            if (worldUnitMargin <= 0f || pivotPolygon == null || pivotPolygon.Length < 3)
                return pivotPolygon;

            int n = pivotPolygon.Length;
            Vector2[] result = new Vector2[n];

            for (int i = 0; i < n; i++)
            {
                int prev = (i + n - 1) % n;
                int next = (i + 1) % n;

                // Inward normals for the two edges meeting at vertex i.
                Vector2 edgePrev = (pivotPolygon[i] - pivotPolygon[prev]).normalized;
                Vector2 edgeNext = (pivotPolygon[next] - pivotPolygon[i]).normalized;

                // Left-hand normals (inward for CCW polygon; negate for CW).
                Vector2 normPrev = new Vector2(-edgePrev.y, edgePrev.x);
                Vector2 normNext = new Vector2(-edgeNext.y, edgeNext.x);

                // Average bisector normal.
                Vector2 bisector = (normPrev + normNext);
                if (bisector.sqrMagnitude < 1e-8f)
                    bisector = normNext; // degenerate — fall back to single edge normal

                bisector.Normalize();

                // Scale so the offset is worldUnitMargin perpendicular to each edge.
                float cosHalf = Vector2.Dot(bisector, normNext);
                float scale = cosHalf > 0.1f ? 1f / cosHalf : 1f; // clamp to avoid runaway at sharp corners

                result[i] = pivotPolygon[i] + bisector * (worldUnitMargin * Mathf.Min(scale, 4f));
            }

            return result;
        }

        /// <summary>
        /// Generates the uniform grid interior points (pivot-relative) clipped to the given polygon,
        /// using the same grid resolution and acceptance criteria as <see cref="BuildInteriorGridMesh"/>.
        /// Ring perimeter points are NOT included — only grid interior points are returned.
        /// The returned list is appended to <paramref name="pts"/> in the same order that
        /// <see cref="BuildInteriorGridMesh"/> appends them, guaranteeing index consistency.
        /// </summary>
        private List<Vector2> GenerateGridInteriorPoints(Vector2[] pivotPolygon)
        {
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in pivotPolygon)
            {
                if (p.x < minX) minX = p.x; if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y; if (p.y > maxY) maxY = p.y;
            }
            float spanX = maxX - minX;
            float spanY = maxY - minY;
            int resX = Mathf.Max(2, latticeGridResX);
            int resY = Mathf.Max(2, latticeGridResY);
            float stepX = spanX / resX;
            float stepY = spanY / resY;
            float nearEdgeDist = Mathf.Sqrt(stepX * stepX + stepY * stepY);

            // ── Optional sprite-alpha clipping ────────────────────────────────────
            // When enabled, each candidate grid point is tested against the sprite texture.
            // Points landing on fully transparent pixels (alpha < threshold) are skipped,
            // eliminating physics bodies in holes and empty regions (e.g. pretzel holes).
            //
            // Requires Read/Write enabled on the texture import settings.
            // Falls back to polygon-only test if the texture is not readable.
            Sprite alphaSprite = null;
            Texture2D alphaTex = null;
            bool doAlphaClip = false;

            if (latticeGridAlphaClip)
            {
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                if (sr != null && sr.sprite != null && sr.sprite.texture != null)
                {
                    alphaSprite = sr.sprite;
                    alphaTex    = alphaSprite.texture;
                    doAlphaClip = alphaTex.isReadable;

                    if (!doAlphaClip)
                        Debug.LogWarning($"[SpriteSoftBody2D] '{name}' Sprite Alpha Clip is enabled but the " +
                                         $"sprite texture '{alphaTex.name}' is not readable. " +
                                         "Enable Read/Write in the texture Import Settings to use this feature.");
                }
            }

            var gridPts = new List<Vector2>();
            for (int gx = 0; gx <= resX; gx++)
            {
                for (int gy = 0; gy <= resY; gy++)
                {
                    Vector2 pt = new Vector2(minX + gx * stepX, minY + gy * stepY);
                    // Strict interior-only test: discard any point not inside the (already-inset) polygon.
                    // The previous "nearEdgeDist" tolerance was including outside-but-near-edge points,
                    // causing lattice bodies to spawn outside the sprite outline.
                    if (!PointInPolygon2D(pt, pivotPolygon))
                        continue;

                    // Alpha test: skip points that land on transparent sprite pixels.
                    if (doAlphaClip)
                    {
                        // pt is pivot-relative (local units). Convert to texture UV:
                        //   sprite.rect   → pixel rect of the sprite within the atlas texture
                        //   pixelsPerUnit → local-unit → pixel scale
                        //   pivot (normalised) → pivot offset in pixels
                        Rect   rect   = alphaSprite.rect;
                        float  ppu    = alphaSprite.pixelsPerUnit;
                        Vector2 pivot = alphaSprite.pivot; // pixels from rect bottom-left

                        // pt in pivot-relative local units → pixel offset from sprite pivot
                        float px = pt.x * ppu + pivot.x;   // pixel x within sprite rect
                        float py = pt.y * ppu + pivot.y;   // pixel y within sprite rect

                        // Convert to atlas UV (0..1 across full texture)
                        float u = (rect.x + px) / alphaTex.width;
                        float v = (rect.y + py) / alphaTex.height;

                        if (alphaTex.GetPixelBilinear(u, v).a < latticeGridAlphaThreshold)
                            continue;
                    }

                    gridPts.Add(pt);
                }
            }
            return gridPts;
        }

        /// <summary>
        /// Rebuilds the per-vertex inverse-distance weights across the UNIFIED pool of
        /// handles (outer ring + lattice points).  Must be called after both
        /// <see cref="MapMeshToPoints"/> and <see cref="SetupLattice"/> have run.
        ///
        /// Strategy: compute raw IDW weights for every vertex over all handles together,
        /// then split them into the outer-ring array (vertexWeights) and the new lattice
        /// <summary>
        /// Builds a uniformly subdivided mesh covering the full sprite interior using
        /// Bowyer-Watson Delaunay triangulation over the combined point set:
        ///   – Ring perimeter points  (indices 0..pCount-1, matching physicsPoints order)
        ///   – Interior grid points   (clipped to the outline polygon)
        ///
        /// All points are stored in <b>centroid-relative local space</b> to match what
        /// <see cref="DeformMesh"/> expects for <c>baseVertices</c>.
        ///
        /// The ring points in <c>_localSpawnPositions</c> are centroid-relative, so
        /// <paramref name="outlineCentroid"/> is added temporarily for polygon work then
        /// subtracted before storing to <c>baseVertices</c>.
        /// </summary>
        private void BuildInteriorGridMesh(
            Vector2 outlineCentroid,
            Vector2[] spriteVerts,
            Vector2[] spriteUVs,
            System.Func<Vector2, Vector2> posToUV)
        {
            // ── Grid path: use sprite.vertices directly for pixel-perfect visual fidelity ──
            //
            // Triangulating the physics handle positions (a rectangular grid clipped to the
            // sprite polygon) produces a staircase-edged mesh whose outline does not follow
            // the sprite silhouette — the visible result is a chunky, grid-shaped cutout.
            //
            // Instead, we use the sprite's own mesh (vertices/triangles/uv) as the rendered
            // mesh and bind it to the grid physics handles via IDW skinning inside
            // BuildLatticeVertexMap (Grid branch).  This matches Unity's Skinning Editor:
            //   1. Geometry  → sprite.vertices  (done here)
            //   2. Bones     → grid physics handles  (SetupLattice UniformGrid path)
            //   3. Weights   → IDW per vertex  (BuildLatticeVertexMap Grid branch)
            //
            // Coordinate convention: baseVertices are stored centroid-relative so DeformMesh
            // keeps the same coordinate assumptions as the Radial path.
            //   sprite.vertices are pivot-relative → subtract outlineCentroid.
            // sprite.uv are already atlas-space UVs → used verbatim.

            int svCount = spriteVerts.Length;
            baseVertices = new Vector3[svCount];
            var uvs = new Vector2[svCount];
            for (int i = 0; i < svCount; i++)
            {
                baseVertices[i] = new Vector3(
                    spriteVerts[i].x - outlineCentroid.x,
                    spriteVerts[i].y - outlineCentroid.y, 0f);
                uvs[i] = spriteUVs[i];
            }

            // Retrieve sprite triangles from the live SpriteRenderer (same sprite that
            // produced spriteVerts / spriteUVs, so indices are guaranteed consistent).
            Sprite sp = GetComponent<SpriteRenderer>()?.sprite;
            int[] triArr;
            if (sp != null)
            {
                ushort[] raw = sp.triangles;
                triArr = new int[raw.Length];
                for (int i = 0; i < raw.Length; i++) triArr[i] = raw[i];
            }
            else
            {
                // Fallback: ear-clip the outer ring polygon.
                var polygon = new Vector2[_localSpawnPositions.Length];
                for (int i = 0; i < _localSpawnPositions.Length; i++)
                    polygon[i] = _localSpawnPositions[i] + outlineCentroid;
                triArr = EarClipTriangulate(polygon);
            }

            vertexCount = svCount;
            softMesh = new Mesh { name = "SpriteSoftBody2DMesh" };
            softMesh.vertices = baseVertices;
            softMesh.triangles = triArr;
            softMesh.uv = uvs;
            softMesh.RecalculateNormals();
            softMesh.RecalculateBounds();

            Debug.Log($"[SpriteSoftBody2D] '{name}' Grid mesh (sprite-direct): {svCount} vertices, " +
                      $"{triArr.Length / 3} triangles. IDW binding deferred to BuildLatticeVertexMap.");
        }

        // ── Bowyer-Watson Delaunay triangulation ─────────────────────────────────

        /// <summary>
        /// Incrementally builds a Delaunay triangulation for <paramref name="pts"/> using the
        /// Bowyer-Watson algorithm.  The super-triangle vertices are appended to and then
        /// removed from <paramref name="pts"/> during execution, leaving the list with its
        /// original contents when the method returns.
        ///
        /// Returns a list of triangles as (a, b, c) index triples into <paramref name="pts"/>.
        /// </summary>
        private static List<(int a, int b, int c)> BowyerWatson2D(List<Vector2> pts)
        {
            int n = pts.Count;

            // Compute super-triangle large enough to contain all input points.
            float minX = float.MaxValue, maxX = float.MinValue;
            float minY = float.MaxValue, maxY = float.MinValue;
            foreach (var p in pts)
            {
                if (p.x < minX) minX = p.x; if (p.x > maxX) maxX = p.x;
                if (p.y < minY) minY = p.y; if (p.y > maxY) maxY = p.y;
            }
            float delta = Mathf.Max(maxX - minX, maxY - minY) * 10f + 1f;
            float cx = (minX + maxX) * 0.5f;
            float cy = (minY + maxY) * 0.5f;

            // Super-triangle vertices (CCW): bottom-left, bottom-right, top.
            pts.Add(new Vector2(cx - delta, cy - delta)); // n
            pts.Add(new Vector2(cx + delta, cy - delta)); // n+1
            pts.Add(new Vector2(cx, cy + delta)); // n+2

            var triangulation = new List<(int a, int b, int c)>
        {
            (n, n + 1, n + 2)
        };

            var bad = new List<(int a, int b, int c)>();
            var boundary = new List<(int u, int v)>();

            for (int pi = 0; pi < n; pi++)
            {
                Vector2 pt = pts[pi];

                // Find all triangles whose circumcircle contains pt.
                bad.Clear();
                foreach (var t in triangulation)
                    if (InCircumcircle2D(pts[t.a], pts[t.b], pts[t.c], pt))
                        bad.Add(t);

                // The boundary of the bad-triangle union = edges shared by exactly one bad triangle.
                boundary.Clear();
                foreach (var bt in bad)
                {
                    (int, int)[] edges = { (bt.a, bt.b), (bt.b, bt.c), (bt.c, bt.a) };
                    foreach (var e in edges)
                    {
                        bool shared = false;
                        foreach (var bt2 in bad)
                        {
                            if (bt2.a == bt.a && bt2.b == bt.b && bt2.c == bt.c) continue;
                            if (TriHasEdge2D(bt2, e.Item1, e.Item2)) { shared = true; break; }
                        }
                        if (!shared) boundary.Add(e);
                    }
                }

                foreach (var bt in bad) triangulation.Remove(bt);
                foreach (var e in boundary) triangulation.Add((e.u, e.v, pi));
            }

            // Remove any triangle that references the super-triangle vertices.
            triangulation.RemoveAll(t => t.a >= n || t.b >= n || t.c >= n);

            // Restore pts to its original length.
            pts.RemoveRange(n, 3);

            return triangulation;
        }

        /// <summary>
        /// Returns true when <paramref name="p"/> lies strictly inside the circumcircle of
        /// triangle (<paramref name="a"/>, <paramref name="b"/>, <paramref name="c"/>).
        /// Uses the standard 3×3 determinant; positive result = inside for CCW orientation.
        /// </summary>
        private static bool InCircumcircle2D(Vector2 a, Vector2 b, Vector2 c, Vector2 p)
        {
            float ax = a.x - p.x, ay = a.y - p.y;
            float bx = b.x - p.x, by = b.y - p.y;
            float cx = c.x - p.x, cy = c.y - p.y;

            float bSq = bx * bx + by * by;
            float cSq = cx * cx + cy * cy;

            float det = ax * (by * cSq - cy * bSq)
                      - ay * (bx * cSq - cx * bSq)
                      + (ax * ax + ay * ay) * (bx * cy - by * cx);

            // For CCW triangles det > 0 means inside.
            // Ensure CCW: if the triangle is CW, negate det so the test stays correct.
            float orientation = (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            return orientation >= 0f ? det > 0f : det < 0f;
        }

        /// <summary>Returns true when triangle <paramref name="t"/> contains both vertex indices.</summary>
        private static bool TriHasEdge2D((int a, int b, int c) t, int v0, int v1)
        {
            bool h0 = t.a == v0 || t.b == v0 || t.c == v0;
            bool h1 = t.a == v1 || t.b == v1 || t.c == v1;
            return h0 && h1;
        }

        /// <summary>
        /// Ray-casting point-in-polygon test (winding-number agnostic).
        /// Returns true when <paramref name="point"/> is strictly inside <paramref name="polygon"/>.
        /// </summary>
        private static bool PointInPolygon2D(Vector2 point, Vector2[] polygon)
        {
            int n = polygon.Length;
            bool inside = false;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 pi = polygon[i], pj = polygon[j];
                if (((pi.y > point.y) != (pj.y > point.y)) &&
                    (point.x < (pj.x - pi.x) * (point.y - pi.y) / (pj.y - pi.y) + pi.x))
                {
                    inside = !inside;
                }
            }
            return inside;
        }

        /// <summary>
        /// Returns the shortest distance from <paramref name="point"/> to any edge of
        /// <paramref name="polygon"/>. Useful for boundary-tolerance checks when the
        /// ray-cast test is unreliable near concave or scalloped edges.
        /// </summary>
        private static float DistToPolygon2D(Vector2 point, Vector2[] polygon)
        {
            int n = polygon.Length;
            float minDist = float.MaxValue;
            for (int i = 0, j = n - 1; i < n; j = i++)
            {
                Vector2 a = polygon[j];
                Vector2 b = polygon[i];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(point - a, ab) / (ab.sqrMagnitude + 1e-10f));
                float d = (a + t * ab - point).magnitude;
                if (d < minDist) minDist = d;
            }
            return minDist;
        }

        /// <summary>
        /// Inserts each lattice point as a Steiner vertex into the existing ear-clipped mesh.
        /// NOTE: This method is only used on the non-lattice code path for legacy compatibility.
        /// When <see cref="enableInteriorLattice"/> is true the grid mesh produced by
        /// <see cref="BuildInteriorGridMesh"/> already has dense interior vertices, so this is
        /// never called from <see cref="SetupLattice"/>.
        /// </summary>
        private void InjectLatticeVerticesIntoMesh()
        {
            if (_latticePoints == null || _latticePoints.Length == 0) return;
            if (softMesh == null || baseVertices == null) return;

            // Work on mutable lists so we can grow them as we insert Steiner points.
            var verts = new List<Vector3>(baseVertices);
            var uvs = new List<Vector2>(softMesh.uv);
            var tris = new List<int>(softMesh.triangles);

            foreach (GameObject lp in _latticePoints)
            {
                if (lp == null) continue;

                // Lattice point in local space.
                Vector2 pt = transform.InverseTransformPoint(lp.transform.position);

                // Find the triangle that contains this point.
                int hostTri = -1;
                for (int t = 0; t < tris.Count; t += 3)
                {
                    int ia = tris[t], ib = tris[t + 1], ic = tris[t + 2];
                    Vector2 a = verts[ia], b = verts[ib], c = verts[ic];
                    if (PointInTriangle2D(pt, a, b, c))
                    {
                        hostTri = t;
                        break;
                    }
                }

                // If the point lands outside all triangles (can happen for boundary lattice
                // points on concave sprites), find the nearest triangle centroid instead.
                if (hostTri < 0)
                {
                    float bestDist = float.MaxValue;
                    for (int t = 0; t < tris.Count; t += 3)
                    {
                        int ia = tris[t], ib = tris[t + 1], ic = tris[t + 2];
                        Vector2 centroid = ((Vector2)verts[ia] + (Vector2)verts[ib] + (Vector2)verts[ic]) / 3f;
                        float d = (centroid - pt).sqrMagnitude;
                        if (d < bestDist) { bestDist = d; hostTri = t; }
                    }
                }

                if (hostTri < 0) continue; // empty mesh — shouldn't happen

                int i0 = tris[hostTri],
                    i1 = tris[hostTri + 1],
                    i2 = tris[hostTri + 2];

                Vector3 v0 = verts[i0], v1 = verts[i1], v2 = verts[i2];
                Vector2 uv0 = uvs[i0], uv1 = uvs[i1], uv2 = uvs[i2];

                // Barycentric coordinates of pt inside (v0,v1,v2).
                Vector3 bary = Barycentric2D(pt, v0, v1, v2);
                bary.x = Mathf.Clamp01(bary.x);
                bary.y = Mathf.Clamp01(bary.y);
                bary.z = Mathf.Clamp01(bary.z);

                Vector3 newVert = new Vector3(pt.x, pt.y, 0f);
                Vector2 newUV = uv0 * bary.x + uv1 * bary.y + uv2 * bary.z;

                int newIdx = verts.Count;
                verts.Add(newVert);
                uvs.Add(newUV);

                // Remove host triangle and replace with 3 sub-triangles.
                tris.RemoveRange(hostTri, 3);
                tris.AddRange(new[] { i0, i1, newIdx });
                tris.AddRange(new[] { i1, i2, newIdx });
                tris.AddRange(new[] { i2, i0, newIdx });
            }

            // Update mesh and runtime arrays.
            baseVertices = verts.ToArray();
            vertexCount = baseVertices.Length;

            softMesh.Clear();
            softMesh.vertices = baseVertices;
            softMesh.triangles = tris.ToArray();
            softMesh.uv = uvs.ToArray();
            softMesh.RecalculateNormals();
            softMesh.RecalculateBounds();

            // Refresh the MeshFilter so the new vertex layout is uploaded to the GPU.
            if (meshChild != null)
            {
                MeshFilter mf = meshChild.GetComponent<MeshFilter>();
                if (mf != null) mf.sharedMesh = softMesh;
            }

            // Reallocate legacy deformation arrays to match the new vertex count.
            // They are unused while Voronoi is active but must have the right size.
            vertexOffsets = new Vector3[vertexCount, pointCount];
            vertexWeights = new float[vertexCount, pointCount];

            Debug.Log($"[SpriteSoftBody2D] '{name}' Injected {_latticePoints.Length} lattice Steiner vertices → {vertexCount} total mesh vertices, {tris.Count / 3} triangles.");
        }

        /// <summary>Returns true when point <paramref name="p"/> lies inside or on triangle (a,b,c).</summary>
        private static bool PointInTriangle2D(Vector2 p, Vector2 a, Vector2 b, Vector2 c)
        {
            float d1 = EarClipSign(p, a, b);
            float d2 = EarClipSign(p, b, c);
            float d3 = EarClipSign(p, c, a);
            bool hasNeg = d1 < 0f || d2 < 0f || d3 < 0f;
            bool hasPos = d1 > 0f || d2 > 0f || d3 > 0f;
            return !(hasNeg && hasPos);
        }

        /// <summary>Barycentric coordinates of <paramref name="p"/> relative to triangle (a,b,c).</summary>
        private static Vector3 Barycentric2D(Vector2 p, Vector3 a, Vector3 b, Vector3 c)
        {
            Vector2 v0 = b - a, v1 = c - a, v2 = p - (Vector2)a;
            float d00 = Vector2.Dot(v0, v0);
            float d01 = Vector2.Dot(v0, v1);
            float d11 = Vector2.Dot(v1, v1);
            float d20 = Vector2.Dot(v2, v0);
            float d21 = Vector2.Dot(v2, v1);
            float denom = d00 * d11 - d01 * d01;
            if (Mathf.Abs(denom) < 1e-10f) return new Vector3(1f / 3f, 1f / 3f, 1f / 3f);
            float v = (d11 * d20 - d01 * d21) / denom;
            float w = (d00 * d21 - d01 * d20) / denom;
            return new Vector3(1f - v - w, v, w);
        }

        /// <summary>
        /// Builds the per-vertex deformation map for the lattice mesh.
        ///
        /// Two strategies are used depending on <see cref="latticeArrangement"/>:
        ///
        /// <b>Radial</b> — direct 1:1 map.
        ///   BuildMeshChild (Radial path) places mesh vertex i at the exact rest position of
        ///   physics handle i (outer ring for i &lt; pointCount, lattice ring otherwise).
        ///   Each vertex therefore maps to its handle with weight 1.0 and zero offset.
        ///   vertexCount must equal hCount; if it doesn't the mesh is stale and Setup must be
        ///   re-run.
        ///
        /// <b>UniformGrid</b> — IDW skinning.
        ///   BuildMeshChild (Grid path) now uses sprite.vertices/triangles directly so the
        ///   rendered mesh is pixel-perfect.  Because sprite vertices are not 1:1 with the
        ///   grid physics handles, we fall back to Inverse Distance Weighting: each sprite
        ///   vertex is bound to the K nearest handles with normalised 1/d² weights and a
        ///   baked rest-offset so DeformMesh can blend handle displacements correctly.
        ///
        /// Handle index encoding (both strategies):
        ///   0 .. pointCount-1            → outer ring physicsPoints[i]
        ///   pointCount .. pointCount+L-1 → _latticePoints[i - pointCount]
        /// </summary>
        private void BuildLatticeVertexMap()
        {
            if (baseVertices == null || physicsPoints == null || _latticePoints == null) return;
            if (softMesh == null) return;

            int oCount = pointCount;
            int lCount = _latticePoints.Length;
            int hCount = oCount + lCount;

            if (latticeArrangement == LatticeArrangement.UniformGrid ||
                latticeArrangement == LatticeArrangement.SkinnedMeshVertices)
            {
                // ── Grid / SkinnedMeshVertices: IDW skinning against all handles ──────────────────
                // Collect all handle rest positions in centroid-relative space.
                var handleRest = new Vector3[hCount];
                for (int i = 0; i < oCount; i++)
                    handleRest[i] = new Vector3(_localSpawnPositions[i].x, _localSpawnPositions[i].y, 0f);

                if (_latticeLocalRestPositions != null && _latticeLocalRestPositions.Length == lCount)
                {
                    for (int i = 0; i < lCount; i++)
                        handleRest[oCount + i] = new Vector3(
                            _latticeLocalRestPositions[i].x, _latticeLocalRestPositions[i].y, 0f);
                }
                else
                {
                    // First-frame fallback: read current positions (rest positions not yet serialised).
                    for (int i = 0; i < lCount; i++)
                    {
                        handleRest[oCount + i] = _latticePoints[i] != null
                            ? (Vector3)transform.InverseTransformPoint(_latticePoints[i].transform.position)
                            : Vector3.zero;
                    }
                }

                // Option A: use configurable K and power when IDW Tuning is enabled, otherwise defaults.
                int K       = (enableIDWTuning && idwNeighborCount >= 2) ? idwNeighborCount : 4;
                float power = enableIDWTuning ? idwPower : 2f;
                int kActual = Mathf.Min(K, hCount);
                _voronoiOwner  = new int[vertexCount][];
                _voronoiOffset = new Vector3[vertexCount][];
                _voronoiWeight = new float[vertexCount][];

                for (int v = 0; v < vertexCount; v++)
                {
                    Vector3 vPos = baseVertices[v]; // centroid-relative rest position

                    // Find K nearest handles.
                    int[]   nearIdx  = new int[kActual];
                    float[] nearDist = new float[kActual];
                    for (int k = 0; k < kActual; k++) nearDist[k] = float.MaxValue;

                    for (int h = 0; h < hCount; h++)
                    {
                        float d = (handleRest[h] - vPos).magnitude;
                        for (int k = 0; k < kActual; k++)
                        {
                            if (d < nearDist[k])
                            {
                                for (int m = kActual - 1; m > k; m--)
                                { nearDist[m] = nearDist[m - 1]; nearIdx[m] = nearIdx[m - 1]; }
                                nearDist[k] = d; nearIdx[k] = h;
                                break;
                            }
                        }
                    }

                    // Compute and normalise IDW weights.
                    float totalW = 0f;
                    var rawW = new float[kActual];
                    for (int k = 0; k < kActual; k++)
                    {
                        rawW[k] = 1f / Mathf.Pow(nearDist[k] + 1e-5f, power);
                        totalW += rawW[k];
                    }

                    _voronoiOwner[v]  = new int[kActual];
                    _voronoiWeight[v] = new float[kActual];
                    _voronoiOffset[v] = new Vector3[kActual];
                    for (int k = 0; k < kActual; k++)
                    {
                        _voronoiOwner[v][k]  = nearIdx[k];
                        _voronoiWeight[v][k] = rawW[k] / totalW;
                        // Rest-offset: baked displacement so at rest the blend equals vPos exactly.
                        // DeformMesh blends: Σ weight[k] * (currentHandlePos[k] + restOffset[k])
                        _voronoiOffset[v][k] = vPos - handleRest[nearIdx[k]];
                    }
                }

                Debug.Log($"[SpriteSoftBody2D] '{name}' Grid lattice vertex map: {vertexCount} sprite " +
                          $"vertices → IDW-skinned to {hCount} handles ({oCount} outer + {lCount} grid).");
            }
            else
            {
                // ── Radial: direct 1:1 map ────────────────────────────────────────
                // The Radial mesh was built with vertex i at handle i's rest position,
                // so weight = 1, offset = zero, owner = v is exactly correct.
                if (vertexCount != hCount)
                {
                    Debug.LogWarning($"[SpriteSoftBody2D] '{name}' BuildLatticeVertexMap (Radial): " +
                                     $"vertex count ({vertexCount}) ≠ handle count ({hCount}). Re-run Setup.");
                    _voronoiOwner = null;
                    _voronoiOffset = null;
                    _voronoiWeight = null;
                    return;
                }

                _voronoiOwner  = new int[vertexCount][];
                _voronoiOffset = new Vector3[vertexCount][];
                _voronoiWeight = new float[vertexCount][];

                for (int v = 0; v < vertexCount; v++)
                {
                    _voronoiOwner[v]  = new int[]     { v };
                    _voronoiOffset[v] = new Vector3[] { Vector3.zero };
                    _voronoiWeight[v] = new float[]   { 1f };
                }

                Debug.Log($"[SpriteSoftBody2D] '{name}' Radial lattice vertex map: {vertexCount} vertices → " +
                          $"{hCount} handles ({oCount} outer + {lCount} lattice), direct 1:1.");
            }

            BuildMeshNeighbors();
        }

        /// <summary>
        /// Builds a per-vertex adjacency list from the current <see cref="softMesh"/> triangles.
        /// Used by the Laplacian mesh smoothing post-process in <see cref="DeformMesh"/>.
        /// Only allocates when <see cref="enableLaplacianSmoothing"/> is true; otherwise
        /// clears the map to avoid wasted memory. Safe to call redundantly after any vertex-map build.
        /// </summary>
        private void BuildMeshNeighbors()
        {
            if (softMesh == null || !enableLaplacianSmoothing)
            {
                _meshNeighbors = null;
                return;
            }

            int[] tris = softMesh.triangles;
            int   vc   = softMesh.vertexCount;
            var   sets = new System.Collections.Generic.HashSet<int>[vc];
            for (int i = 0; i < vc; i++) sets[i] = new System.Collections.Generic.HashSet<int>();

            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                sets[a].Add(b); sets[a].Add(c);
                sets[b].Add(a); sets[b].Add(c);
                sets[c].Add(a); sets[c].Add(b);
            }

            _meshNeighbors = new int[vc][];
            for (int i = 0; i < vc; i++)
            {
                _meshNeighbors[i] = new int[sets[i].Count];
                sets[i].CopyTo(_meshNeighbors[i]);
            }
        }

        /// <summary>Clears the lattice IDW deformation map so DeformMesh falls back to IDW outer-ring only.</summary>
        private void ClearLatticeVertexMap()
        {
            _voronoiOwner = null;
            _voronoiOffset = null;
            _voronoiWeight = null;
        }

        /// <summary>
        /// Reconnect lattice bodies after a domain reload (called from TryReconnectExistingSetup).
        /// Prefers the serialized direct references cached by Setup(); falls back to a hierarchy
        /// search only when those references are missing (e.g. first run after this change, or
        /// a scene saved before serialization was added).  Then rebuilds the vertex weight map.
        /// </summary>
        private void ReconnectLattice()
        {
            // ── Lattice physics points ─────────────────────────────────────────────
            // Use serialized references when available; they survive domain reloads without searching.
            bool latticePointsValid = _latticePoints != null && _latticePoints.Length > 0
                                      && _latticePoints[0] != null;

            if (!latticePointsValid)
            {
                // Fallback: locate by hierarchy name (pre-serialization scenes, or first run).
                Transform latticeTr = transform.Find("SoftBody_Lattice");
                if (latticeTr == null) return;

                _latticeContainer = latticeTr.gameObject;
                var bodies = latticeTr.GetComponentsInChildren<Rigidbody2D>();
                _latticePoints = new GameObject[bodies.Length];
                _latticeBodies = new Rigidbody2D[bodies.Length];
                for (int i = 0; i < bodies.Length; i++)
                {
                    _latticeBodies[i] = bodies[i];
                    _latticePoints[i] = bodies[i].gameObject;
                }
            }
            else
            {
                // References are already valid — just ensure _latticeBodies is wired up
                // (it's serialized too, but guard against nulls from older scene data).
                if (_latticeBodies == null || _latticeBodies.Length != _latticePoints.Length)
                {
                    _latticeBodies = new Rigidbody2D[_latticePoints.Length];
                    for (int i = 0; i < _latticePoints.Length; i++)
                        if (_latticePoints[i] != null)
                            _latticeBodies[i] = _latticePoints[i].GetComponent<Rigidbody2D>();
                }
            }

            // ── Lattice rest anchors ───────────────────────────────────────────────
            if (useLatticeRestSprings)
            {
                bool restPointsValid = _latticeRestPoints != null && _latticeRestPoints.Length > 0
                                       && _latticeRestPoints[0] != null;

                if (!restPointsValid)
                {
                    // Fast path: anchors still under the original container (no bone tracking).
                    Transform restTr = transform.Find("SoftBody_LatticeRest");
                    if (restTr != null)
                    {
                        _latticeRestContainer = restTr.gameObject;
                        var restBodies = restTr.GetComponentsInChildren<Rigidbody2D>();
                        _latticeRestPoints = new GameObject[restBodies.Length];
                        _latticeRestBodies = new Rigidbody2D[restBodies.Length];
                        for (int i = 0; i < restBodies.Length; i++)
                        {
                            _latticeRestBodies[i] = restBodies[i];
                            _latticeRestPoints[i] = restBodies[i].gameObject;
                        }
                    }
                    else if (_latticePoints != null && _latticePoints.Length > 0)
                    {
                        // Fallback path: bone tracking has reparented the lattice rest anchors
                        // away from "SoftBody_LatticeRest" and into per-bone containers on the rig.
                        // Recover them via the SpringJoint2D.connectedBody reference on each
                        // lattice physics point — the same strategy used for ring rest points.
                        _latticeRestPoints = new GameObject[_latticePoints.Length];
                        _latticeRestBodies = new Rigidbody2D[_latticePoints.Length];

                        for (int i = 0; i < _latticePoints.Length; i++)
                        {
                            if (_latticePoints[i] == null) continue;
                            string expectedName = $"LatticeRest_{i}";
                            foreach (SpringJoint2D sj in _latticePoints[i].GetComponents<SpringJoint2D>())
                            {
                                if (sj.connectedBody != null &&
                                    sj.connectedBody.gameObject.name == expectedName)
                                {
                                    _latticeRestPoints[i] = sj.connectedBody.gameObject;
                                    _latticeRestBodies[i] = sj.connectedBody;
                                    break;
                                }
                            }
                        }

                        Debug.Log($"[SpriteSoftBody2D] '{name}': Lattice rest anchors recovered via SpringJoint2D fallback " +
                                  $"(bone-tracking reparented). Found {System.Array.FindAll(_latticeRestPoints, p => p != null).Length}/{_latticePoints.Length}.");
                    }
                }
                else
                {
                    // Serialized references are valid — ensure _latticeRestBodies is wired.
                    if (_latticeRestBodies == null || _latticeRestBodies.Length != _latticeRestPoints.Length)
                    {
                        _latticeRestBodies = new Rigidbody2D[_latticeRestPoints.Length];
                        for (int i = 0; i < _latticeRestPoints.Length; i++)
                            if (_latticeRestPoints[i] != null)
                                _latticeRestBodies[i] = _latticeRestPoints[i].GetComponent<Rigidbody2D>();
                    }
                }
            }

            // Rebuild the Voronoi deformation map so DeformMesh uses lattice points as region owners.
            if (renderMode == SoftBodyRenderMode.MeshDeformation
                && baseVertices != null && softMesh != null)
            {
                BuildLatticeVertexMap();
            }
        }

        // ─── Bone Tracking ────────────────────────────────────────────────────────

        /// <summary>
        /// Sets up bone tracking in two layers:
        ///
        /// Layer 1 — Parenting (always active when useBoneTracking is ON):
        ///   Each kinematic rest anchor is reparented under a named container that is itself
        ///   a child of the nearest bone transform.  The anchor's world-space offset is preserved
        ///   as a local offset, so it translates and rotates with the bone for free.
        ///
        /// Layer 2 — SpriteSkin vertex sampling (when useSpriteSkinVertexSampling is also ON):
        ///   SpriteSkin is kept enabled with forceCpuDeformation so its full linear blend skinning
        ///   output is available on the CPU every physics step.  For each rest anchor we find its
        ///   nearest sprite mesh vertex at rest time and store the index.  DriveBoneTrackingAnchors()
        ///   reads the current deformed positions from that buffer and calls MovePosition() on the
        ///   kinematic body so the anchor tracks multi-bone blended joint positions precisely,
        ///   not just the single nearest bone.
        ///
        /// Must be called after SpawnRestPoints() and SetupLattice().
        /// </summary>
        private void SetupBoneTracking()
        {
            // ── Resolve SpriteSkin ────────────────────────────────────────────────
            if (boneTrackingSpriteSkin == null)
                boneTrackingSpriteSkin = GetComponent<SpriteSkin>();

            if (boneTrackingSpriteSkin == null)
            {
                Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Use Bone Tracking is ON but no SpriteSkin found. Bone tracking disabled.");
                useBoneTracking = false;
                return;
            }

            if (restPoints == null || restPointBodies == null)
            {
                Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Bone Tracking requires Use Rest Position Springs. Enable it and re-setup.");
                useBoneTracking = false;
                return;
            }

            Transform[] bones = boneTrackingSpriteSkin.boneTransforms;
            if (bones == null || bones.Length == 0)
            {
                Debug.LogWarning($"[SpriteSoftBody2D] '{name}': Bone Tracking — SpriteSkin has no bone transforms assigned.");
                useBoneTracking = false;
                return;
            }

            // Cache for use outside SetupBoneTracking (e.g. FinaliseLatticeSetup).
            _boneTransforms = bones;

            // ── Configure SpriteSkin ──────────────────────────────────────────────
            if (useSpriteSkinVertexSampling)
            {
                // Keep SpriteSkin ENABLED so it continues to compute deformed vertices.
                // forceCpuDeformation ensures the CPU buffer is always written even when
                // the SpriteRenderer is off-screen or disabled.
                boneTrackingSpriteSkin.enabled          = true;
                boneTrackingSpriteSkin.forceCpuDeformation = true;

                // Hide the SpriteRenderer — the soft body's child MeshRenderer is the visible output.
                SpriteRenderer sr = GetComponent<SpriteRenderer>();
                if (sr != null)
                {
                    _spriteRendererWasEnabled = sr.enabled;
                    sr.enabled = false;
                }
            }
            else
            {
                // Vertex sampling off: disable SpriteSkin to avoid concurrent mesh writes.
                boneTrackingSpriteSkin.enabled = false;
            }

            // ── Helper: find the nearest non-null bone to a world position ─────────
            Transform NearestBone(Vector3 worldPos)
            {
                Transform best     = null;
                float     bestDist = float.MaxValue;
                foreach (Transform b in bones)
                {
                    if (b == null) continue;
                    float d = Vector3.Distance(worldPos, b.position);
                    if (d < bestDist) { bestDist = d; best = b; }
                }
                return best;
            }

            // ── Helper: get-or-create a named container child of a bone ──────────
            Dictionary<Transform, GameObject> containerCache = new Dictionary<Transform, GameObject>();
            GameObject GetOrCreateContainer(Transform bone, string prefix, List<GameObject> tracker)
            {
                if (containerCache.TryGetValue(bone, out GameObject existing))
                    return existing;
                GameObject c = new GameObject($"{prefix}({bone.name})({gameObject.name})");
                c.transform.SetParent(bone, false);
                containerCache[bone] = c;
                tracker.Add(c);
                return c;
            }

            // ── Layer 1: Reparent ring rest anchors ───────────────────────────────
            _restAnchorOriginalParents = new Transform[pointCount];
            _boneRestContainers        = new List<GameObject>();
            containerCache.Clear();

            for (int i = 0; i < pointCount; i++)
            {
                if (restPoints[i] == null) continue;
                Transform anchor    = restPoints[i].transform;
                Transform bone      = NearestBone(anchor.position);
                if (bone == null) continue;
                GameObject container = GetOrCreateContainer(bone, "SoftBody_RestAnchors", _boneRestContainers);
                _restAnchorOriginalParents[i] = anchor.parent;
                anchor.SetParent(container.transform, true);
            }

            // ── Layer 1: Reparent lattice rest anchors ────────────────────────────
            if (enableInteriorLattice && useLatticeRestSprings
                && _latticeRestPoints != null && _latticeRestPoints.Length > 0)
            {
                int lCount = _latticeRestPoints.Length;
                _latticeRestAnchorOriginalParents = new Transform[lCount];
                _boneLatticeRestContainers        = new List<GameObject>();
                containerCache.Clear();

                for (int i = 0; i < lCount; i++)
                {
                    if (_latticeRestPoints[i] == null) continue;
                    Transform anchor    = _latticeRestPoints[i].transform;
                    Transform bone      = NearestBone(anchor.position);
                    if (bone == null) continue;
                    GameObject container = GetOrCreateContainer(bone, "SoftBody_LatticeRest", _boneLatticeRestContainers);
                    _latticeRestAnchorOriginalParents[i] = anchor.parent;
                    anchor.SetParent(container.transform, true);
                }
            }

            // ── Layer 2: Build sprite vertex index map for SpriteSkin sampling ────
            if (useSpriteSkinVertexSampling)
            {
                SpriteRenderer sr     = GetComponent<SpriteRenderer>();
                Sprite         sprite = sr != null ? sr.sprite : null;

                if (sprite == null)
                {
                    Debug.LogWarning($"[SpriteSoftBody2D] '{name}': useSpriteSkinVertexSampling is ON but no Sprite found on SpriteRenderer. Vertex sampling disabled.");
                    useSpriteSkinVertexSampling = false;
                }
                else
                {
                    // sprite.vertices are in the SpriteRenderer's local (object) space.
                    Vector2[] spriteVerts = sprite.vertices;
                    int        vertCount  = spriteVerts.Length;

                    // Pre-allocate the deformed vertex buffer — filled each FixedUpdate.
                    _spriteSkinVertexBuffer = new Vector3[vertCount];

                    // For each rest anchor, find the sprite vertex whose rest local-space
                    // position is nearest to the anchor's current local-space position.
                    // This vertex index is looked up in the deformed buffer every physics step.
                    int FindNearestVertex(Vector3 anchorWorldPos)
                    {
                        Vector3 anchorLocal = transform.InverseTransformPoint(anchorWorldPos);
                        int   bestIdx  = 0;
                        float bestDist = float.MaxValue;
                        for (int v = 0; v < vertCount; v++)
                        {
                            float d = Vector2.Distance(anchorLocal, spriteVerts[v]);
                            if (d < bestDist) { bestDist = d; bestIdx = v; }
                        }
                        return bestIdx;
                    }

                    // Ring points.
                    _ringPointVertexIndices = new int[pointCount];
                    for (int i = 0; i < pointCount; i++)
                    {
                        if (restPoints[i] == null) continue;
                        _ringPointVertexIndices[i] = FindNearestVertex(restPoints[i].transform.position);
                    }

                    // Lattice rest points.
                    if (enableInteriorLattice && useLatticeRestSprings
                        && _latticeRestPoints != null && _latticeRestPoints.Length > 0)
                    {
                        int lCount = _latticeRestPoints.Length;
                        _latticePointVertexIndices = new int[lCount];
                        for (int i = 0; i < lCount; i++)
                        {
                            if (_latticeRestPoints[i] == null) continue;
                            _latticePointVertexIndices[i] = FindNearestVertex(_latticeRestPoints[i].transform.position);
                        }
                    }
                }
            }

            int ringCount          = pointCount;
            int latticeCount       = (_latticeRestPoints != null) ? _latticeRestPoints.Length : 0;
            int boneContainerCount = (_boneRestContainers?.Count ?? 0) + (_boneLatticeRestContainers?.Count ?? 0);
            Debug.Log($"[SpriteSoftBody2D] '{name}': Bone tracking set up — {bones.Length} bones, " +
                      $"{ringCount} ring + {latticeCount} lattice anchors grouped into {boneContainerCount} bone containers. " +
                      $"SpriteSkin vertex sampling: {useSpriteSkinVertexSampling}.");
        }

        /// <summary>
        /// Called every FixedUpdate when useSpriteSkinVertexSampling is ON.
        /// Reads the SpriteSkin deformed vertex buffer and MovePositions each kinematic rest anchor
        /// to exactly where the skin computed it should be this frame.
        ///
        /// This is additive on top of the parenting layer — the anchor is already roughly in the
        /// right place because its parent is a bone container.  MovePosition overrides that with
        /// the multi-bone blended position, giving correct behaviour at joint boundaries where a
        /// single bone parent would otherwise drift.
        ///
        /// boneTrackingStrength &lt; 1 lerps the anchor toward the target, producing intentional lag
        /// for fleshy secondary dynamics.
        /// </summary>
        private void DriveBoneTrackingAnchors()
        {
            if (boneTrackingSpriteSkin == null) return;
            if (!boneTrackingSpriteSkin.HasCurrentDeformedVertices()) return;
            if (_spriteSkinVertexBuffer == null) return;

            // Fill the pre-allocated buffer from the SpriteSkin enumerable.
            // The enumerable is backed by a native buffer, so this is allocation-free after setup.
            int idx = 0;
            foreach (Vector3 v in boneTrackingSpriteSkin.GetDeformedVertexPositionData())
            {
                if (idx >= _spriteSkinVertexBuffer.Length) break;
                _spriteSkinVertexBuffer[idx++] = v;
            }

            // ── Drive ring rest anchors ───────────────────────────────────────────
            if (restPointBodies != null && _ringPointVertexIndices != null)
            {
                for (int i = 0; i < pointCount; i++)
                {
                    if (restPointBodies[i] == null) continue;
                    int vi = _ringPointVertexIndices[i];
                    if (vi < 0 || vi >= _spriteSkinVertexBuffer.Length) continue;

                    // Deformed positions are in the SpriteRenderer's local space — transform to world.
                    Vector2 worldTarget = transform.TransformPoint(_spriteSkinVertexBuffer[vi]);

                    if (boneTrackingStrength >= 0.9999f)
                        restPointBodies[i].MovePosition(worldTarget);
                    else
                        restPointBodies[i].MovePosition(
                            Vector2.Lerp(restPointBodies[i].position, worldTarget, boneTrackingStrength));
                }
            }

            // ── Drive lattice rest anchors ────────────────────────────────────────
            if (enableInteriorLattice && useLatticeRestSprings
                && _latticeRestBodies != null && _latticePointVertexIndices != null)
            {
                int lCount = Mathf.Min(_latticeRestBodies.Length, _latticePointVertexIndices.Length);
                for (int i = 0; i < lCount; i++)
                {
                    if (_latticeRestBodies[i] == null) continue;
                    if (_latticePointFrozen != null && i < _latticePointFrozen.Length && _latticePointFrozen[i]) continue;
                    int vi = _latticePointVertexIndices[i];
                    if (vi < 0 || vi >= _spriteSkinVertexBuffer.Length) continue;

                    Vector2 worldTarget = transform.TransformPoint(_spriteSkinVertexBuffer[vi]);

                    if (boneTrackingStrength >= 0.9999f)
                        _latticeRestBodies[i].MovePosition(worldTarget);
                    else
                        _latticeRestBodies[i].MovePosition(
                            Vector2.Lerp(_latticeRestBodies[i].position, worldTarget, boneTrackingStrength));
                }
            }
        }


        /// <summary>Destroys the lattice container and clears all references.</summary>
        private void CleanupLattice()
        {
            if (_latticeContainer != null) SafeDestroy(_latticeContainer);
            DestroyChildByName("SoftBody_Lattice");
            _latticeContainer = null;
            _latticePoints = null;
            _latticeBodies = null;
            _latticeRingSizes = null;
            _latticeLocalRestPositions = null;

            if (_latticeRestContainer != null) SafeDestroy(_latticeRestContainer);
            DestroyChildByName("SoftBody_LatticeRest");
            _latticeRestContainer = null;
            _latticeRestPoints = null;
            _latticeRestBodies = null;

            ClearLatticeVertexMap();
        }

        // ── Lattice helpers ───────────────────────────────────────────────────────

        /// <summary>
        /// Adds a SpringJoint2D between two lattice GameObjects with auto-distance.
        /// </summary>
        private void AddLatticeSpring(GameObject from, GameObject to, float freq)
        {
            SpringJoint2D sj = from.AddComponent<SpringJoint2D>();
            sj.connectedBody = to.GetComponent<Rigidbody2D>();
            sj.autoConfigureDistance = true;
            sj.frequency = freq;
            sj.dampingRatio = latticeDampingRatio;
            sj.enableCollision = false;
        }

        /// <summary>
        /// Finds the flat index in <see cref="_latticePoints"/> (within the slice
        /// <summary>
        /// Finds the index of the single nearest lattice point in the slice
        /// [<paramref name="start"/>, <paramref name="start"/>+<paramref name="count"/>))
        /// whose world position is closest to <paramref name="worldPos"/>.
        /// </summary>
        private int LatticeNearestPoint(Vector3 worldPos, int start, int count)
        {
            int best = start;
            float bestSq = float.MaxValue;
            for (int i = start; i < start + count; i++)
            {
                float sq = (_latticePoints[i].transform.position - worldPos).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }

        /// <summary>
        /// Finds the index in <see cref="physicsPoints"/> (the outer soft-body ring)
        /// whose world position is closest to <paramref name="worldPos"/>.
        /// </summary>
        private int LatticeNearestOuterPoint(Vector3 worldPos)
        {
            int best = 0;
            float bestSq = float.MaxValue;
            for (int i = 0; i < pointCount; i++)
            {
                if (physicsPoints[i] == null) continue;
                float sq = (physicsPoints[i].transform.position - worldPos).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = i; }
            }
            return best;
        }

        // ── Lattice gizmos ────────────────────────────────────────────────────────

        // Called from the existing OnDrawGizmos block via a #if-free hook.
        // We draw after the main gizmo pass so it overlays cleanly.
        private void OnDrawGizmosLattice()
        {
            if (!showGizmos || !enableInteriorLattice) return;

            // ── Post-setup: draw live physics point positions ─────────────────────
            if (_latticePoints != null && isSetup)
            {
                float worldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));

                for (int i = 0; i < _latticePoints.Length; i++)
                {
                    if (_latticePoints[i] == null) continue;

                    bool oob = _latticePointOutOfMorphBounds != null
                               && i < _latticePointOutOfMorphBounds.Length
                               && _latticePointOutOfMorphBounds[i];

                    Gizmos.color = oob
                        ? new Color(1f, 0.15f, 0.15f, 0.6f)
                        : new Color(0.6f, 1f, 0.6f, 0.5f);

                    // Draw a flat 2D circle representing the actual collider radius.
                    float drawRadius = latticePointRadius * worldScale;
                    DrawGizmoCircle(_latticePoints[i].transform.position, drawRadius, 12);
                }

                // Draw per-point morph bound circles for lattice in PerPointRadius mode.
                if (enableMorphBounds && morphBoundsMode == MorphBoundsMode.PerPointRadius)
                {
                    for (int i = 0; i < _latticePoints.Length; i++)
                    {
                        if (_latticePoints[i] == null) continue;

                        // Prefer the live lattice rest anchor so the circle follows the bone.
                        // Use transform.position — parented under a bone container, always current.
                        // rb.position (Rigidbody2D.position) lags one physics step when read in OnDrawGizmos.
                        Vector3 restWorld;
                        if (_latticeRestPoints != null
                            && i < _latticeRestPoints.Length
                            && _latticeRestPoints[i] != null)
                        {
                            restWorld = _latticeRestPoints[i].transform.position;
                        }
                        else if (_latticeLocalRestPositions != null && i < _latticeLocalRestPositions.Length)
                        {
                            // Centroid-relative → world via SpawnLocalToWorld.
                            restWorld = SpawnLocalToWorld(_latticeLocalRestPositions[i]);
                        }
                        else
                        {
                            restWorld = _latticePoints[i].transform.position;
                        }

                        bool oob = _latticePointOutOfMorphBounds != null
                                   && i < _latticePointOutOfMorphBounds.Length
                                   && _latticePointOutOfMorphBounds[i];

                        Gizmos.color = oob
                            ? new Color(1f, 0.15f, 0.15f, 0.5f)
                            : new Color(0.4f, 0.9f, 1f, 0.35f);
                        DrawGizmoCircle(restWorld, morphPointRadius * worldScale, 16);
                    }
                }

                return;
            }

            // ── Pre-setup preview: compute and draw where points will land ─────────
            // We need a ring outline to clip the grid against.  Use the serialised
            // _localSpawnPositions if already resolved, otherwise resolve now (read-only).
#if UNITY_EDITOR
            if (!Application.isPlaying)
            {
                Vector2[] ring = (_localSpawnPositions != null && _localSpawnPositions.Length >= 3)
                    ? _localSpawnPositions
                    : ResolveSpawnPositions();

                if (ring == null || ring.Length < 3) return;

                // _outlineCentroid may not be serialised yet; recompute it from the ring.
                Vector2 centroid = Vector2.zero;
                foreach (var p in ring) centroid += p;
                centroid /= ring.Length;
                // ring positions are already centroid-relative (ResolveSpawnPositions subtracts centroid).
                // To pass to GenerateGridInteriorPoints we need pivot-relative polygon.
                // _outlineCentroid is serialised after first Setup; fall back to recomputed centroid.
                Vector2 pivotOffset = isSetup ? _outlineCentroid : centroid;

                if (latticeArrangement == LatticeArrangement.UniformGrid)
                {
                    var pivotPolygon = new Vector2[ring.Length];
                    for (int i = 0; i < ring.Length; i++)
                        pivotPolygon[i] = ring[i] + pivotOffset;

                    // Apply the same radius-margin shrink as SetupLattice so the gizmo dots
                    // represent exactly the points that will actually be spawned.
                    float gizmoWorldScale = Mathf.Max(0.0001f, Mathf.Abs(transform.lossyScale.x));
                    float gizmoLocalMargin = latticePointRadius * 2f; // both colliders in local units
                    Vector2[] clippingPolygon = ShrinkPolygonByWorldUnits(
                        InsetPolygon(pivotPolygon, latticeInsetFraction), gizmoLocalMargin);

                    List<Vector2> gridPts = GenerateGridInteriorPoints(clippingPolygon);

                    // Draw outer ring preview (faint yellow)
                    Gizmos.color = new Color(1f, 1f, 0.4f, 0.25f);
                    for (int i = 0; i < ring.Length; i++)
                    {
                        Vector3 a = SpawnLocalToWorld(ring[i]);
                        Vector3 b = SpawnLocalToWorld(ring[(i + 1) % ring.Length]);
                        Gizmos.DrawLine(a, b);
                    }

                    // Draw the effective clipping boundary (cyan) — this is the actual polygon used
                    // by GenerateGridInteriorPoints, accounting for both fraction-inset and radius margin.
                    // Always draw it so the user can see the true spawn boundary.
                    Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.55f);
                    for (int i = 0; i < clippingPolygon.Length; i++)
                    {
                        // clippingPolygon points are pivot-relative; convert to centroid-relative for SpawnLocalToWorld.
                        Vector2 ca = clippingPolygon[i] - pivotOffset;
                        Vector2 cb = clippingPolygon[(i + 1) % clippingPolygon.Length] - pivotOffset;
                        Gizmos.DrawLine(SpawnLocalToWorld(ca), SpawnLocalToWorld(cb));
                    }

                    // Draw grid point previews (green) — circles at full latticePointRadius
                    Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.65f);
                    float previewRadius = latticePointRadius;
                    foreach (var pt in gridPts)
                    {
                        // pt is pivot-relative; convert to centroid-relative for SpawnLocalToWorld.
                        Vector2 centRel = pt - pivotOffset;
                        DrawGizmoCircle(SpawnLocalToWorld(centRel), previewRadius, 12);
                    }
                }
                else if (latticeArrangement == LatticeArrangement.SkinnedMeshVertices)
                {
                    // ── SkinnedMeshVertices pre-setup preview ─────────────────────
                    // All sprite vertices become physics handles — no polygon filtering.
                    // Draw every sprite vertex as a green circle at full latticePointRadius.
                    Sprite previewSprite = GetComponent<SpriteRenderer>()?.sprite;
                    if (previewSprite != null && previewSprite.vertices != null && previewSprite.vertices.Length > 0)
                    {
                        Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.65f);
                        foreach (Vector2 sv in previewSprite.vertices)
                        {
                            // sprite.vertices are pivot-relative; convert to centroid-relative for SpawnLocalToWorld.
                            Vector2 centRel = sv - pivotOffset;
                            DrawGizmoCircle(SpawnLocalToWorld(centRel), latticePointRadius, 12);
                        }
                    }
                }
                else // Radial — show each ring outline and inset boundary preview
                {
                    float outerCeiling = 1f - latticeInsetFraction;

                    // Draw inset boundary (cyan) when active
                    if (latticeInsetFraction > 0f)
                    {
                        Gizmos.color = new Color(0.3f, 0.9f, 1f, 0.55f);
                        var insetRing = SampleScaledOutline(ring, Mathf.Max(3, ring.Length), outerCeiling);
                        for (int i = 0; i < insetRing.Length; i++)
                        {
                            // insetRing positions are centroid-relative — use SpawnLocalToWorld.
                            Gizmos.DrawLine(
                                SpawnLocalToWorld(insetRing[i]),
                                SpawnLocalToWorld(insetRing[(i + 1) % insetRing.Length]));
                        }
                    }

                    // Draw each ring's preview outline (green)
                    Gizmos.color = new Color(0.4f, 1f, 0.4f, 0.35f);
                    for (int i = 0; i < ring.Length; i++)
                    {
                        // ring positions are centroid-relative — use SpawnLocalToWorld.
                        Gizmos.DrawLine(
                            SpawnLocalToWorld(ring[i]),
                            SpawnLocalToWorld(ring[(i + 1) % ring.Length]));
                    }
                }
            }
#endif
        }

    }

} // namespace RoundBoxGames.SpriteSoftBody2D (Interior Lattice partial)
