# SpriteSoftBody2D — User Documentation

## Overview

`SpriteSoftBody2D` is a physics-driven soft body component for Unity 2D. It replaces a `SpriteRenderer` with a deformable physics simulation — a ring of spring-connected physics points that squash, stretch, and bounce in response to collisions. Two render modes are supported: a smooth spline-based fill (`SpriteShapeSpline`) and a direct mesh deformation (`MeshDeformation`).

---

## Requirements & Dependencies

**Unity version:** This revision was developed on Unity **6000.3**. It uses Unity 6 physics APIs. Do not assume Unity 2022.3 compatibility; earlier versions have not been verified for this revision.

Install the packages for the parts you import via **Window → Package Manager → Unity Registry**. These are free Unity packages, not paid Asset Store add-ons.

| Scope | Package | ID | Why it is needed |
|---|---|---|---|
| Core | 2D SpriteShape | `com.unity.2d.spriteshape` | The core references SpriteShape types, even if you select Mesh Deformation. |
| Core | 2D Animation | `com.unity.2d.animation` | The core references `SpriteSkin` for bone tracking. |
| Demos | Input System | `com.unity.inputsystem` | Demo player and interaction scripts. Enable the Input System under **Active Input Handling** when running the demos. |
| Demos | Cinemachine | `com.unity.cinemachine` | Demo camera setup. |
| Demos | Unity UI (uGUI) | `com.unity.ugui` | Demo UI scripts and controls. |
| Optional MCP | Newtonsoft JSON | `com.unity.nuget.newtonsoft-json` | Required to compile the integration if you import `Editor/Mcp`, even if you never start the server. |

The demo bundles its `IPlatformPassenger` interface and does not require Smart Lighting 2D. MCP is not required for soft-body simulation or for the demos.

**Other requirements**
- A `SpriteRenderer` and `Rigidbody2D` on the same GameObject (added automatically via `RequireComponent`)
- The `Custom/SoftBodyFill` shader included with the asset must remain in the project

---

## First-Time Setup — SoftBody Layer

On first import, an Editor script (`SoftBodyLayerSetup.cs`) automatically creates a layer named **"SoftBody"** in the first available slot in your project's layer list. A confirmation log is printed to the Console showing which layer index was assigned.

Once the layer exists:
1. Open **Project Settings → Physics 2D** and configure the Layer Collision Matrix so `SoftBody` points interact (or don't interact) with your other layers as desired.
2. Set the **Point Layer** field on each `SpriteSoftBody2D` component to the `SoftBody` layer.

If all 24 user layer slots are already occupied, a warning is logged with manual instructions.

---

## Quick Start

1. Add `SpriteSoftBody2D` to a GameObject that has a `SpriteRenderer` with a sprite assigned.
2. Choose **Mesh Deformation** (the current default) or **Sprite Shape Spline** under **Render Mode**.
3. If using `SpriteShapeSpline`, assign a **Sprite Shape Profile** asset that has Fill enabled.
4. Click **Setup** in the Inspector to preview the result, or enter Play Mode with **Auto Setup On Start** enabled. A valid existing setup is reused on start.

To preview the ring in Edit Mode, right-click the component header and choose **Setup Soft Body**. Use **Reset Soft Body** to remove all generated children and return to a clean state.

---

## Inspector Reference

### Render Mode

| Field | Default | Description |
|---|---|---|
| **Render Mode** | `MeshDeformation` | `MeshDeformation` uses the sprite’s source mesh and UVs. `SpriteShapeSpline` drives a closed SpriteShape spline and uses a Sprite Shape Profile for its fill. |
| **Sprite Shape Controller** | None | `SpriteShapeSpline` only. Assign an existing `SpriteShapeController` child, or leave empty to let the component create one automatically under a child called `SoftBody_SpriteShape`. |
| **Sprite Shape Profile** | None | `SpriteShapeSpline` only. Optional profile asset assigned to the auto-created controller. Prevents the "Assign a SpriteShapeProfile" console warning. Leave empty if you prefer to assign it manually. |
| **Spline Tangent Strength** | `0.33` | `SpriteShapeSpline` only. Controls the length of the Catmull-Rom tangent at each spline control point. Higher values produce more rounded, balloon-like curves. Range 0.1–1.0. |

---

### Body

| Field | Default | Description |
|---|---|---|
| **Point Count** | `12` | Number of physics ring points. More points give a smoother silhouette and finer deformation detail but increase physics cost. Values between 8 and 24 cover most use cases. |
| **Body Radius** | `0.5` | Radius of the circular ring in local units. Overridden automatically when **Auto Size From Sprite** is enabled. |
| **Auto Size From Sprite** | `true` | Derives `bodyRadius` from the sprite's bounding-box half-extent at setup time. Disable to set the radius manually. |
| **Use Sprite Silhouette** | `false` | Distributes ring points along the sprite's physics outline instead of a uniform circle. Requires the sprite to have a Physics Shape — open Sprite Editor → Physics Shape and generate one. Falls back to circular if none is found. Recommended for non-circular shapes (e.g. a sponge, a blob, a crescent). |
| **Point Radius** | `0.05` | Radius of each ring point's `CircleCollider2D` in local units. Smaller values let external colliders closer to the ring surface; larger values add a "cushion". |
| **Point Mass** | `0.3` | Mass of each ring point `Rigidbody2D`. Heavier points resist deformation and move more slowly. |
| **Point Linear Damping** | `0.5` | Linear drag on each ring point. Higher values cause the body to settle faster after a collision. |

---

### Springs

The spring network connects each ring point to its neighbours, to the centre anchor, and optionally to non-adjacent cross-points. All springs use Unity's `SpringJoint2D`. Leash joints (`DistanceJoint2D` in `maxDistanceOnly` mode) cap stretch beyond the allowed limit.

| Field | Default | Description |
|---|---|---|
| **Frequency** | `4` | Spring frequency for neighbour and radial springs (Hz). Higher = stiffer, snappier response. Lower = wobbly, jelly-like. Typical range: 2–10. |
| **Damping Ratio** | `0.5` | Damping ratio for all springs. `0` = undamped (bouncy forever). `1` = critically damped (no overshoot). |
| **Max Stretch Multiplier** | `1.3` | Leash length as a multiple of the rest distance. `1.0` = inextensible. `1.5` = ring points can stretch 50% before the leash snaps taut. Prevents the body from completely exploding on hard impacts. |
| **Enable Center Springs** | `true` | Adds a secondary spring from each ring point back to the root anchor body, scaled by **Center Frequency Scale**. Improves shape retention without requiring Rest Position Springs. Has no effect when **Use Rest Position Springs** is enabled (rest springs replace center springs). |
| **Center Frequency Scale** | `0.6` | Multiplier applied to **Frequency** for the center springs. Values below 1.0 make the center springs softer than the neighbour springs, giving a more organic feel. |
| **Cross Connection Step** | `0` | Connects each ring point to the point `N` steps away (skipping `N-1` points). `0` = disabled. `2` = every-other point. Higher values add diagonal internal springs that resist squashing. On silhouette mode, degenerate concave-crossing springs are skipped automatically. |
| **Cross Frequency Scale** | `0.7` | Multiplier applied to **Frequency** for cross-connection springs. |
| **Use Rest Position Springs** | `false` | Places a kinematic anchor at each ring point's exact spawn position and connects a spring to it. This gives every point an independent memory of where it started, making shape recovery geometry-independent. Recommended when **Use Sprite Silhouette** is enabled. Automatically enabled when **Use Kinematic Anchor** is true. |
| **Rest Position Frequency** | `6` | Spring frequency for rest-position springs. Higher = snappier return to the original shape. |
| **Rest Position Damping Ratio** | `0.7` | Damping ratio for rest-position springs. |

---

### Centre Point (Balloon Core)

**Enable Centre Point** adds a floating Rigidbody2D at the centre of the body. Springs connect it to the anchor and the ring, so the centre can lag during impacts and give the body more squash and stretch. It can coexist with **Rest Position Springs**. Click **Re-Setup** after enabling it.

| Field | Default | Description |
|---|---|---|
| **Centre Point Mass** | `0.3` | Mass of the floating centre. A heavier core reacts more slowly. |
| **Centre Spring Frequency Scale** | `0.8` | Multiplier on the main spring frequency for centre connections. |
| **Centre Spring Damping Ratio** | `0.5` | Reduces oscillation in the centre springs. |
| **Centre Max Stretch Multiplier** | `1.4` | Caps stretch on the centre-to-ring connections. |
| **Centre Push Collider** | Off | Adds a circle collider to the floating centre to resist inward ring collapse. **Centre Collider Radius** defaults to `0.15`. |

### Auto-Repair

**Enable Auto Repair** watches for ring points escaping too far or the body area deviating too much from the rest shape. When a limit is exceeded, the tool calls **Recover Shape** after the configured cooldown. It is a recovery mechanism, not a substitute for tuning the joints.

| Field | Default | Description |
|---|---|---|
| **Repair Escape Multiplier** | `1.8` | Escape radius relative to the body radius. |
| **Repair Expansion Threshold** | `2.5` | Maximum area relative to the rest area. |
| **Repair Collapse Threshold** | `0.15` | Minimum area relative to the rest area. |
| **Repair Cooldown** | `2` seconds | Minimum time between automatic recoveries. |

### Morph Bounds

Morph bounds limit **visual deformation handles** rather than rigidbody motion or collision. Enable them if the rendered mesh distorts beyond the motion you want to show. **Sprite Outline** uses a band around the sprite’s physics contour, with separate inner and outer offsets. **Per Point Radius** gives each point its own allowed radius. Out-of-bounds handles use the live rest anchor or their last valid local position, depending on setup. Changes to the source sprite, its Physics Shape, or the ring setup require **Re-Setup**.

### Chain Links (Physical Skin)

Chain links are capsule colliders that span between adjacent ring points, forming a continuous physical skin around the body. They prevent thin external objects from slipping through the gaps between ring point circles.

Each chain link is a dynamic `Rigidbody2D` with rotation allowed so it can freely pivot as the ring deforms. Two `DistanceJoint2D`s anchor each link's ends to the adjacent ring points. Capsule size is computed in world units regardless of the soft body's `lossyScale`, so chain links remain correctly proportioned even when the sprite is non-uniformly scaled or flipped (negative scale).

| Field | Default | Description |
|---|---|---|
| **Enable Chain Links** | `false` | Spawns a `CapsuleCollider2D` segment between every adjacent pair of ring points. Each segment is a dynamic `Rigidbody2D` pinned to its two endpoints via `DistanceJoint2D`. |
| **Chain Link Thickness** | `0.04` | Thickness of each capsule collider in world units. Clamped automatically so it never exceeds the ring point diameter. Increase if external objects still slip through. |
| **Chain Link Mass** | `0.05` | Mass of each chain link `Rigidbody2D`. Heavier links resist being pushed but add inertia to the ring. Keep low (0.01–0.1) for most use cases. |
| **Chain Link Material** | None | `PhysicsMaterial2D` applied to all chain link capsule colliders. Use to control surface friction and bounciness for objects landing on the skin. |

---

### Pressure

Pressure applies an outward force along each ring edge proportional to how much the enclosed area has decreased below the rest area. This gives a balloon or gas-filled blob feel.

| Field | Default | Description |
|---|---|---|
| **Enable Pressure** | `false` | Enables the internal pressure simulation. Applied every `FixedUpdate`. |
| **Pressure Strength** | `5` | Magnitude of the outward pressure force when area has decreased. Higher = more resistance to squashing. |
| **Pressure Damping** | `0.05` | Fraction of the pressure force subtracted as damping per edge. Prevents pressure from causing sustained oscillation. |

---

### Ripple System

The ripple system propagates wave impulses across the soft body when a ring or lattice point exceeds a velocity threshold. This produces a jello-like wave effect that travels outward from the impact point and fades over time.

| Field | Default | Description |
|---|---|---|
| **Enable Ripple** | `false` | Master toggle. Enables ripple detection and propagation every `FixedUpdate`. |
| **Ripple Propagation Speed** | `6` | How fast the wave front travels across the ring in units per second. Higher values create a snappier, more rigid-feeling ripple. Lower values create a slow, heavy gel ripple. |
| **Ripple Force** | `10` | Peak outward force applied at the crest of the wave. Scale this up for strong visible wobble or down for a subtle surface flutter. |
| **Ripple Spatial Decay** | `0.3` | Exponential falloff of force with ring distance from the impact. Higher = wave dies out quickly and stays local. Lower = wave reaches the far side of the body. |
| **Ripple Time Fade** | `2` | Exponential decay rate of the wave over time. Higher = short-lived snap. Lower = long-ringing sustained oscillation. |
| **Ripple Wave Width** | `1.5` | Angular width of the wave crest in ring-distance units. Wider waves apply force over more points simultaneously; narrower waves produce a sharper, more precise pulse. |
| **Ripple Velocity Threshold** | `2` | Minimum speed change (units/s) a point must experience in one physics step to spawn a new ripple wave. Set to `0` to trigger on any movement. |

**Tip — Jello / ripple propagation to the opposite side:** Set **Ripple Spatial Decay** to `0.1–0.2` and **Ripple Propagation Speed** to `8–12`. This lets the wave travel all the way around the ring and push the far side outward, simulating the interior mass of a gel body transferring force end-to-end.

---

### Advanced Dynamics

| Field | Default | Description |
|---|---|---|
| **Enable Stiffness Hardening** | `false` | Applies an extra restoring force proportional to the square of excess stretch on each spring. Prevents extreme deformation under heavy loads without globally increasing spring frequency. **Stiffness Hardening** controls the force coefficient. |
| **Enable Viscous Damping** | `false` | Applies a velocity-proportional drag force to every physics point each `FixedUpdate`. Simulates moving through a thick fluid (oil, gel). **Viscous Damping** controls the drag coefficient. |
| **Enable Auto Repair** | `false` | Monitors the ring each `FixedUpdate` and gently nudges collapsed points back toward their rest positions when extreme deformation is detected. Useful for bodies that receive very high-speed impacts and cannot always recover via springs alone. |
| **Use Partial Soft Body** | `false` | Freezes selected outer-ring points at their rest anchors. Requires **Use Rest Position Springs**; an interior lattice is not required. See [Partial Soft Body and Freeze Paint](#partial-soft-body-and-freeze-paint). |

---

### Collision

| Field | Default | Description |
|---|---|---|
| **Surface Material** | None | `PhysicsMaterial2D` applied to all ring point `CircleCollider2D`s. Controls friction and bounciness of the soft body's collision surface. |
| **Point Layer** | `0` (Default) | Unity layer assigned to every ring point GameObject and chain link. Use the Physics 2D Layer Collision Matrix (Project Settings → Physics 2D) to control which other layers can interact with the soft body ring. Assign to the auto-created `SoftBody` layer for best results. |
| **Ignore Internal Collisions** | `true` | Calls `Physics2D.IgnoreCollision` between all ring point pairs and between ring points and ancestor colliders. Strongly recommended — disabling it causes ring points to push each other apart. |

---

### Component Override Settings

When **Use Component Overrides** is enabled, the layer mask fields below are batch-applied to every generated physics component. This is useful for controlling which layers a soft body interacts with beyond what the Layer Collision Matrix alone provides.

| Field | Description |
|---|---|
| **Use Component Overrides** | Master toggle. When disabled, none of the override fields below have any effect. |
| **Point Gravity Scale** | `gravityScale` applied to every ring point `Rigidbody2D`. `0` = weightless, `1` = normal, negative = floats up. |
| **Point Interpolation** | `RigidbodyInterpolation2D` mode for all ring points. `Interpolate` gives the smoothest visual result at the cost of one frame of physics latency. |
| **RB Include / Exclude Layers** | `includeLayers` and `excludeLayers` masks applied to ring point `Rigidbody2D`s. |
| **Col Include / Exclude Layers** | `includeLayers` and `excludeLayers` masks applied to ring point `CircleCollider2D`s. |
| **Chain Col Include / Exclude Layers** | `includeLayers` and `excludeLayers` masks applied to chain link `CapsuleCollider2D`s (only relevant when **Enable Chain Links** is on). |

---

### Mesh Deformation

| Field | Default | Description |
|---|---|---|
| **Mapping Sharpness** | `6` | Controls how tightly each mesh vertex snaps to its nearest physics ring point. Higher values mean each vertex is dominated almost exclusively by the nearest point. Lower values produce a smoother, more blended deformation that is less sensitive to point placement but can cause texture shearing on hard impacts. Meaningful only in `MeshDeformation` mode. |

---

### Partial Soft Body and Freeze Paint

1. Enable **Use Rest Position Springs** and **Use Partial Soft Body**. Use the frozen arc controls for a contiguous section, or use the ring paint controls in the Inspector for individual points.
2. In Edit Mode, choose **Freeze** or **Thaw** and drag across the desired ring points in Scene View. A valid paint mask takes precedence over the arc sliders. Ring paint changes do not require **Re-Setup**.
3. In **Mesh Deformation** mode, vertices whose strongest mapped handle is frozen stay at rest. Active frozen vertex pins use CPU mesh deformation, even if GPU interpolation is enabled.

**Partial Lattice — Freeze Nodes** is separate: it targets interior lattice nodes and uses a painted mask or a radial threshold. Click **Re-Setup** after changing the interior freeze selection.

### GPU Visual Interpolation

The **Performance** tab offers **GPU Visual Interpolation** in `MeshDeformation` mode. It moves per-vertex deformation work to a compute shader; ring physics and handle preparation still run on the CPU. Unsupported compute or mesh-buffer configurations fall back to CPU deformation. Keep `Scripts/Resources/SpriteSoftBodyVisualInterpolation.compute` when exporting the tool.

### Interior Lattice (Experimental)

When enabled, an additional grid or radial network of internal physics points is spawned inside the soft body ring. These lattice points are spring-connected to each other and to the outer ring, giving the body internal resistance to deformation — useful for thick, gel-like, or volumetric-feeling characters.

| Field | Default | Description |
|---|---|---|
| **Enable Interior Lattice** | `false` | Master toggle. Spawns interior physics points and connects them into the body's spring network. |
| **Lattice Arrangement** | `Radial` | `Radial` uses concentric rings. `UniformGrid` clips a grid to the sprite outline. `SkinnedMeshVertices` uses sprite mesh vertices for placement. |
| **Lattice Ring Count** | `1` | (Radial only) Number of concentric rings of interior points. |
| **Lattice Grid Res X / Y** | `8` / `4` | (Uniform Grid only) Number of columns and rows before outline clipping. Higher values produce a denser interior. |
| **Lattice Inset Fraction** | `0` | Pulls lattice points inward, leaving a clear band between them and the outer ring. Requires **Re-Setup**. Range 0–0.9. |
| **Lattice Frequency Scale** | `0.6` | Multiplier on the main spring frequency for lattice connections. |
| **Lattice Damping Ratio** | `0.5` | Damping ratio for lattice springs. |
| **Partial Lattice — Freeze Nodes** | Off | Pins selected interior nodes. See [Partial Soft Body and Freeze Paint](#partial-soft-body-and-freeze-paint). |

The lattice inset boundary is visualised as a **cyan outline** in the Scene view when **Show Gizmos** is on, so you can preview the exclusion zone before pressing Setup.

---

### LineRenderer Outline

An optional `LineRenderer` that follows the sprite's physics contour when **Use Sprite Silhouette** is enabled and a usable contour exists. Otherwise it uses a circular rest outline. Intermediate samples deform with the moving ring points. The outline can be used with either render mode. If the outline still looks faceted, check the source sprite's Physics Shape.

| Field | Default | Description |
|---|---|---|
| **Enable Outline** | `false` | Draws the deforming contour. |
| **Outline Renderer** | None | Assign a `LineRenderer`, or leave empty to create `SoftBody_Outline` during setup. Configure its material, width, and color directly. |
| **Outline Subdivisions** | `4` | Visual samples per ring segment. Higher values add rendering detail without adding physics points. |
| **Catmull-Rom Tension** | `0.5` | Higher values reduce the influence of neighboring ring points on the deformed curve. |

To refresh the outline in Edit Mode after setup, use **Refresh Outline Preview** when a renderer is assigned.

---

### Physics Anchor

| Field | Default | Description |
|---|---|---|
| **Use Kinematic Anchor** | `false` | Sets the root `Rigidbody2D` (on this GameObject) to `Kinematic`. The body will not move from physics forces — ring points deform around a fixed centre. Useful for static world objects like a soft platform or jelly floor tile. Automatically enables **Use Rest Position Springs** to allow deformation. |
| **Freeze Anchor Rotation** | `true` | Applies `FreezeRotation` to the root `Rigidbody2D` when not using a kinematic anchor. Prevents the whole body from spinning when ring points apply asymmetric torque. Disable for rolling or spinning soft bodies. |

---

### Bone Tracking (SpriteSkin)

Enable **Use Rest Position Springs** and **Use Bone Tracking** on a sprite rigged with Unity 2D Animation. Use the `SpriteSkin` on the same GameObject or assign it explicitly. The tool maps rest anchors to bone weights during setup so the animation drives the anchors while the ring adds secondary motion. **Bone Tracking Strength** controls how closely the anchors follow the rig.

**Use Sprite Skin Vertex Sampling** is an alternative for **Mesh Deformation** mode. It reads the CPU-deformed sprite vertices to position rest anchors; the SpriteSkin stays enabled for sampling while the soft-body mesh renders the result. Rebuild after changing the source rig or bone-tracking mode.

### Runtime

| Field | Default | Description |
|---|---|---|
| **Auto Setup On Start** | `true` | Calls `Setup()` automatically in `Start()`. Disable if you want to call `Setup()` manually at a specific moment (e.g. after changing settings from code). |
| **Show Gizmos** | `true` | Draws the physics ring (cyan) and chain links (orange) in the Scene view. Before setup, a preview ring is drawn. Disable for a cleaner scene view in production. |

---

## Context Menu Actions

Right-click the component header in the Inspector to access these actions:

| Action | Description |
|---|---|
| **Setup Soft Body** | Builds the entire physics ring, spring network, and renderer in Edit Mode or Play Mode. Safe to call repeatedly — tears down the previous state first. |
| **Reset Soft Body** | Destroys all generated children and clears state. The original sprite becomes visible again. |
| **Apply Settings (Runtime)** | Applies the current inspector values (spring frequency, damping, mass, materials, etc.) to the live physics network without rebuilding from scratch. Use this to tweak feel during Play Mode. Point count cannot be changed this way — call `Setup()` for that. |

---

## Public API

```csharp
// Properties
bool   IsSetup      // True after Setup() has completed successfully
int    PointCount   // Number of ring points
float  BodyRadius   // Resolved ring radius in local units
SoftBodyRenderMode RenderMode  // Current render mode
GameObject[] PhysicsPoints    // All ring point GameObjects (read-only array)

// Methods

/// Builds the physics ring from scratch. Safe to call multiple times.
void Setup()

/// Destroys all generated children and resets state.
void ResetBody()

/// Applies current inspector settings to the live physics network without a full rebuild.
void ApplySettings()

/// Instantly teleports all ring points to their spawn positions with zero velocity.
/// Use to recover from a permanently collapsed state.
void RecoverShape()

/// Returns the index of the ring point whose outward direction best matches worldDirection.
int GetPointIndexClosestToDirection(Vector2 worldDirection)

/// Applies a force to ring point at pointIndex in its outward direction.
void PushPoint(int pointIndex, float force, ForceMode2D mode = ForceMode2D.Force)

/// Applies a force to the ring point nearest to the given world-space direction.
void PushPointInDirection(Vector2 worldDirection, float force, ForceMode2D mode = ForceMode2D.Force)

/// Continuously applies an outward force to ring point at pointIndex for duration seconds.
void ExtendPoint(int pointIndex, float force, float duration)

/// Extends the ring point nearest to the given world-space direction.
void ExtendPointInDirection(Vector2 worldDirection, float force, float duration)
```

---

## Generated Hierarchy

After `Setup()` runs, the following child GameObjects are created under the soft body root:

```
MySoftBody                      # Root — SpriteRenderer (disabled), Rigidbody2D
├── SoftBody_Points             # Container for all ring point physics bodies
│   ├── SoftPoint_0             # CircleCollider2D + Rigidbody2D + SpringJoint2Ds
│   ├── SoftPoint_1
│   └── ...
├── SoftBody_RestAnchors        # Only when Use Rest Position Springs is enabled
│   ├── RestPoint_0             # Kinematic Rigidbody2D at each spawn position
│   └── ...
├── SoftBody_ChainLinks         # Only when Enable Chain Links is enabled
│   ├── ChainLink_0             # CapsuleCollider2D + Rigidbody2D + DistanceJoint2Ds
│   └── ...
├── SoftBody_Lattice            # Only when Enable Interior Lattice is enabled
│   ├── LatticePoint_0          # CircleCollider2D + Rigidbody2D + SpringJoint2Ds
│   └── ...
├── SoftBody_SpriteShape        # SpriteShapeSpline mode — SpriteShapeController
├── SoftBody_Mesh               # MeshDeformation mode — MeshFilter + MeshRenderer
└── SoftBody_Outline            # Only when Enable Outline is enabled — LineRenderer
```

---

## Sprite Shape Profile Setup

For `SpriteShapeSpline` mode, a profile asset is required. To create one:

1. In the Project window, right-click → **Create → 2D → Sprite Shape Profile**.
2. In the profile Inspector, enable **Fill** and assign a fill texture or material.
3. Assign the profile to the **Sprite Shape Profile** field on the component.

The component automatically copies the `SpriteRenderer`'s sorting layer and order to the `SpriteShapeRenderer` child.

---

## Sprite Physics Shape Setup

For **Use Sprite Silhouette** to work, the source sprite must have a Physics Shape:

1. Select the sprite texture in the Project window.
2. In the Inspector, set **Mesh Type** to `Full Rect` or `Tight`.
3. Click **Sprite Editor** → select the **Physics Shape** tab.
4. Click **Generate** or draw a custom outline, then **Apply**.

Without a Physics Shape, the component logs a warning and falls back to a circular ring.

---

## Recommended Configurations

**Organic blob / enemy character**
- Render Mode: `SpriteShapeSpline`
- Use Sprite Silhouette: `true`
- Use Rest Position Springs: `true`
- Enable Pressure: `true`, Pressure Strength `3–6`
- Enable Center Springs: `false` (rest springs replace them)
- Frequency: `4–6`, Damping Ratio: `0.5`

**Sponge / squashy platform**
- Render Mode: `SpriteShapeSpline` or `MeshDeformation`
- Use Sprite Silhouette: `true`
- Use Rest Position Springs: `true`
- Use Kinematic Anchor: `true` (fixed in place)
- Enable Chain Links: `true`
- Frequency: `6–10`, Damping Ratio: `0.6`

**Bouncy ball / round body**
- Render Mode: `MeshDeformation`
- Use Sprite Silhouette: `false` (circular ring)
- Enable Pressure: `true`, Pressure Strength `8–15`
- Enable Center Springs: `true`, Center Frequency Scale: `0.5`
- Frequency: `3–5`, Max Stretch Multiplier: `1.2`

**Soft jello / gel body with ripple propagation**
- Render Mode: `MeshDeformation`
- Enable Interior Lattice: `true`, Lattice Arrangement: `UniformGrid`
- Use Partial Soft Body: `true`, Use Rest Position Springs: `true`
- Frequency: `2`, Damping Ratio: `0.3`
- Enable Ripple: `true`
  - Ripple Propagation Speed: `10`, Ripple Force: `20`
  - Ripple Spatial Decay: `0.15–0.25` (lower = force reaches the far side)
  - Ripple Time Fade: `1.5`, Ripple Wave Width: `3`
  - Ripple Velocity Threshold: `2` as a starting point; use a positive threshold.
- Enable Pressure: `true`, Pressure Strength: `5`
- Rest Position Frequency: `3`
- Lattice Inset Fraction: `0.1–0.2` (keeps lattice away from outer skin)

---

## Runtime Usage Examples

```csharp
// Squash the bottom of the body on landing
softBody.PushPointInDirection(Vector2.down, 20f, ForceMode2D.Impulse);

// Briefly bulge the right side (e.g. a punch impact)
softBody.ExtendPointInDirection(Vector2.right, 15f, duration: 0.15f);

// Directly push a known ring point
softBody.PushPoint(3, 10f, ForceMode2D.Force);

// Recover from collapse (e.g. respawn)
softBody.RecoverShape();

// Rebuild with a new point count at runtime
softBody.Setup();

// Apply tweaked spring values without a full rebuild
softBody.ApplySettings();
```

---

## Moving Soft Bodies

If a soft body is carried by a moving platform, prefer a consistent 2D physics motion method such as `Rigidbody2D.MovePosition` for a kinematic driver. Test the setup at the target speed and fixed timestep: the tool does not guarantee automatic one-step compensation for a parent Rigidbody2D.

---

## Connecting Gooey Tiles

1. Add `GooeySoftBodyGrid` to a rectangular Unity `Grid`. Add `GooeySoftBodyTile` to each soft-body tile. Parent the tiles under the connector or assign it explicitly.
2. Give every tile a unique logical **Cell**. Neighbors differ by one cell in X or Y; changing this field does not move the tile. For example, use `(0,0,0)`, `(1,0,0)`, and `(2,0,0)` for a horizontal strip.
3. In each tile's Inspector, open both facing sides (**East ↔ West**, **North ↔ South**). Choose a side under **Scene View Edge Paint**, then drag over the ring points in Scene View. Hold **Shift** or use **Erase Points** to remove points. Painting does not open the side or edit the freeze mask.
4. Paint the same number of matching samples on each side. The connector sorts them along the edge; point indices do not have to match. Any pair farther apart at rest than **Max Pair Distance** rejects the seam. Align the tiles or adjust the selections before increasing the tolerance.

**Weld** (default) locks each pair at a shared attachment point halfway between its two resting positions. The ring points keep their own rest positions, avoiding the startup kick caused by pulling their centers together. **Spring** keeps the authored rest spacing but lets the seam stretch under load. Neither mode merges the rendered meshes. Avoid freezing points on both sides of a seam if that part of the platform should move together.

If a seam does not connect, check for duplicate cells, closed sides, unequal counts, or a rest-distance warning in the Console. If the tiles move together but a hairline remains, check the sprite edges and sampling before tuning the joint. For persistent visual stepping, compare with **Update Throttle** off on the affected tiles.

## Optional MCP Integration

Open **Tools → SpriteSoftBody2D → MCP Integration** to start the local editor server manually. It does not start automatically or run in player builds. Use the window's client configuration template with an MCP client that supports **Streamable HTTP** and bearer authorization. The server is loopback-only (`127.0.0.1`, `/mcp/`); use the session token shown in the window and do not publish or commit it. Scene-authoring tools require a separate write opt-in. If shipping without MCP, exclude `Editor/Mcp` from the export; the core has no MCP dependency.

## Troubleshooting

**Soft body does not appear / sprite disappears at play time**
The component disables the `SpriteRenderer` and replaces it with either `SoftBody_Mesh` (MeshDeformation) or `SoftBody_SpriteShape` (SpriteShapeSpline). Check that the child GameObjects were created under the root.

**Pink / missing material on SpriteShapeSpline mode**
The `Custom/SoftBodyFill` shader is missing from the project. Ensure `SoftBodyFill.shader` is present in the project asset folder and has not been moved or deleted.

**"Assign a SpriteShapeProfile" warning in console**
Assign a Sprite Shape Profile asset to the **Sprite Shape Profile** field. See the Sprite Shape Profile Setup section above.

**Ring points fly apart on hard impact**
Decrease **Max Stretch Multiplier** (try `1.1`) and increase **Frequency** (try `8–10`). If the problem persists on extreme impacts, enable **Enable Pressure** to add internal resistance.

**Body collapses inward and does not recover**
Enable **Use Rest Position Springs** and set **Rest Position Frequency** to `6–10`. This gives each ring point an independent memory of its spawn position.

**Soft body is too stiff / does not deform**
Lower **Frequency** (try `2–3`) and **Damping Ratio** (try `0.3`). If **Use Kinematic Anchor** is on, ensure **Use Rest Position Springs** is also on, otherwise center springs act as an infinitely stiff wall.

**Silhouette ring does not match the sprite outline**
Ensure the sprite has a Physics Shape defined (Sprite Editor → Physics Shape → Generate). Increase **Point Count** for a closer fit on complex outlines.

**Objects pass through the body**
Enable **Enable Chain Links** and set **Chain Link Thickness** to `0.05–0.1`. Also verify that **Ignore Internal Collisions** is `true` and that the soft body's layer is not excluded from the colliding object's layer matrix.

**Rest anchors lag behind a moving soft body**
Use a consistent physics motion method for the driver and check its movement per fixed step. Avoid teleporting a transform each render frame if the ring is expected to follow through physics. See [Moving Soft Bodies](#moving-soft-bodies).

**Soft body from a sprite sheet shows the wrong shape or bleeds pixels from adjacent sprites**
In `MeshDeformation` mode the component uses `sprite.vertices` and `sprite.triangles` — the sprite's own tight mesh — directly as the base mesh. If this still occurs, ensure the source sprite's **Mesh Type** is set to `Tight` (not `Full Rect`) in the texture importer so Unity generates a well-fitted polygon. `SpriteShapeSpline` mode is not affected by atlas bleeding.

**Flipped soft body (negative `localScale.x`) vibrates excessively or deforms unevenly**
The component uses `Mathf.Abs(transform.lossyScale.x)` for all scale-dependent calculations (collider radii, spring rest distances, leash distances), so flipping via `transform.localScale = new Vector3(-1, 1, 1)` is fully supported. If vibration is observed after a domain reload, call **Reset Soft Body** then **Setup Soft Body** to rebuild the physics network with the current scale.

**Interior lattice points appear too close to the outer ring and over-constrain it**
Increase **Lattice Inset Fraction** (try `0.2–0.4`) to push lattice points away from the skin. The cyan gizmo outline shows the inset boundary before Setup so you can preview the placement without entering Play Mode.

**Interior lattice causes the body to feel too rigid**
Lower **Lattice Spring Frequency** and/or reduce **Lattice Ring Count** / **Lattice Points Per Ring**. You can also increase **Lattice Inset Fraction** to reduce the number of points clipped near the outline.

**"SoftBody" layer was not created automatically on import**
All 24 user layer slots were already occupied. Free up one slot in **Project Settings → Tags and Layers**, name it `SoftBody`, then set the **Point Layer** field on your soft body components to match. Re-open the project or re-import the asset to confirm the setup script runs cleanly.

**IndexOutOfRangeException in DetectRippleTriggers after domain reload**
This is a known edge case when the scene is reloaded mid-play. The component includes bounds checks on all lattice array accesses and calls `FinaliseLatticeSetup()` during reconnection to correctly resize internal arrays. If this still occurs, call **Reset Soft Body** then **Setup Soft Body** to fully rebuild.
