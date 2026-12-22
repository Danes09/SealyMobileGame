/*
 * Created by : Danesvar Neelamagam
 * Founder of : RoundBox Games
 */

using UnityEditor;
using UnityEngine;
using System.Linq;

namespace RoundBoxGames.SpriteSoftBody2D
{

/// <summary>
/// Custom Inspector for SpriteSoftBody2D.
/// </summary>
[CustomEditor(typeof(SpriteSoftBody2D))]
public class SpriteSoftBody2DEditor : UnityEditor.Editor
{
    // ─── Serialized Properties ────────────────────────────────────────────────

    // Render Mode
    SerializedProperty renderMode;
    SerializedProperty mappingSharpness;
    SerializedProperty meshCacheFolder;
    SerializedProperty materialCacheFolder;

    // Deformation Smoothing (Option A / B / C / D)
    SerializedProperty enableIDWTuning;
    SerializedProperty idwNeighborCount;
    SerializedProperty idwPower;
    SerializedProperty enableRingSmoothing;
    SerializedProperty ringSmoothStrength;
    SerializedProperty enableLaplacianSmoothing;
    SerializedProperty laplacianIterations;
    SerializedProperty laplacianStrength;
    SerializedProperty enableTangentRotation;
    SerializedProperty tangentRotationStrength;

    // Sprite Shape
    SerializedProperty spriteShapeController;
    SerializedProperty spriteShapeProfile;
    SerializedProperty splineTangentStrength;

    // Body
    SerializedProperty pointCount;
    SerializedProperty bodyRadius;
    SerializedProperty autoSizeFromSprite;
    SerializedProperty useSpriteSilhouette;
    SerializedProperty pointRadius;
    SerializedProperty pointMass;
    SerializedProperty pointLinearDamping;

    // Springs
    SerializedProperty frequency;
    SerializedProperty dampingRatio;
    SerializedProperty maxStretchMultiplier;
    SerializedProperty enableCenterSprings;
    SerializedProperty centerFrequencyScale;
    SerializedProperty crossConnectionStep;
    SerializedProperty crossFrequencyScale;
    SerializedProperty useRestPositionSprings;
    SerializedProperty restPositionFrequency;
    SerializedProperty restPositionDampingRatio;
    SerializedProperty enableRestLeash;
    SerializedProperty restLeashMultiplier;

    // Centre Point
    SerializedProperty enableCentrePoint;
    SerializedProperty centrePointMass;
    SerializedProperty centreSpringFrequencyScale;
    SerializedProperty centreSpringDampingRatio;
    SerializedProperty centreMaxStretchMultiplier;
    SerializedProperty centrePushCollider;
    SerializedProperty centreColliderRadius;

    // Auto-Repair
    SerializedProperty enableAutoRepair;
    SerializedProperty repairEscapeMultiplier;
    SerializedProperty repairExpansionThreshold;
    SerializedProperty repairCollapseThreshold;
    SerializedProperty repairCooldown;

    // Morph Bounds
    SerializedProperty enableMorphBounds;
    SerializedProperty morphBoundsMode;
    SerializedProperty morphOuterOffset;
    SerializedProperty morphInnerOffset;
    SerializedProperty morphPointRadius;

    // Ripple Propagation
    SerializedProperty enableRipple;
    SerializedProperty ripplePropagationSpeed;
    SerializedProperty rippleForce;
    SerializedProperty rippleSpatialDecay;
    SerializedProperty rippleTimeFade;
    SerializedProperty rippleWaveWidth;
    SerializedProperty rippleVelocityThreshold;
    SerializedProperty rippleMaxConcurrent;

    // Performance
    SerializedProperty useGPUForVisualInterpolation;
    SerializedProperty enableVisibilityCulling;
    SerializedProperty visibilityCullDelay;
    SerializedProperty enableProximityWake;
    SerializedProperty proximityWakeDistance;
    SerializedProperty enablePhysicsSleep;
    SerializedProperty physicsSleepKeepColliders;
    SerializedProperty useSingleColliderSleepProxy;
    SerializedProperty deactivateGeneratedObjectsWhileSleeping;
    SerializedProperty sleepDisableLattice;
    SerializedProperty sleepRepairOnTransition;
    SerializedProperty enableDistanceSleep;
    SerializedProperty distanceSleepThreshold;
    SerializedProperty overrideFixedTimestep;
    SerializedProperty overrideFixedTimestepValue;
    SerializedProperty enableUpdateThrottle;
    SerializedProperty updateThrottleInterval;

    // Interior Lattice
    SerializedProperty enableInteriorLattice;
    SerializedProperty latticeArrangement;
    SerializedProperty latticeRingCount;
    SerializedProperty latticeFrequencyScale;
    SerializedProperty latticeDampingRatio;
    SerializedProperty latticePointMass;
    SerializedProperty latticeGridResX;
    SerializedProperty latticeGridResY;
    SerializedProperty latticeGridAlphaClip;
    SerializedProperty latticeGridAlphaThreshold;
    SerializedProperty latticeInsetFraction;
    SerializedProperty latticePointRadius;
    SerializedProperty usePartialLattice;
    SerializedProperty latticeFrozenRadiusFraction;
    SerializedProperty useLatticeRestSprings;
    SerializedProperty latticeRestFrequency;
    SerializedProperty latticeRestDampingRatio;

    // Max Move Range — removed; skeleton-collider approach used instead.

    // Partial Soft Body
    SerializedProperty usePartialSoftBody;
    SerializedProperty partialFrozenStart;
    SerializedProperty partialFrozenEnd;
    SerializedProperty partialRingOffset;

    // Chain Links
    SerializedProperty enableChainLinks;
    SerializedProperty chainLinkThickness;
    SerializedProperty chainLinkMass;
    SerializedProperty chainLinkLinearDamping;
    SerializedProperty chainLinkMaterial;

    // Flesh Feel
    SerializedProperty enableStiffnessHardening;
    SerializedProperty stiffnessHardening;
    SerializedProperty hardeningThreshold;
    SerializedProperty enableViscousDamping;
    SerializedProperty viscousDamping;

    // Pressure
    SerializedProperty enablePressure;
    SerializedProperty pressureStrength;
    SerializedProperty pressureDamping;

    // Collision
    SerializedProperty surfaceMaterial;
    SerializedProperty pointLayer;
    SerializedProperty ignoreInternalCollisions;

    // Outline Offset
    SerializedProperty outlineScale;
    SerializedProperty outlineOffset;
    // Component Overrides
    SerializedProperty useComponentOverrides;
    SerializedProperty pointGravityScale;
    SerializedProperty pointInterpolation;
    SerializedProperty pointCollisionDetection;
    SerializedProperty rbIncludeLayers;
    SerializedProperty rbExcludeLayers;
    SerializedProperty colIncludeLayers;
    SerializedProperty colExcludeLayers;
    SerializedProperty colForceSendLayers;
    SerializedProperty colForceReceiveLayers;
    SerializedProperty chainColIncludeLayers;
    SerializedProperty chainColExcludeLayers;
    SerializedProperty chainColForceSendLayers;
    SerializedProperty chainColForceReceiveLayers;
    SerializedProperty latticeRbIncludeLayers;
    SerializedProperty latticeRbExcludeLayers;
    SerializedProperty latticeColIncludeLayers;
    SerializedProperty latticeColExcludeLayers;
    SerializedProperty latticeColForceSendLayers;
    SerializedProperty latticeColForceReceiveLayers;
    SerializedProperty ringPointTag;
    SerializedProperty latticePointTag;
    SerializedProperty chainLinkTag;

    // Mesh Deformation (removed from inspector — field kept for serialization compat)

    // Outline
    SerializedProperty enableOutline;
    SerializedProperty outlineRenderer;
    SerializedProperty outlineSubdivisions;
    SerializedProperty catmullRomTension;

    // Anchor
    SerializedProperty useKinematicAnchor;
    SerializedProperty freezeAnchorRotation;

    // Bone Tracking
    SerializedProperty useBoneTracking;
    SerializedProperty boneTrackingSpriteSkin;
    SerializedProperty boneTrackingStrength;
    SerializedProperty useSpriteSkinVertexSampling;

    // Runtime
    SerializedProperty autoSetupOnStart;
    SerializedProperty showGizmos;
    SerializedProperty showInfluenceMap;

    // ─── Foldout State ────────────────────────────────────────────────────────
    bool foldRenderMode      = true;
    bool foldDeformSmoothing = false;
    bool foldShape           = true;
    bool foldMeshCache   = false;
    bool foldMatCache    = false;
    bool foldBody        = true;
    bool foldRingOffset = false;
    bool foldSprings   = true;
    bool foldCentre    = false;
    bool foldAutoRepair = false;
    bool foldMorphBounds = false;
    bool foldPerformance = true;
    bool foldRipple      = false;
    bool foldLattice     = false;
    bool foldChain     = false;
    bool foldPressure  = false;
    bool foldFleshFeel = false;
    bool foldCollision = true;
    bool foldOverrides = false;
    bool foldOutline   = false;
    bool foldAnchor    = false;
    bool foldBoneTracking = false;
    bool foldRuntime   = false;

    // ─── Tab State ────────────────────────────────────────────────────────────
    int _activeTab = 0;

    // ─── Tab Colors ───────────────────────────────────────────────────────────
    // TabColors       — shown on UNSELECTED tabs (normal, mid-tone).
    // TabColorsActive — shown on the SELECTED tab (neon / bright).
    // Edit either array freely; one entry per tab in tab order.
    static readonly Color[] TabColors =
    {
        new Color(0.20f, 0.36f, 0.59f, 1f), // 0 Deformation — muted blue
        new Color(0.23f, 0.49f, 0.29f, 1f), // 1 Body        — muted green
        new Color(0.55f, 0.36f, 0.13f, 1f), // 2 Features    — muted orange
        new Color(0.42f, 0.18f, 0.18f, 1f), // 3 Physics     — muted red
        new Color(0.36f, 0.23f, 0.52f, 1f), // 4 Performance — muted purple
        new Color(0.20f, 0.47f, 0.51f, 1f), // 5 Gizmos      — muted teal
    };

    // Neon / saturated versions used when a tab is active (selected).
    static readonly Color[] TabColorsActive =
    {
        new Color(0.20f, 0.65f, 1.00f, 1f), // 0 Deformation — electric blue
        new Color(0.20f, 1.00f, 0.35f, 1f), // 1 Body        — neon lime
        new Color(1.00f, 0.65f, 0.05f, 1f), // 2 Features    — neon amber
        new Color(1.00f, 0.22f, 0.22f, 1f), // 3 Physics     — neon red
        new Color(0.78f, 0.22f, 1.00f, 1f), // 4 Performance — neon violet
        new Color(0.10f, 0.95f, 0.95f, 1f), // 5 Gizmos      — neon cyan
    };

    static readonly string[] TabLabels =
        { "Deformation", "Body", "Features", "Physics", "Performance", "Gizmos" };

    // ─── Tab Button Style ─────────────────────────────────────────────────────
    // Mirrors TailAnimator's GenerateButtonStyle exactly:
    //   • Base from EditorStyles.label (no IMGUI chrome)
    //   • THREE DISTINCT Texture2D instances — normal / hover / active
    //
    // Why this matters: IMGUI checks (hover.background != normal.background) to
    // decide whether to schedule a hover-repaint when the mouse crosses a button
    // boundary.  Using the same texture reference for all states causes IMGUI to
    // skip those repaints, producing the colour-switch lag.  Separate instances
    // restore the hover-repaint signal, making tab colour changes feel instant.
    static GUIStyle _tabButtonStyle;

    static Texture2D MakeSolidTex(Color c)
    {
        var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
        t.SetPixel(0, 0, c);
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return t;
    }

    static GUIStyle GetTabButtonStyle()
    {
        if (_tabButtonStyle != null) return _tabButtonStyle;

        var normalTex = MakeSolidTex(new Color(1.00f, 1.00f, 1.00f, 1f)); // pure white
        var hoverTex  = MakeSolidTex(new Color(0.92f, 0.92f, 0.92f, 1f)); // slight dim — distinct reference triggers hover repaints
        var activeTex = MakeSolidTex(new Color(0.78f, 0.78f, 0.78f, 1f)); // pressed dim

        _tabButtonStyle = new GUIStyle(EditorStyles.label)  // label base = no grey chrome
        {
            fixedHeight   = 0,
            imagePosition = ImagePosition.ImageLeft,
            alignment     = TextAnchor.MiddleCenter,
            fontStyle     = FontStyle.Bold,
            border        = new RectOffset(3, 3, 2, 2),
            padding       = new RectOffset(4, 4, 3, 3),
            margin        = new RectOffset(0, 0, 0, 0),
        };
        _tabButtonStyle.normal.background    = normalTex;  _tabButtonStyle.normal.textColor    = Color.white;
        _tabButtonStyle.hover.background     = hoverTex;   _tabButtonStyle.hover.textColor     = Color.white;
        _tabButtonStyle.focused.background   = hoverTex;   _tabButtonStyle.focused.textColor   = Color.white;
        _tabButtonStyle.active.background    = activeTex;  _tabButtonStyle.active.textColor    = Color.white;
        _tabButtonStyle.onNormal.background  = normalTex;  _tabButtonStyle.onNormal.textColor  = Color.white;
        _tabButtonStyle.onHover.background   = hoverTex;   _tabButtonStyle.onHover.textColor   = Color.white;
        _tabButtonStyle.onActive.background  = activeTex;  _tabButtonStyle.onActive.textColor  = Color.white;

        return _tabButtonStyle;
    }

    // ─── Icon Cache ───────────────────────────────────────────────────────────
    // To customise tab icons: drop a PNG with a matching name into
    //   Assets/Convert_SpriteToSoftBody2D/Editor/Icons/
    // e.g. tab_body.png, tab_physics.png, etc.
    // When a custom PNG is absent the slot falls back to a built-in Unity icon.
    [UnityEditor.Callbacks.DidReloadScripts]
    static void OnScriptsReloaded()
    {
        _tabButtonStyle  = null; // force style rebuild after domain reload
        _tabContents     = null;
        _cachedTabWidths = null;
        _cachedViewWidth = -1f;
        SsbIcons.ResetSectionIconCache();
    }

    // Clears the icon cache whenever a PNG inside the Icons folder is imported
    // or renamed — so custom icon files take effect immediately without a recompile.
    class SsbIconPostprocessor : AssetPostprocessor
    {
        static void OnPostprocessAllAssets(
            string[] importedAssets, string[] deletedAssets,
            string[] movedAssets,    string[] movedFromPaths)
        {
            const string iconsFolder = "Assets/Convert_SpriteToSoftBody2D/Editor/Icons/";
            bool affected = false;
            foreach (var path in importedAssets) if (path.StartsWith(iconsFolder)) { affected = true; break; }
            if (!affected) foreach (var path in movedAssets)    if (path.StartsWith(iconsFolder)) { affected = true; break; }
            if (!affected) foreach (var path in movedFromPaths) if (path.StartsWith(iconsFolder)) { affected = true; break; }
            if (!affected) foreach (var path in deletedAssets)  if (path.StartsWith(iconsFolder)) { affected = true; break; }

            if (affected)
            {
                SsbIcons.ResetSectionIconCache();
                // Also reset tab icons so renamed tab PNGs pick up immediately.
                _tabButtonStyle  = null;
                _tabContents     = null;
                _cachedTabWidths = null;
                _cachedViewWidth = -1f;
            }
        }
    }

    // ─── Tab GUIContent cache ─────────────────────────────────────────────────
    // Rebuilt on demand after a script reload or icon import.
    // Avoids allocating new GUIContent objects on every Inspector repaint.
    static GUIContent[] _tabContents;

    // ─── Tab width estimate cache ─────────────────────────────────────────────
    // Recalculated only when EditorGUIUtility.currentViewWidth changes.
    static float[] _cachedTabWidths;
    static float   _cachedViewWidth = -1f;

    // ─── Icon Cache ───────────────────────────────────────────────────────────
    // TAB ICONS  — drop  tab_<name>.png  into  Assets/…/Editor/Icons/
    // SECTION ICONS — drop  section_<snake_case_title>.png  into the same folder
    // All missing slots fall back to built-in Unity icons automatically.
    static class SsbIcons
    {
        const string Root = "Assets/Convert_SpriteToSoftBody2D/Editor/Icons/";

        // ── Tab icons ─────────────────────────────────────────────────────────
        public static readonly Texture2D[] TabIcons = new Texture2D[6];
        static bool _tabsInitialized;

        public static void Init()
        {
            if (_tabsInitialized) return;
            _tabsInitialized = true;
            string[] names     = { "tab_deformation", "tab_body", "tab_features", "tab_physics", "tab_performance", "tab_gizmos" };
            string[] fallbacks = { "Mesh Icon", "d_Rigidbody2D Icon", "d_Favorite Icon", "d_PhysicsMaterial2D Icon", "d_SpeedScale", "d_SceneViewVisibility" };
            for (int i = 0; i < 6; i++)
            {
                TabIcons[i] = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + names[i] + ".png");
                if (TabIcons[i] == null)
                {
                    var c = EditorGUIUtility.IconContent(fallbacks[i]);
                    if (c != null) TabIcons[i] = c.image as Texture2D;
                }
            }
        }

        // ── Section icons ─────────────────────────────────────────────────────
        // Keyed by the exact section title string passed to DrawSection().
        // Populated lazily on first access; nulls are cached so no repeated lookups.
        static readonly System.Collections.Generic.Dictionary<string, Texture2D> _sectionCache
            = new System.Collections.Generic.Dictionary<string, Texture2D>();

        // Built-in Unity icon name for each section.
        // Override any slot by placing  section_<snake_case_title>.png  in the Icons folder.
        static readonly System.Collections.Generic.Dictionary<string, string> _sectionFallbacks
            = new System.Collections.Generic.Dictionary<string, string>
        {
            { "Render Mode",                 "Mesh Icon"                      },
            { "Deformation Smoothing",       "d_ParticleSystemForceField Icon"},
            { "Sprite Shape",                "d_SpriteShapeController Icon"   },
            { "Mesh Cache",                  "d_Mesh Icon"                    },
            { "Material Cache",              "d_Material Icon"                },
            { "Body",                        "d_Rigidbody2D Icon"             },
            { "Outline Offset",              "d_EdgeCollider2D Icon"          },
            { "Springs",                     "d_SpringJoint2D Icon"           },
            { "Centre Point (Balloon Core)", "d_CircleCollider2D Icon"        },
            { "Auto-Repair",                 "d_Refresh"                      },
            { "Morph Bounds",                "d_RectTransform Icon"           },
            { "Collision",                   "d_PhysicsMaterial2D Icon"       },
            { "Component Override Settings", "d_Settings"                     },
            { "Performance Optimization",    "d_SpeedScale"                   },
            { "Ripple Propagation",          "d_AudioClip Icon"               },
            { "Interior Lattice",            "d_MeshCollider Icon"            },
            { "Chain Links (Physical Skin)", "d_CapsuleCollider2D Icon"       },
            { "Pressure",                    "d_AreaEffector2D Icon"          },
            { "Flesh Feel",                  "d_SkinnedMeshRenderer Icon"     },
            { "LineRenderer Outline",        "d_LineRenderer Icon"            },
            { "Bone Tracking (SpriteSkin)",  "d_Avatar Icon"                  },
            { "Physics Anchor",              "d_HingeJoint2D Icon"            },
            { "Scene & Setup",               "d_SceneViewVisibility"          },
        };

        /// <summary>
        /// Returns the icon for a section by its exact title string.
        /// Checks for a custom PNG first (section_snake_case_title.png),
        /// then falls back to a built-in Unity icon. Result is cached permanently.
        /// </summary>
        public static Texture2D GetSectionIcon(string title)
        {
            if (_sectionCache.TryGetValue(title, out var cached)) return cached;

            // Try custom PNG override first
            string slug = title.ToLowerInvariant()
                               .Replace(" ", "_")
                               .Replace("(", "").Replace(")", "");
            Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(Root + "section_" + slug + ".png");

            // Fall back to built-in / package icon
            if (tex == null && _sectionFallbacks.TryGetValue(title, out string fb))
            {
                if (fb.EndsWith(" Icon"))
                {
                    // For component icons: resolve silently via type so package components
                    // (e.g. SpriteSkin in com.unity.2d.animation) are found without a console warning.
                    // Strip "d_" prefix and " Icon" suffix to get the bare type name.
                    string typeName = fb.StartsWith("d_") ? fb.Substring(2, fb.Length - 7)
                                                          : fb.Substring(0, fb.Length - 5);

                    // 1. Try type-based icon (works for both built-in and package components)
                    System.Type componentType = null;
                    foreach (var asm in System.AppDomain.CurrentDomain.GetAssemblies())
                    {
                        System.Type[] types;
                        try { types = asm.GetTypes(); } catch { continue; }
                        foreach (var t in types)
                        {
                            if (t.Name == typeName && typeof(Component).IsAssignableFrom(t))
                            { componentType = t; break; }
                        }
                        if (componentType != null) break;
                    }
                    if (componentType != null)
                        tex = EditorGUIUtility.ObjectContent(null, componentType).image as Texture2D;

                    // 2. Type not found or ObjectContent returned nothing → try asset icon by name.
                    //    Only call IconContent when the name is likely to exist (built-in asset types
                    //    like "Mesh Icon", "d_Material Icon") — skip for known package component names
                    //    to avoid console warnings.
                    if (tex == null && componentType == null)
                    {
                        var gc = EditorGUIUtility.IconContent(fb);
                        if (gc != null && gc.image != null) tex = gc.image as Texture2D;
                    }
                    // If componentType was found but image was still null, leave tex = null silently.
                }
                else
                {
                    // Non-component icons (d_Refresh, d_Settings, d_SpeedScale, etc.) — name lookup only.
                    var gc = EditorGUIUtility.IconContent(fb);
                    if (gc != null && gc.image != null) tex = gc.image as Texture2D;
                }
            }

            _sectionCache[title] = tex; // cache null too — no repeated lookups for missing icons
            return tex;
        }

        /// <summary>Clears the section icon cache (called on script reload and asset reimport).</summary>
        public static void ResetSectionIconCache()
        {
            _sectionCache.Clear();
            _tabsInitialized = false; // also re-resolve tab icons after reload
            System.Array.Clear(TabIcons, 0, TabIcons.Length);
        }
    }

    void OnEnable()
    {
        renderMode       = serializedObject.FindProperty("renderMode");
        mappingSharpness = serializedObject.FindProperty("mappingSharpness");
        meshCacheFolder  = serializedObject.FindProperty("meshCacheFolder");
        materialCacheFolder = serializedObject.FindProperty("materialCacheFolder");

        enableIDWTuning        = serializedObject.FindProperty("enableIDWTuning");
        idwNeighborCount       = serializedObject.FindProperty("idwNeighborCount");
        idwPower               = serializedObject.FindProperty("idwPower");
        enableRingSmoothing    = serializedObject.FindProperty("enableRingSmoothing");
        ringSmoothStrength     = serializedObject.FindProperty("ringSmoothStrength");
        enableLaplacianSmoothing = serializedObject.FindProperty("enableLaplacianSmoothing");
        laplacianIterations    = serializedObject.FindProperty("laplacianIterations");
        laplacianStrength      = serializedObject.FindProperty("laplacianStrength");
        enableTangentRotation  = serializedObject.FindProperty("enableTangentRotation");
        tangentRotationStrength = serializedObject.FindProperty("tangentRotationStrength");

        spriteShapeController = serializedObject.FindProperty("spriteShapeController");
        spriteShapeProfile    = serializedObject.FindProperty("spriteShapeProfile");
        splineTangentStrength = serializedObject.FindProperty("splineTangentStrength");

        pointCount          = serializedObject.FindProperty("pointCount");
        bodyRadius          = serializedObject.FindProperty("bodyRadius");
        autoSizeFromSprite  = serializedObject.FindProperty("autoSizeFromSprite");
        useSpriteSilhouette = serializedObject.FindProperty("useSpriteSilhouette");
        pointRadius         = serializedObject.FindProperty("pointRadius");
        pointMass           = serializedObject.FindProperty("pointMass");
        pointLinearDamping  = serializedObject.FindProperty("pointLinearDamping");

        frequency            = serializedObject.FindProperty("frequency");
        dampingRatio         = serializedObject.FindProperty("dampingRatio");
        maxStretchMultiplier = serializedObject.FindProperty("maxStretchMultiplier");
        enableCenterSprings  = serializedObject.FindProperty("enableCenterSprings");
        centerFrequencyScale = serializedObject.FindProperty("centerFrequencyScale");
        crossConnectionStep  = serializedObject.FindProperty("crossConnectionStep");
        crossFrequencyScale  = serializedObject.FindProperty("crossFrequencyScale");
        useRestPositionSprings   = serializedObject.FindProperty("useRestPositionSprings");
        restPositionFrequency    = serializedObject.FindProperty("restPositionFrequency");
        restPositionDampingRatio = serializedObject.FindProperty("restPositionDampingRatio");
        enableRestLeash          = serializedObject.FindProperty("enableRestLeash");
        restLeashMultiplier      = serializedObject.FindProperty("restLeashMultiplier");

        enableCentrePoint          = serializedObject.FindProperty("enableCentrePoint");
        centrePointMass            = serializedObject.FindProperty("centrePointMass");
        centreSpringFrequencyScale = serializedObject.FindProperty("centreSpringFrequencyScale");
        centreSpringDampingRatio   = serializedObject.FindProperty("centreSpringDampingRatio");
        centreMaxStretchMultiplier = serializedObject.FindProperty("centreMaxStretchMultiplier");
        centrePushCollider         = serializedObject.FindProperty("centrePushCollider");
        centreColliderRadius       = serializedObject.FindProperty("centreColliderRadius");

        enableAutoRepair         = serializedObject.FindProperty("enableAutoRepair");
        repairEscapeMultiplier   = serializedObject.FindProperty("repairEscapeMultiplier");
        repairExpansionThreshold = serializedObject.FindProperty("repairExpansionThreshold");
        repairCollapseThreshold  = serializedObject.FindProperty("repairCollapseThreshold");
        repairCooldown           = serializedObject.FindProperty("repairCooldown");

        enableMorphBounds = serializedObject.FindProperty("enableMorphBounds");
        morphBoundsMode   = serializedObject.FindProperty("morphBoundsMode");
        morphOuterOffset  = serializedObject.FindProperty("morphOuterOffset");
        morphInnerOffset  = serializedObject.FindProperty("morphInnerOffset");
        morphPointRadius  = serializedObject.FindProperty("morphPointRadius");

        enableRipple             = serializedObject.FindProperty("enableRipple");
        ripplePropagationSpeed   = serializedObject.FindProperty("ripplePropagationSpeed");
        rippleForce              = serializedObject.FindProperty("rippleForce");
        rippleSpatialDecay       = serializedObject.FindProperty("rippleSpatialDecay");
        rippleTimeFade           = serializedObject.FindProperty("rippleTimeFade");
        rippleWaveWidth          = serializedObject.FindProperty("rippleWaveWidth");
        rippleVelocityThreshold  = serializedObject.FindProperty("rippleVelocityThreshold");
        rippleMaxConcurrent      = serializedObject.FindProperty("rippleMaxConcurrent");

        useGPUForVisualInterpolation = serializedObject.FindProperty("useGPUForVisualInterpolation");
        enableVisibilityCulling      = serializedObject.FindProperty("enableVisibilityCulling");
        visibilityCullDelay          = serializedObject.FindProperty("visibilityCullDelay");
        enableProximityWake          = serializedObject.FindProperty("enableProximityWake");
        proximityWakeDistance        = serializedObject.FindProperty("proximityWakeDistance");
        enablePhysicsSleep           = serializedObject.FindProperty("enablePhysicsSleep");
        physicsSleepKeepColliders    = serializedObject.FindProperty("physicsSleepKeepColliders");
        useSingleColliderSleepProxy  = serializedObject.FindProperty("useSingleColliderSleepProxy");
        deactivateGeneratedObjectsWhileSleeping = serializedObject.FindProperty("deactivateGeneratedObjectsWhileSleeping");
        sleepDisableLattice          = serializedObject.FindProperty("sleepDisableLattice");
        sleepRepairOnTransition      = serializedObject.FindProperty("sleepRepairOnTransition");
        enableDistanceSleep          = serializedObject.FindProperty("enableDistanceSleep");
        distanceSleepThreshold       = serializedObject.FindProperty("distanceSleepThreshold");
        overrideFixedTimestep        = serializedObject.FindProperty("overrideFixedTimestep");
        overrideFixedTimestepValue   = serializedObject.FindProperty("overrideFixedTimestepValue");
        enableUpdateThrottle         = serializedObject.FindProperty("enableUpdateThrottle");
        updateThrottleInterval       = serializedObject.FindProperty("updateThrottleInterval");

        enableInteriorLattice    = serializedObject.FindProperty("enableInteriorLattice");
        latticeArrangement       = serializedObject.FindProperty("latticeArrangement");
        latticeRingCount         = serializedObject.FindProperty("latticeRingCount");
        latticeFrequencyScale    = serializedObject.FindProperty("latticeFrequencyScale");
        latticeDampingRatio      = serializedObject.FindProperty("latticeDampingRatio");
        latticePointMass         = serializedObject.FindProperty("latticePointMass");
        latticeGridResX          = serializedObject.FindProperty("latticeGridResX");
        latticeGridResY          = serializedObject.FindProperty("latticeGridResY");
        latticeGridAlphaClip      = serializedObject.FindProperty("latticeGridAlphaClip");
        latticeGridAlphaThreshold = serializedObject.FindProperty("latticeGridAlphaThreshold");
        latticeInsetFraction     = serializedObject.FindProperty("latticeInsetFraction");
        latticePointRadius       = serializedObject.FindProperty("latticePointRadius");
        usePartialLattice        = serializedObject.FindProperty("usePartialLattice");
        latticeFrozenRadiusFraction = serializedObject.FindProperty("latticeFrozenRadiusFraction");
        useLatticeRestSprings    = serializedObject.FindProperty("useLatticeRestSprings");
        latticeRestFrequency     = serializedObject.FindProperty("latticeRestFrequency");
        latticeRestDampingRatio  = serializedObject.FindProperty("latticeRestDampingRatio");

        // useMaxMoveRange / maxMoveRange removed.

        usePartialSoftBody = serializedObject.FindProperty("usePartialSoftBody");
        partialFrozenStart = serializedObject.FindProperty("partialFrozenStart");
        partialFrozenEnd   = serializedObject.FindProperty("partialFrozenEnd");
        partialRingOffset  = serializedObject.FindProperty("partialRingOffset");

        enableChainLinks      = serializedObject.FindProperty("enableChainLinks");
        chainLinkThickness    = serializedObject.FindProperty("chainLinkThickness");
        chainLinkMass         = serializedObject.FindProperty("chainLinkMass");
        chainLinkLinearDamping = serializedObject.FindProperty("chainLinkLinearDamping");
        chainLinkMaterial     = serializedObject.FindProperty("chainLinkMaterial");

        enableStiffnessHardening = serializedObject.FindProperty("enableStiffnessHardening");
        stiffnessHardening       = serializedObject.FindProperty("stiffnessHardening");
        hardeningThreshold       = serializedObject.FindProperty("hardeningThreshold");
        enableViscousDamping     = serializedObject.FindProperty("enableViscousDamping");
        viscousDamping           = serializedObject.FindProperty("viscousDamping");

        enablePressure   = serializedObject.FindProperty("enablePressure");
        pressureStrength = serializedObject.FindProperty("pressureStrength");
        pressureDamping  = serializedObject.FindProperty("pressureDamping");

        surfaceMaterial          = serializedObject.FindProperty("surfaceMaterial");
        pointLayer               = serializedObject.FindProperty("pointLayer");
        ignoreInternalCollisions = serializedObject.FindProperty("ignoreInternalCollisions");

        outlineScale  = serializedObject.FindProperty("outlineScale");
        outlineOffset = serializedObject.FindProperty("outlineOffset");

        useComponentOverrides      = serializedObject.FindProperty("useComponentOverrides");
        pointGravityScale          = serializedObject.FindProperty("pointGravityScale");
        pointInterpolation         = serializedObject.FindProperty("pointInterpolation");
        pointCollisionDetection    = serializedObject.FindProperty("pointCollisionDetection");
        rbIncludeLayers            = serializedObject.FindProperty("rbIncludeLayers");
        rbExcludeLayers            = serializedObject.FindProperty("rbExcludeLayers");
        colIncludeLayers           = serializedObject.FindProperty("colIncludeLayers");
        colExcludeLayers           = serializedObject.FindProperty("colExcludeLayers");
        colForceSendLayers         = serializedObject.FindProperty("colForceSendLayers");
        colForceReceiveLayers      = serializedObject.FindProperty("colForceReceiveLayers");
        chainColIncludeLayers      = serializedObject.FindProperty("chainColIncludeLayers");
        chainColExcludeLayers      = serializedObject.FindProperty("chainColExcludeLayers");
        chainColForceSendLayers    = serializedObject.FindProperty("chainColForceSendLayers");
        chainColForceReceiveLayers = serializedObject.FindProperty("chainColForceReceiveLayers");
        latticeRbIncludeLayers      = serializedObject.FindProperty("latticeRbIncludeLayers");
        latticeRbExcludeLayers      = serializedObject.FindProperty("latticeRbExcludeLayers");
        latticeColIncludeLayers     = serializedObject.FindProperty("latticeColIncludeLayers");
        latticeColExcludeLayers     = serializedObject.FindProperty("latticeColExcludeLayers");
        latticeColForceSendLayers   = serializedObject.FindProperty("latticeColForceSendLayers");
        latticeColForceReceiveLayers = serializedObject.FindProperty("latticeColForceReceiveLayers");
        ringPointTag    = serializedObject.FindProperty("ringPointTag");
        latticePointTag = serializedObject.FindProperty("latticePointTag");
        chainLinkTag    = serializedObject.FindProperty("chainLinkTag");

        enableOutline       = serializedObject.FindProperty("enableOutline");
        outlineRenderer     = serializedObject.FindProperty("outlineRenderer");
        outlineSubdivisions = serializedObject.FindProperty("outlineSubdivisions");
        catmullRomTension   = serializedObject.FindProperty("catmullRomTension");

        useKinematicAnchor   = serializedObject.FindProperty("useKinematicAnchor");
        freezeAnchorRotation = serializedObject.FindProperty("freezeAnchorRotation");

        useBoneTracking           = serializedObject.FindProperty("useBoneTracking");
        boneTrackingSpriteSkin    = serializedObject.FindProperty("boneTrackingSpriteSkin");
        boneTrackingStrength      = serializedObject.FindProperty("boneTrackingStrength");
        useSpriteSkinVertexSampling = serializedObject.FindProperty("useSpriteSkinVertexSampling");

        autoSetupOnStart = serializedObject.FindProperty("autoSetupOnStart");
        showGizmos       = serializedObject.FindProperty("showGizmos");
        showInfluenceMap = serializedObject.FindProperty("showInfluenceMap");
    }

    private static void EnsureTabContents()
    {
        if (_tabContents != null) return;

        SsbIcons.Init();
        var tabContents = new GUIContent[TabLabels.Length];
        for (int i = 0; i < tabContents.Length; i++)
        {
            Texture2D icon = SsbIcons.TabIcons[i];
            tabContents[i] = icon != null
                ? new GUIContent(TabLabels[i], icon)
                : new GUIContent(TabLabels[i]);
        }
        _tabContents = tabContents;
        _cachedTabWidths = null;
    }

    public override void OnInspectorGUI()
    {
        serializedObject.Update();

        SpriteSoftBody2D ssb = (SpriteSoftBody2D)target;

        // ── Top Action Bar ────────────────────────────────────────────────────
        EditorGUILayout.Space(4);
        EditorGUILayout.BeginHorizontal();

        GUI.backgroundColor = ssb.IsSetup
            ? new Color(0.4f, 0.8f, 0.4f)   // green when already set up
            : new Color(0.4f, 0.7f, 1f);     // blue when not yet set up

        if (GUILayout.Button(
                new GUIContent(ssb.IsSetup ? "⟳  Re-Setup" : "▶  Setup",
                    "Builds the physics ring, spring network, and renderer from scratch. " +
                    "Safe to call repeatedly — tears down any existing setup first."),
                GUILayout.Height(26)))
        {
            Undo.RecordObject(ssb, "Setup Soft Body");
            ssb.Setup();
        }

        GUI.backgroundColor = new Color(1f, 0.55f, 0.35f); // orange

        if (GUILayout.Button(
                new GUIContent("✕  Reset",
                    "Destroys all generated children and clears state. " +
                    "The original SpriteRenderer becomes visible again."),
                GUILayout.Height(26)))
        {
            Undo.RecordObject(ssb, "Reset Soft Body");
            ssb.ResetBody();
        }

        GUI.backgroundColor = Color.white;
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.Space(4);

        // ── Status indicator ─────────────────────────────────────────────────
        if (ssb.IsSetup)
            EditorGUILayout.HelpBox($"Active — {ssb.PointCount} ring points.", MessageType.None);

        EditorGUILayout.Space(2);

        bool isMeshMode = renderMode.enumValueIndex ==
                          (int)SpriteSoftBody2D.SoftBodyRenderMode.MeshDeformation;

        DrawTabBar();

        // ── Render Mode ───────────────────────────────────────────────────────
        foldRenderMode = DrawSection("Render Mode", foldRenderMode, 0, () =>
        {
            EditorGUILayout.PropertyField(renderMode,
                new GUIContent("Render Mode",
                    "SpriteShapeSpline (default) — smooth Bézier outline driven by the physics ring. " +
                    "Fill UV rotation is handled by a custom shader.\n\n" +
                    "MeshDeformation — deforms the sprite's own mesh vertices each frame. " +
                    "UV rotation is inherent: vertices move with the physics ring so the texture " +
                    "always follows naturally. Best when the sprite has a well-triangulated mesh."));

            if (isMeshMode)
            {
                EditorGUILayout.PropertyField(mappingSharpness,
                    new GUIContent("Mapping Sharpness",
                        "Controls how tightly each mesh vertex tracks its nearest ring points " +
                        "vs. being influenced by the entire ring. " +
                        "Higher (6–10): sharp locality — vertices near a ring point move almost exclusively with it. " +
                        "Lower (2–4): softer, more global influence — smoother deformation across the whole mesh. " +
                        "Recommended: 4–8. Increase if interior vertices feel mushy; decrease if seams appear."));

                EditorGUILayout.HelpBox(
                    "Mesh mode uses the sprite's mesh vertices directly. UV rotation is inherent — " +
                    "no shader tricks needed. Ensure the sprite's Physics Shape is set up for correct ring placement.",
                    MessageType.Info);
            }
        });

        // ── Deformation Smoothing (MeshDeformation mode only) ────────────────
        if (isMeshMode)
        foldDeformSmoothing = DrawSection("Deformation Smoothing", foldDeformSmoothing, 0, () =>
        {
            EditorGUILayout.HelpBox(
                "All three smoothing options are independent and compoundable. " +
                "Options A (IDW Tuning) requires re-running Setup. B and C are purely runtime toggles.",
                MessageType.None);

            // ── Option A: IDW Tuning ────────────────────────────────────────
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("A — IDW Weight Tuning  (requires Setup re-run)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(enableIDWTuning, new GUIContent("Enable IDW Tuning",
                "Unlocks the K-nearest-neighbour count and distance-power exponent used when " +
                "baking the per-vertex handle weight map (Grid and SkinnedMeshVertices lattice paths).\n\n" +
                "Re-run Setup after changing either parameter."));
            if (enableIDWTuning.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(idwNeighborCount, new GUIContent("Neighbor Count",
                    "Number of nearest physics handles each mesh vertex blends from.\n" +
                    "Default 4. Higher values → smoother, more global deformation.\n" +
                    "Requires re-running Setup."));
                EditorGUILayout.PropertyField(idwPower, new GUIContent("IDW Power",
                    "Exponent p in the 1/d^p inverse-distance weight formula.\n" +
                    "Default 2. Lower (1–1.5) → broad, soft influence.\n" +
                    "Higher (3–6) → snaps tightly to the nearest handle only.\n" +
                    "Requires re-running Setup."));
                EditorGUI.indentLevel--;
                EditorGUILayout.HelpBox("Re-run Setup to bake the new weights.", MessageType.Warning);
            }

            // ── Option B: Ring Smoothing ────────────────────────────────────
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("B — Ring Handle Smoothing  (runtime, no rebuild)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(enableRingSmoothing, new GUIContent("Enable Ring Smoothing",
                "Blends each ring point's effective handle position with its immediate neighbours " +
                "before it drives mesh deformation. Reduces visible seams between influence zones.\n\n" +
                "Purely runtime — no Setup rebuild required."));
            if (enableRingSmoothing.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(ringSmoothStrength, new GUIContent("Smooth Strength",
                    "How strongly each ring point is averaged with its two immediate ring neighbours.\n" +
                    "0 = no change. 1 = fully averaged. 0.3–0.6 is a good starting range."));
                EditorGUI.indentLevel--;
            }

            // ── Option C: Laplacian Smoothing ───────────────────────────────
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("C — Laplacian Mesh Smoothing  (runtime, no rebuild)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(enableLaplacianSmoothing, new GUIContent("Enable Laplacian Smoothing",
                "Post-processes every deformed mesh vertex by blending it towards the average of its " +
                "mesh-topology neighbours. Removes high-frequency stepping artefacts.\n\n" +
                "Purely runtime — no Setup rebuild required. Re-run Setup once to build the neighbour map."));
            if (enableLaplacianSmoothing.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(laplacianIterations, new GUIContent("Iterations",
                    "Number of averaging passes per frame. 1–2 is usually sufficient.\n" +
                    "More passes = smoother result, higher CPU cost."));
                EditorGUILayout.PropertyField(laplacianStrength, new GUIContent("Strength",
                    "Blend factor per pass. 0 = no change. 1 = fully averaged with mesh neighbours.\n" +
                    "High values over multiple iterations can cause mild mesh shrinkage."));
                EditorGUI.indentLevel--;
                EditorGUILayout.HelpBox(
                    "Re-run Setup once to build the mesh neighbour map used by Laplacian smoothing.",
                    MessageType.Info);
            }

            // ── Option D: Tangent Rotation ──────────────────────────────────
            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("D — Tangent Rotation  (runtime, no rebuild)", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(enableTangentRotation, new GUIContent("Enable Tangent Rotation",
                "Rotates each ring handle's baked vertex offset by the change in its ring-segment " +
                "tangent angle between rest pose and live pose.\n\n" +
                "Mimics the rotation term of Linear Blend Skinning bone matrices, so outline vertices " +
                "pivot around their handles as the ring curves — the primary source of smooth silhouette " +
                "continuity in Unity's Skinned Sprite system.\n\n" +
                "Purely runtime — no Setup rebuild required. Only affects ring handles."));
            if (enableTangentRotation.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(tangentRotationStrength, new GUIContent("Rotation Strength",
                    "Blend factor for the tangent rotation contribution.\n" +
                    "1.0 = full rotation (closest to LBS behaviour). 0.0 = disabled.\n" +
                    "Start at 1.0 and reduce if the outline overshoots on very large deformations."));
                EditorGUI.indentLevel--;
            }
        });

        // ── Sprite Shape (SpriteShapeSpline mode only) ────────────────────────
        if (!isMeshMode)
        foldShape = DrawSection("Sprite Shape", foldShape, 0, () =>
        {
            EditorGUILayout.PropertyField(spriteShapeController,
                new GUIContent("Sprite Shape Controller",
                    "The SpriteShapeController whose spline control points are driven by the physics ring. " +
                    "Leave empty to auto-create a child GameObject named 'SoftBody_SpriteShape' on Setup. " +
                    "The spline is rebuilt every frame to match the ring — do not edit it manually at runtime."));

            EditorGUILayout.PropertyField(spriteShapeProfile,
                new GUIContent("Sprite Shape Profile",
                    "The SpriteShape profile asset (fill, edges, corners) applied to the controller on Setup. " +
                    "Assign here to suppress the 'Assign a SpriteShapeProfile' console warning. " +
                    "Changing the profile after Setup requires Re-Setup."));

            EditorGUILayout.PropertyField(splineTangentStrength,
                new GUIContent("Spline Tangent Strength",
                    "Controls how round or pointy the spline curves are at each ring point. " +
                    "Lower (0.10–0.20): tight curves, prevents self-intersection on small or dense rings. " +
                    "Higher (0.35–0.50): rounder, more organic blobs on larger rings. " +
                    "Recommended range: 0.15–0.35. Tune first if the shape looks pinched or crosses itself."));

            if (spriteShapeController.objectReferenceValue == null)
                EditorGUILayout.HelpBox(
                    "No controller assigned — 'SoftBody_SpriteShape' will be auto-created on Setup. " +
                    "Assign a Sprite Shape Profile above so the fill is visible immediately.",
                    MessageType.Info);
        }); // end Sprite Shape section

        // ── Mesh Cache ────────────────────────────────────────────────────────
        // Always shown — prevents the 'Missing script on SoftBody_Mesh' prefab error by
        // persisting the generated mesh as a project asset instead of an in-memory object.
        foldMeshCache = DrawSection("Mesh Cache", foldMeshCache, 0, () =>
        {
            EditorGUILayout.LabelField(
                "Saving the generated mesh as a project asset lets prefabs hold a persistent " +
                "reference to it — preventing the 'Missing script on SoftBody_Mesh' error " +
                "that occurs when the in-memory mesh is lost after a domain reload.",
                EditorStyles.helpBox);

            EditorGUILayout.Space(4);

            // ── Project-wide global default (EditorPrefs) ─────────────────────
            string globalDefault = SoftBodyMeshCacheSettings.GlobalFolder;
            EditorGUILayout.LabelField("Project Default", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            string newGlobal = EditorGUILayout.TextField(
                new GUIContent("Global Cache Folder",
                    "Project-relative folder used by ALL SpriteSoftBody2D components that leave " +
                    "'Override Cache Folder' empty.\n\n" +
                    "Change this once to redirect every component in the project.\n\n" +
                    "Stored in EditorPrefs — not serialized into scene or prefab files, so it " +
                    "survives across scenes but is machine-local (not committed to version control). " +
                    "Default: Assets/Convert_SpriteToSoftBody2D/MeshCache"),
                globalDefault);
            if (EditorGUI.EndChangeCheck())
                SoftBodyMeshCacheSettings.GlobalFolder = newGlobal;

            if (GUILayout.Button("Browse", GUILayout.Width(60)))
            {
                string chosen = EditorUtility.OpenFolderPanel("Select Global Mesh Cache Folder", globalDefault, "");
                if (!string.IsNullOrEmpty(chosen))
                {
                    string projectRoot = System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "..")).Replace('\\', '/').TrimEnd('/');
                    chosen = chosen.Replace('\\', '/');
                    if (chosen.StartsWith(projectRoot))
                        chosen = chosen.Substring(projectRoot.Length).TrimStart('/');
                    SoftBodyMeshCacheSettings.GlobalFolder = chosen;
                }
            }
            EditorGUILayout.EndHorizontal();

            bool globalValid = AssetDatabase.IsValidFolder(globalDefault);
            if (globalValid)
            {
                EditorGUILayout.HelpBox($"Global folder exists: {globalDefault}", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    $"Global folder '{globalDefault}' not found. Create it below or pick a different path.",
                    MessageType.Warning);
                if (GUILayout.Button("Create Global Folder Now"))
                    SoftBodyMeshCacheSettings.CreateFolder(globalDefault);
            }

            EditorGUILayout.Space(8);

            // ── Per-component override ─────────────────────────────────────────
            EditorGUILayout.LabelField("Per-Component Override", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(meshCacheFolder,
                new GUIContent("Override Cache Folder",
                    "Optional. When set, this component saves its mesh here instead of the Global Cache Folder.\n\n" +
                    "Leave empty to use the project-wide Global Cache Folder set above.\n\n" +
                    "Useful when different scenes or characters need meshes stored in separate directories " +
                    "(e.g. Assets/Characters/Hero/MeshCache vs Assets/Platforms/MeshCache)."));

            if (GUILayout.Button("Browse", GUILayout.Width(60)))
            {
                string current = meshCacheFolder.stringValue;
                if (string.IsNullOrWhiteSpace(current))
                    current = globalDefault;

                string chosen = EditorUtility.OpenFolderPanel("Select Override Mesh Cache Folder", current, "");
                if (!string.IsNullOrEmpty(chosen))
                {
                    string projectRoot = System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "..")).Replace('\\', '/').TrimEnd('/');
                    chosen = chosen.Replace('\\', '/');
                    if (chosen.StartsWith(projectRoot))
                        chosen = chosen.Substring(projectRoot.Length).TrimStart('/');
                    meshCacheFolder.stringValue = chosen;
                    serializedObject.ApplyModifiedProperties();
                }
            }
            EditorGUILayout.EndHorizontal();

            string overrideVal  = meshCacheFolder.stringValue;
            bool   hasOverride  = !string.IsNullOrWhiteSpace(overrideVal);
            string effectiveFolder = hasOverride ? overrideVal : globalDefault;

            if (hasOverride)
            {
                bool overrideValid = AssetDatabase.IsValidFolder(overrideVal);
                if (overrideValid)
                {
                    EditorGUILayout.HelpBox($"Override active. Meshes saved to: {overrideVal}", MessageType.Info);
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        $"Override folder '{overrideVal}' not found. Create it below or clear the field to use the global default.",
                        MessageType.Warning);
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Create Override Folder Now"))
                        SoftBodyMeshCacheSettings.CreateFolder(overrideVal);
                    if (GUILayout.Button("Clear Override"))
                    {
                        meshCacheFolder.stringValue = "";
                        serializedObject.ApplyModifiedProperties();
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                EditorGUILayout.HelpBox(
                    $"No override set. Using global default: {globalDefault}",
                    MessageType.None);

                if (!globalValid)
                {
                    EditorGUILayout.HelpBox(
                        "Global folder is also missing — create it above before running Setup.",
                        MessageType.Warning);
                }
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField($"Effective folder: {effectiveFolder}",
                EditorStyles.miniLabel);
        });

        // ── Material Cache ────────────────────────────────────────────────────
        foldMatCache = DrawSection("Material Cache", foldMatCache, 0, () =>
        {
            EditorGUILayout.LabelField(
                "Saving the generated material as a project asset lets prefabs hold a persistent " +
                "reference to it — preventing a blank MeshRenderer after a domain reload or " +
                "when a prefab is dragged into the scene.",
                EditorStyles.helpBox);

            EditorGUILayout.Space(4);

            // ── Project-wide global default (EditorPrefs) ─────────────────────
            string matGlobalDefault = SoftBodyMaterialCacheSettings.GlobalFolder;
            EditorGUILayout.LabelField("Project Default", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            EditorGUI.BeginChangeCheck();
            string matNewGlobal = EditorGUILayout.TextField(
                new GUIContent("Global Cache Folder",
                    "Project-relative folder used by ALL SpriteSoftBody2D components that leave " +
                    "'Override Cache Folder' empty.\n\n" +
                    "Change this once to redirect every component in the project.\n\n" +
                    "Stored in EditorPrefs — not serialized into scene or prefab files, so it " +
                    "survives across scenes but is machine-local (not committed to version control). " +
                    "Default: Assets/Convert_SpriteToSoftBody2D/MaterialCache"),
                matGlobalDefault);
            if (EditorGUI.EndChangeCheck())
                SoftBodyMaterialCacheSettings.GlobalFolder = matNewGlobal;

            if (GUILayout.Button("Browse", GUILayout.Width(60)))
            {
                string chosen = EditorUtility.OpenFolderPanel("Select Global Material Cache Folder", matGlobalDefault, "");
                if (!string.IsNullOrEmpty(chosen))
                {
                    string projectRoot = System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "..")).Replace('\\', '/').TrimEnd('/');
                    chosen = chosen.Replace('\\', '/');
                    if (chosen.StartsWith(projectRoot))
                        chosen = chosen.Substring(projectRoot.Length).TrimStart('/');
                    SoftBodyMaterialCacheSettings.GlobalFolder = chosen;
                }
            }
            EditorGUILayout.EndHorizontal();

            bool matGlobalValid = AssetDatabase.IsValidFolder(matGlobalDefault);
            if (matGlobalValid)
            {
                EditorGUILayout.HelpBox($"Global folder exists: {matGlobalDefault}", MessageType.Info);
            }
            else
            {
                EditorGUILayout.HelpBox(
                    $"Global folder '{matGlobalDefault}' not found. Create it below or pick a different path.",
                    MessageType.Warning);
                if (GUILayout.Button("Create Global Folder Now"))
                    SoftBodyMaterialCacheSettings.CreateFolder(matGlobalDefault);
            }

            EditorGUILayout.Space(8);

            // ── Per-component override ─────────────────────────────────────────
            EditorGUILayout.LabelField("Per-Component Override", EditorStyles.boldLabel);
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.PropertyField(materialCacheFolder,
                new GUIContent("Override Cache Folder",
                    "Optional. When set, this component saves its material here instead of the Global Cache Folder.\n\n" +
                    "Leave empty to use the project-wide Global Cache Folder set above.\n\n" +
                    "Useful when different scenes or characters need materials stored in separate directories " +
                    "(e.g. Assets/Characters/Hero/MaterialCache vs Assets/Platforms/MaterialCache)."));

            if (GUILayout.Button("Browse", GUILayout.Width(60)))
            {
                string current = materialCacheFolder.stringValue;
                if (string.IsNullOrWhiteSpace(current))
                    current = matGlobalDefault;

                string chosen = EditorUtility.OpenFolderPanel("Select Override Material Cache Folder", current, "");
                if (!string.IsNullOrEmpty(chosen))
                {
                    string projectRoot = System.IO.Path.GetFullPath(
                        System.IO.Path.Combine(Application.dataPath, "..")).Replace('\\', '/').TrimEnd('/');
                    chosen = chosen.Replace('\\', '/');
                    if (chosen.StartsWith(projectRoot))
                        chosen = chosen.Substring(projectRoot.Length).TrimStart('/');
                    materialCacheFolder.stringValue = chosen;
                    serializedObject.ApplyModifiedProperties();
                }
            }
            EditorGUILayout.EndHorizontal();

            string matOverrideVal   = materialCacheFolder.stringValue;
            bool   matHasOverride   = !string.IsNullOrWhiteSpace(matOverrideVal);
            string matEffective     = matHasOverride ? matOverrideVal : matGlobalDefault;

            if (matHasOverride)
            {
                bool overrideValid = AssetDatabase.IsValidFolder(matOverrideVal);
                if (overrideValid)
                {
                    EditorGUILayout.HelpBox($"Override active. Materials saved to: {matOverrideVal}", MessageType.Info);
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        $"Override folder '{matOverrideVal}' not found. Create it below or clear the field to use the global default.",
                        MessageType.Warning);
                    EditorGUILayout.BeginHorizontal();
                    if (GUILayout.Button("Create Override Folder Now"))
                        SoftBodyMaterialCacheSettings.CreateFolder(matOverrideVal);
                    if (GUILayout.Button("Clear Override"))
                    {
                        materialCacheFolder.stringValue = "";
                        serializedObject.ApplyModifiedProperties();
                    }
                    EditorGUILayout.EndHorizontal();
                }
            }
            else
            {
                EditorGUILayout.HelpBox(
                    $"No override set. Using global default: {matGlobalDefault}",
                    MessageType.None);

                if (!matGlobalValid)
                {
                    EditorGUILayout.HelpBox(
                        "Global folder is also missing — create it above before running Setup.",
                        MessageType.Warning);
                }
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField($"Effective folder: {matEffective}",
                EditorStyles.miniLabel);
        });

        // ── Body ──────────────────────────────────────────────────────────────
        foldBody = DrawSection("Body", foldBody, 1, () =>
        {
            EditorGUILayout.PropertyField(pointCount,
                new GUIContent("Point Count",
                    "Number of physics ring points that drive the spline. " +
                    "More points → smoother silhouette and finer deformation detail, higher physics cost. " +
                    "Fewer points → boxy jelly feel, cheaper simulation. " +
                    "Recommended range: 8–24. Changes require Re-Setup at runtime."));

            bool silhouette = useSpriteSilhouette.boolValue;
            EditorGUI.BeginDisabledGroup(autoSizeFromSprite.boolValue || silhouette);
            EditorGUILayout.PropertyField(bodyRadius,
                new GUIContent("Body Radius",
                    "Radius of the physics ring in local units. Ignored when Auto Size or Silhouette is active. " +
                    "Larger radius → bigger, bouncier body. Smaller → compact, tighter feel. " +
                    "Typical range: 0.2–2.0."));
            EditorGUI.EndDisabledGroup();

            EditorGUI.BeginDisabledGroup(silhouette);
            EditorGUILayout.PropertyField(autoSizeFromSprite,
                new GUIContent("Auto Size From Sprite",
                    "Derives Body Radius from the sprite's bounding box half-extent at Setup time. " +
                    "Enable so the ring always fits the visual after scale changes. " +
                    "Disable for precise manual control of ring size."));
            EditorGUI.EndDisabledGroup();

            EditorGUILayout.PropertyField(useSpriteSilhouette,
                new GUIContent("Use Sprite Silhouette",
                    "Distributes ring points along the sprite's Physics Shape outline instead of a circle. " +
                    "Gives a non-circular body matching the sprite's contour (stars, crescents, blobs). " +
                    "Requires a Physics Shape in the Sprite Editor. Best paired with Rest Position Springs."));
            if (silhouette)
                EditorGUILayout.HelpBox(
                    "Ring points follow the sprite's Physics Shape. " +
                    "Open Sprite Editor → Physics Shape and generate or draw a shape if none exists.",
                    MessageType.Info);

            EditorGUILayout.PropertyField(pointRadius,
                new GUIContent("Point Radius",
                    "Radius of each ring point's CircleCollider2D in local units. " +
                    "Larger → puffier collision surface, harder for small objects to slip between points. " +
                    "Smaller → more precise but may allow tunnelling on fast impacts. " +
                    "Recommended range: 0.03–0.10."));

            EditorGUILayout.PropertyField(pointMass,
                new GUIContent("Point Mass",
                    "Mass (kg) of each ring point Rigidbody2D. " +
                    "Higher → heavier feel, less reactive to small forces. " +
                    "Lower → very reactive and bouncy, but can cause jitter with stiff springs. " +
                    "Recommended range: 0.05–1.0. Keep balanced with Frequency to avoid instability."));

            EditorGUILayout.PropertyField(pointLinearDamping,
                new GUIContent("Point Linear Damping",
                    "Linear drag on each ring point. " +
                    "Higher → points settle faster, less oscillation and wobble after impact. " +
                    "Lower → points keep moving longer for a liquid or gelatinous feel. " +
                    "Recommended range: 0.2–3.0. Increase if the body wobbles too long after a hit."));

            // ── Ring Offset (optional refinement) ─────────────────────────────
            EditorGUILayout.Space(4);
            foldRingOffset = DrawSection("Outline Offset", foldRingOffset, () =>
            {
                // Re-fetch every frame to avoid stale SerializedProperty references
                // that can occur after a domain reload when OnEnable cached the property
                // before the backing field was fully registered.
                var scaleProp  = serializedObject.FindProperty("outlineScale");
                var offsetProp = serializedObject.FindProperty("outlineOffset");

                if (scaleProp == null || offsetProp == null)
                {
                    EditorGUILayout.HelpBox("Reload the Inspector to show Outline Offset fields.", MessageType.Info);
                    return;
                }

                EditorGUILayout.PropertyField(scaleProp,
                    new GUIContent("Outline Scale",
                        "Uniformly scales all ring point positions outward (> 1) or inward (< 1) from the centroid. " +
                        "Use values slightly above 1 (e.g. 1.05–1.10) to close the small visual gap that appears " +
                        "between the rendered sprite outline and external colliders at rest. " +
                        "Values below 1 shrink the collision ring inside the sprite boundary. " +
                        "Default 1 = no scaling. Changes require Re-Setup."));

                EditorGUILayout.PropertyField(offsetProp,
                    new GUIContent("Outline Offset",
                        "Shifts the entire ring by this amount in local space. " +
                        "X moves the ring left/right; Y moves it up/down. " +
                        "Useful when the sprite's visual centre does not align with its physics centroid. " +
                        "Default (0, 0) = no shift. Changes require Re-Setup."));

                bool hasOffset = !Mathf.Approximately(scaleProp.floatValue, 1f) ||
                                 offsetProp.vector2Value != Vector2.zero;
                if (hasOffset)
                    EditorGUILayout.HelpBox(
                        "Ring Offset is active. The yellow gizmo preview reflects these values. " +
                        "Re-Setup after changing.",
                        MessageType.None);
            });
        });

        // ── Springs ───────────────────────────────────────────────────────────
        foldSprings = DrawSection("Springs", foldSprings, 1, () =>
        {
            EditorGUILayout.PropertyField(frequency,
                new GUIContent("Frequency",
                    "Oscillation frequency (Hz) of the neighbour springs between adjacent ring points. " +
                    "Higher → stiffer body, snaps back more aggressively after deformation. " +
                    "Lower → slower, more jelly-like wobble. " +
                    "Recommended range: 2–10. Values above 15 can become numerically unstable."));

            EditorGUILayout.PropertyField(dampingRatio,
                new GUIContent("Damping Ratio",
                    "How quickly spring oscillations die out (0 = bounces forever, 1 = no overshoot). " +
                    "Wobbling blob: 0.3–0.5. Firm bouncy ball: 0.6–0.8. " +
                    "Recommended range: 0.3–0.8."));

            EditorGUILayout.PropertyField(maxStretchMultiplier,
                new GUIContent("Max Stretch Multiplier",
                    "Leash limit — ring points cannot move beyond restDistance × this value. " +
                    "Prevents the body tearing apart under strong forces. " +
                    "1.0 = no stretch. 2.0 = can stretch to double rest length before clamping. " +
                    "Recommended range: 1.1–1.5. Lower = tighter shape; higher = dramatic deformation allowed."));

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Center / Rest", EditorStyles.boldLabel);

            EditorGUILayout.PropertyField(useRestPositionSprings,
                new GUIContent("Use Rest Position Springs",
                    "Each ring point gets its own kinematic anchor at its exact spawn position. " +
                    "A spring pulls it back to that world position regardless of body shape or concavity. " +
                    "Excellent shape retention for non-circular silhouettes. " +
                    "Replaces the shared centre spring. Recommended with Sprite Silhouette mode."));

            if (useRestPositionSprings.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(restPositionFrequency,
                    new GUIContent("Rest Frequency",
                        "Strength of pull back toward each point's spawn position. " +
                        "Higher → snappier shape restoration, stiffer feel, potential jitter. " +
                        "Lower → softer return, more deformation allowed. " +
                        "Recommended range: 3–10."));

                EditorGUILayout.PropertyField(restPositionDampingRatio,
                    new GUIContent("Rest Damping Ratio",
                        "Damping on rest-position springs. Prevents overshooting the spawn position. " +
                        "Recommended: 0.6–0.9. Values below 0.4 may cause continuous oscillation."));

                EditorGUILayout.Space(2);
                EditorGUILayout.PropertyField(enableRestLeash,
                    new GUIContent("Enable Rest Leash",
                        "Adds a hard maximum-distance constraint between each ring point and its rest anchor. " +
                        "The ring point cannot stretch further than Rest Leash Multiplier × Body Radius " +
                        "from its rest position, regardless of how fast the parent moves. " +
                        "This directly reduces the lag visible when the character runs or jumps. " +
                        "Requires Re-Setup to take effect."));

                if (enableRestLeash.boolValue)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(restLeashMultiplier,
                        new GUIContent("Rest Leash Multiplier",
                            "Maximum allowed distance from each ring point to its rest anchor, " +
                            "as a multiplier of Body Radius. " +
                            "Lower (0.05–0.2) → ring points stay very close to rest positions, minimal lag. " +
                            "Higher (0.4–1.0) → more jiggle freedom before the leash engages. " +
                            "Start at 0.3 and lower until the lag feels acceptable."));
                    EditorGUI.indentLevel--;
                }

                EditorGUI.indentLevel--;

                EditorGUILayout.HelpBox(
                    "Rest position springs pull each point back to its exact spawn position. " +
                    "Replaces the shared centre spring. Best paired with Sprite Silhouette mode.",
                    MessageType.Info);

                // ── Partial Soft Body ─────────────────────────────────────────
                EditorGUILayout.Space(4);
                EditorGUILayout.PropertyField(usePartialSoftBody,
                    new GUIContent("Use Partial Soft Body",
                        "Splits the ring into a Soft arc (mesh follows live physics points) and a " +
                        "Frozen arc (mesh reads rest-point positions — rigid, follows parent without jiggle).\n\n" +
                        "Requires 'Use Rest Position Springs' to be enabled.\n\n" +
                        "Use the Frozen Arc slider below to choose which portion of the ring is frozen, or " +
                        "paint individual points with the Scene-view paint tool for per-point control.\n" +
                        "Gizmos draw the two arcs in different colours so you can preview the split " +
                        "before entering Play Mode."));

                if (usePartialSoftBody.boolValue)
                {
                    if (!useRestPositionSprings.boolValue)
                    {
                        EditorGUILayout.HelpBox(
                            "Partial Soft Body requires 'Use Rest Position Springs' to be ON.",
                            MessageType.Warning);
                    }
                    else
                    {
                        EditorGUI.indentLevel++;

                        var ssbRing = (SpriteSoftBody2D)target;
                        bool hasRingMask = HasValidRingPaintMask(ssbRing);

                        if (hasRingMask)
                        {
                            EditorGUILayout.HelpBox(
                                "Paint mask active — arc sliders are overridden by per-point paint data.",
                                MessageType.Info);
                        }

                        if (isMeshMode)
                        {
                            EditorGUILayout.HelpBox(
                                "White points follow their rest anchors. Mesh vertices whose strongest handle is white stay at rest; " +
                                "the soft side still blends. Meshes with frozen ring points use CPU deformation.",
                                MessageType.None);
                        }

                        // ── Arc sliders (greyed out while paint mask is active) ──
                        EditorGUI.BeginDisabledGroup(hasRingMask);

                        EditorGUILayout.LabelField(new GUIContent("Frozen Arc (fallback)",
                            "The normalised [0–1] arc of ring points that will be frozen (mesh uses rest positions). " +
                            "Drag the left handle to set the start of the frozen arc; " +
                            "drag the right handle to set the end. " +
                            "Ignored when a paint mask is active."));

                        float fStart = partialFrozenStart.floatValue;
                        float fEnd   = partialFrozenEnd.floatValue;

                        EditorGUILayout.BeginHorizontal();
                        EditorGUI.BeginChangeCheck();
                        fStart = EditorGUILayout.FloatField(fStart, GUILayout.Width(44f));
                        if (EditorGUI.EndChangeCheck()) fStart = Mathf.Clamp01(fStart);
                        EditorGUILayout.MinMaxSlider(ref fStart, ref fEnd, 0f, 1f);
                        EditorGUI.BeginChangeCheck();
                        fEnd = EditorGUILayout.FloatField(fEnd, GUILayout.Width(44f));
                        if (EditorGUI.EndChangeCheck()) fEnd = Mathf.Clamp01(fEnd);
                        EditorGUILayout.EndHorizontal();

                        partialFrozenStart.floatValue = fStart;
                        partialFrozenEnd.floatValue   = fEnd;

                        float frozenPct = Mathf.Abs(fEnd - fStart) * 100f;
                        EditorGUILayout.HelpBox(
                            $"~{frozenPct:F0}% of the ring is frozen. " +
                            "Gizmos: cyan = soft, white = frozen.",
                            MessageType.None);

                        EditorGUI.EndDisabledGroup();

                        // ── Ring Offset (also greyed out while paint mask is active) ──
                        EditorGUI.BeginDisabledGroup(hasRingMask);
                        EditorGUILayout.Space(2);
                        EditorGUILayout.LabelField(new GUIContent("Ring Offset",
                            "Rotates the ring's counting origin — shifts which physical point " +
                            "is treated as index 0 for the frozen arc calculation.\n\n" +
                            "A magenta gizmo sphere marks the current origin point.\n" +
                            "Ignored when a paint mask is active."));

                        float rOff = partialRingOffset.floatValue;
                        EditorGUILayout.BeginHorizontal();
                        EditorGUI.BeginChangeCheck();
                        rOff = EditorGUILayout.FloatField(rOff, GUILayout.Width(44f));
                        if (EditorGUI.EndChangeCheck()) rOff = Mathf.Clamp01(rOff);
                        rOff = GUILayout.HorizontalSlider(rOff, 0f, 1f);
                        EditorGUI.BeginChangeCheck();
                        rOff = EditorGUILayout.FloatField(rOff, GUILayout.Width(44f));
                        if (EditorGUI.EndChangeCheck()) rOff = Mathf.Clamp01(rOff);
                        EditorGUILayout.EndHorizontal();
                        partialRingOffset.floatValue = rOff;
                        EditorGUI.EndDisabledGroup();

                        // ── Paint tool ───────────────────────────────────────
                        EditorGUILayout.Space(4);
                        EditorGUILayout.LabelField("Paint Tool", EditorStyles.boldLabel);

                        Color prevBgRing = GUI.backgroundColor;
                        GUI.backgroundColor = _ringPaintModeActive
                            ? new Color(0.4f, 1f, 0.4f)
                            : new Color(0.9f, 0.9f, 0.9f);

                        string ringPaintLabel = _ringPaintModeActive
                            ? (_ringPaintFreezing ? "● Painting: FREEZE  (click to change mode)" : "● Painting: THAW  (click to change mode)")
                            : "Open Paint Tool  (drag in Scene view)";

                        if (GUILayout.Button(new GUIContent(ringPaintLabel,
                                "Activate the Scene-view paint tool. " +
                                "Left-drag over ring points to toggle their frozen state.\n\n" +
                                "White = frozen  |  Cyan = soft\n\n" +
                                "Changes take effect immediately — no Re-Setup needed."),
                            GUILayout.Height(26)))
                        {
                            if (!_ringPaintModeActive)
                            {
                                _ringPaintModeActive = true;
                                _ringPaintFreezing   = true;
                            }
                            else
                            {
                                if (_ringPaintFreezing) _ringPaintFreezing = false;
                                else                    _ringPaintModeActive = false;
                            }
                            SceneView.RepaintAll();
                        }
                        GUI.backgroundColor = prevBgRing;

                        if (_ringPaintModeActive)
                        {
                            EditorGUILayout.HelpBox(
                                "Paint mode ON. Drag over ring points in the Scene view.\n" +
                                "Click the button above to switch FREEZE / THAW, then click again to exit.",
                                MessageType.None);
                        }

                        EditorGUI.BeginDisabledGroup(!hasRingMask);
                        if (GUILayout.Button(new GUIContent("Clear Paint Mask  (revert to arc sliders)",
                                "Removes all per-point paint data and reverts to the Frozen Arc sliders.")))
                        {
                            ssbRing.SetPartialPaintMask(null);
                            _ringPaintModeActive = false;
                            SceneView.RepaintAll();
                        }
                        EditorGUI.EndDisabledGroup();

                        EditorGUI.indentLevel--;
                    }
                }
            }
            else
            {
                EditorGUILayout.PropertyField(enableCenterSprings,
                    new GUIContent("Enable Center Springs",
                        "Adds a spring from each ring point to the central anchor body. " +
                        "Helps retain a round shape under gravity or persistent external forces. " +
                        "Disable for a floppy, deflated feel. Enable for a firm blob shape."));

                if (enableCenterSprings.boolValue)
                    EditorGUILayout.PropertyField(centerFrequencyScale,
                        new GUIContent("Center Frequency Scale",
                            "Frequency multiplier for centre springs relative to the main Frequency. " +
                            "Below 1.0 → softer core, rounder blob feel. " +
                            "Above 1.0 → rigid core with a soft deformable surface. " +
                            "Recommended range: 0.4–1.0."));
            }

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Cross Connections", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(crossConnectionStep,
                new GUIContent("Cross Connection Step",
                    "Connects each ring point to the point N steps away with an additional spring. " +
                    "0 = disabled (cheapest). 2 = diagonal connections reduce squash and collapse. " +
                    "Higher values add more internal scaffolding, useful for semi-rigid shapes. " +
                    "Recommended: 0 for soft blobs, 2–3 for shapes that must resist collapse."));

            if (crossConnectionStep.intValue >= 2)
                EditorGUILayout.PropertyField(crossFrequencyScale,
                    new GUIContent("Cross Frequency Scale",
                        "Frequency multiplier for cross-connection springs relative to the main Frequency. " +
                        "Lower (0.4–0.7): body can still deform while resisting full collapse. " +
                        "Higher (0.8–1.2): cross connections as stiff as neighbour springs."));
        });

        // ── Centre Point ──────────────────────────────────────────────────────
        foldCentre = DrawSection("Centre Point (Balloon Core)", foldCentre, 1, () =>
        {
            EditorGUILayout.PropertyField(enableCentrePoint,
                new GUIContent("Enable Centre Point",
                    "Spawns a free-moving Rigidbody2D at the body's centre, connected to the " +
                    "anchor by a spring and to every ring point by individual springs.\n\n" +
                    "Unlike static centre springs (which pull toward a fixed position), this " +
                    "centre body floats and lags when the character accelerates — producing " +
                    "natural squash and stretch jiggle automatically with no animation code.\n\n" +
                    "Can coexist with Rest Position Springs. Requires Re-Setup."));

            if (enableCentrePoint.boolValue)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(centrePointMass,
                    new GUIContent("Centre Mass",
                        "Mass of the floating centre body.\n" +
                        "Lower = snappier, more reactive bounce.\n" +
                        "Higher = heavier squash with more inertia.\n" +
                        "Recommended: 0.1–0.5."));

                EditorGUILayout.PropertyField(centreSpringFrequencyScale,
                    new GUIContent("Spring Frequency Scale",
                        "Frequency of centre→ring springs as a multiplier of the main Frequency.\n" +
                        "Below 1.0 → loose core with lots of play.\n" +
                        "Above 1.0 → stiff core, ring points cluster tightly around the centre.\n" +
                        "Recommended: 0.6–1.0."));

                EditorGUILayout.PropertyField(centreSpringDampingRatio,
                    new GUIContent("Spring Damping Ratio",
                        "Damping ratio for centre→ring springs.\n" +
                        "Higher → less oscillation when the centre bounces.\n" +
                        "Recommended: 0.4–0.7."));

                EditorGUILayout.PropertyField(centreMaxStretchMultiplier,
                    new GUIContent("Max Stretch Multiplier",
                        "Hard leash from each ring point to the centre body.\n" +
                        "Points cannot move farther than restDist × this value.\n" +
                        "Prevents the spring network tearing apart under large impacts.\n" +
                        "Recommended: 1.2–1.6."));

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Push Collider (Internal Skeleton)", EditorStyles.boldLabel);

                EditorGUILayout.PropertyField(centrePushCollider,
                    new GUIContent("Enable Push Collider",
                        "Adds a CircleCollider2D to the centre point that physically stops ring " +
                        "points from collapsing inward.\n\n" +
                        "Because this collider belongs to the centre body's own Rigidbody2D (not " +
                        "the character's), ring point contacts add forces to the centre — NOT to " +
                        "the character. This is a zero-penalty internal shape constraint.\n\n" +
                        "A blue gizmo circle shows the collider boundary in the Scene view."));

                if (centrePushCollider.boolValue)
                {
                    EditorGUILayout.PropertyField(centreColliderRadius,
                        new GUIContent("Collider Radius",
                            "Radius of the centre push collider in local units.\n" +
                            "Size it to cover the inner region of the sprite.\n" +
                            "Ring points touching this boundary are pushed outward, preventing " +
                            "inward collapse without any force penalty to the character.\n" +
                            "Adjust until the blue gizmo circle fits neatly inside the ring."));
                }

                EditorGUILayout.Space(2);
                EditorGUILayout.HelpBox(
                    "Centre Point replaces the static radial centre spring.\n" +
                    "Rest Position Springs can remain active alongside it — they work on " +
                    "individual points; the centre point works on the whole body volume.",
                    MessageType.None);

                EditorGUI.indentLevel--;
            }
        });

        // ── Auto-Repair ───────────────────────────────────────────────────────
        foldAutoRepair = DrawSection("Auto-Repair", foldAutoRepair, 3, () =>
        {
            EditorGUILayout.PropertyField(enableAutoRepair,
                new GUIContent("Enable Auto-Repair",
                    "Monitors ring point positions each physics step.\n\n" +
                    "If any point escapes beyond the orange gizmo circle, or if the body " +
                    "area collapses / explodes past the configured thresholds, RecoverShape() " +
                    "is called automatically after the cooldown.\n\n" +
                    "The orange circle in the Scene view shows the escape boundary — size it " +
                    "to just outside the body's normal jiggle range."));

            if (enableAutoRepair.boolValue)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(repairEscapeMultiplier,
                    new GUIContent("Escape Multiplier",
                        "Ring points farther from the body centre than bodyRadius × this value " +
                        "trigger a repair.\n" +
                        "The orange gizmo circle shows this boundary.\n" +
                        "Set large enough to allow normal jiggle (1.5–2.0 recommended) but " +
                        "tight enough to catch explosions or escaped points."));

                EditorGUILayout.PropertyField(repairExpansionThreshold,
                    new GUIContent("Expansion Threshold",
                        "Repair triggers when the body area exceeds restArea × this value.\n" +
                        "Catches a body that has blown apart or expanded too far.\n" +
                        "Recommended: 2.0–3.0."));

                EditorGUILayout.PropertyField(repairCollapseThreshold,
                    new GUIContent("Collapse Threshold",
                        "Repair triggers when the body area drops below restArea × this value.\n" +
                        "Catches a fully collapsed or imploded body.\n" +
                        "Recommended: 0.1–0.2."));

                EditorGUILayout.PropertyField(repairCooldown,
                    new GUIContent("Repair Cooldown",
                        "Minimum seconds between successive auto-repairs.\n" +
                        "Prevents rapid oscillating repairs from fighting the solver.\n" +
                        "Recommended: 1.0–3.0 s."));

                EditorGUILayout.Space(2);
                if (Application.isPlaying)
                    EditorGUILayout.HelpBox(
                        "Auto-Repair active. Watch the orange boundary circle in the Scene " +
                        "view — if a ring point leaves it, RecoverShape() will fire.",
                        MessageType.None);
                else
                    EditorGUILayout.HelpBox(
                        "The orange circle preview shows the escape boundary. " +
                        "Tune Escape Multiplier until it sits just outside normal jiggle.",
                        MessageType.None);

                EditorGUI.indentLevel--;
            }
        });

        // ── Morph Bounds ──────────────────────────────────────────────────────
        foldMorphBounds = DrawSection("Morph Bounds", foldMorphBounds, 3, () =>
        {
            EditorGUILayout.PropertyField(enableMorphBounds,
                new GUIContent("Enable Morph Bounds",
                    "Limits rendered mesh positions for visual deformation only; physics points " +
                    "are not constrained.\n\n" +
                    "Mode and offset changes apply live. Re-Setup is needed after changing the " +
                    "source sprite, its Physics Shape, or the ring setup."));

            if (enableMorphBounds.boolValue)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(morphBoundsMode,
                    new GUIContent("Mode",
                        "PerPointRadius — each ring point has a local-space radius around its " +
                        "rest anchor. When a rendered point goes out of bounds, it snaps to the " +
                        "live rest anchor when available, otherwise to its cached last-good position.\n" +
                        "Radius auto calibration is unchanged. Yellow gizmo circles show the per-point zones.\n\n" +
                        "SpriteOutline — uses a continuous signed-distance band around the sprite's " +
                        "largest-perimeter Physics Shape, following the live rest ring/bones and " +
                        "respecting Outer Offset and Inner Offset. If no usable sprite Physics Shape " +
                        "is available, the spawn ring is used instead. Interior lattice points check " +
                        "only the outer limit and may remain inside the core.\n" +
                        "Green and red gizmos show the continuous outer and inner contours."));

                bool isPPR = morphBoundsMode.enumValueIndex == 1; // PerPointRadius

                if (isPPR)
                {
                    EditorGUILayout.PropertyField(morphPointRadius,
                        new GUIContent("Morph Radius",
                            "Maximum distance, in local units, for a rendered ring point from its " +
                            "rest anchor. When it goes out of bounds, the rendered position snaps " +
                            "to the live rest anchor if available, or its cached last-good position otherwise.\n\n" +
                            "Radius auto calibration is unchanged. Yellow gizmo circles show the " +
                            "per-point zones."));
                }
                else
                {
                    EditorGUILayout.PropertyField(morphOuterOffset,
                        new GUIContent("Outer Offset",
                            "Maximum allowed outward distance from the sprite Physics Shape's " +
                            "signed-distance boundary, in local units. The limit follows the live " +
                            "rest ring/bones. Interior lattice points are checked against this outer " +
                            "limit only.\n" +
                            "Green gizmo contour shows the continuous outer limit. Changes apply live."));

                    EditorGUILayout.PropertyField(morphInnerOffset,
                        new GUIContent("Inner Offset",
                            "Maximum allowed inward distance from the sprite Physics Shape's " +
                            "signed-distance boundary, in local units. The limit follows the live " +
                            "rest ring/bones.\n" +
                            "0 disables the inner collapse limit. Red gizmo contour shows the " +
                            "continuous inner limit. Changes apply live."));
                }

                EditorGUILayout.Space(2);

                if (Application.isPlaying)
                {
                    string hint = isPPR
                        ? "Yellow circles = per-point drawable zones. Out-of-bounds rendering snaps to the live rest anchor when available, otherwise the cached last-good position."
                        : "Green contour = continuous outer limit. Red contour = continuous inner limit. Interior lattice points are checked only against the outer limit.";
                    EditorGUILayout.HelpBox(hint, MessageType.None);
                }
                else
                {
                    string hint = isPPR
                        ? "Yellow gizmo circles preview each point's drawable zone. Morph Radius changes apply live."
                        : "Green / red gizmo contours preview the continuous outer / inner limits. Offset changes apply live; Re-Setup only after changing the source sprite, its Physics Shape, or ring setup.";
                    EditorGUILayout.HelpBox(hint, MessageType.None);
                }

                EditorGUI.indentLevel--;
            }
        });

        // ── Performance Optimization ───────────────────────────────────────────────
        foldPerformance = DrawSection("Performance Optimization", foldPerformance, 4, () =>
        {
            // ── GPU Visual Interpolation ──────────────────────────────────────
            EditorGUILayout.LabelField("Visual Deformation", EditorStyles.boldLabel);
            bool usesMeshDeformation = renderMode.enumValueIndex ==
                                       (int)SpriteSoftBody2D.SoftBodyRenderMode.MeshDeformation;
            EditorGUI.BeginDisabledGroup(!usesMeshDeformation);
            EditorGUILayout.PropertyField(useGPUForVisualInterpolation,
                new GUIContent("GPU Visual Interpolation",
                    "Uses a compute shader to interpolate and write mesh vertices directly on the GPU. " +
                    "Physics remains on the CPU. Unsupported devices automatically use the existing CPU path."));
            EditorGUI.EndDisabledGroup();

            if (!usesMeshDeformation)
            {
                EditorGUILayout.HelpBox(
                    "GPU Visual Interpolation applies only to Mesh Deformation. SpriteShape Spline already " +
                    "uses Unity's SpriteShape rendering path.",
                    MessageType.Info);
            }
            else if (useGPUForVisualInterpolation.boolValue)
            {
                EditorGUILayout.HelpBox(
                    "Moves per-vertex interpolation, tangent rotation, and Laplacian smoothing to a compute " +
                    "shader. Rigidbody2D simulation and the small handle-position upload remain CPU-side. " +
                    "If compute shaders or the mesh format are unsupported, CPU deformation is used automatically.",
                    MessageType.Info);
            }

            EditorGUILayout.Space(6);

            // ── Visibility Culling ────────────────────────────────────────────
            EditorGUILayout.LabelField("Visibility Culling", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(enableVisibilityCulling,
                new GUIContent("Visibility Culling",
                    "Pauses all FixedUpdate and Update work when no camera can see this soft body's renderer.\n\n" +
                    "Uses Unity's OnBecameVisible / OnBecameInvisible callbacks on the mesh/shape child. " +
                    "The body resumes the instant it re-enters any camera's frustum.\n\n" +
                    "Only lightweight camera-bound checks remain while culled; simulation and deformation stop. " +
                    "Works with Cinemachine — Cinemachine cameras use a standard Camera component internally."));

            if (enableVisibilityCulling.boolValue)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(visibilityCullDelay,
                    new GUIContent("Cull Delay",
                        "Seconds the simulation keeps running after the body becomes invisible before pausing.\n\n" +
                        "Prevents a jarring pop when the body re-enters the screen mid-motion. " +
                        "0 = pause immediately. Recommended: 0.5–2.0 s."));

                EditorGUILayout.Space(4);

                EditorGUILayout.PropertyField(enableProximityWake,
                    new GUIContent("Proximity Wake",
                        "Also wakes the body when any active camera comes within the Proximity Distance — " +
                        "even if the body is not yet in the camera's frustum.\n\n" +
                        "Prevents a pop-in where the body was asleep and suddenly appears mid-bounce " +
                        "the frame it enters the frustum. Requires Visibility Culling ON."));

                if (enableProximityWake.boolValue)
                {
                    EditorGUI.indentLevel++;
                    EditorGUILayout.PropertyField(proximityWakeDistance,
                        new GUIContent("Proximity Distance",
                            "World-unit distance from the soft body's centre to the nearest active camera " +
                            "that triggers a wake-up.\n\n" +
                            "Set this to roughly 1–2 screen widths. Typical: 10–30 units."));
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.Space(4);

                EditorGUILayout.PropertyField(enablePhysicsSleep,
                    new GUIContent("Physics Sleep",
                        "When culled (by visibility or distance), puts physics bodies into a low-activity state. " +
                        "Choose the sleep mode below depending on whether other objects stand on this soft body."));

                if (enablePhysicsSleep.boolValue)
                {
                    EditorGUI.indentLevel++;

                    EditorGUILayout.PropertyField(physicsSleepKeepColliders,
                        new GUIContent("Platform Safe (Keep Colliders)",
                            "OFF — simulated = false (maximum saving). Removes bodies AND colliders from " +
                            "Box2D. Other objects can fall through while sleeping.\n\n" +
                            "ON — preserves a stationary platform surface. With Single Collider Sleep Proxy " +
                            "enabled, the generated soft-body network is fully removed and replaced by one " +
                            "polygon collider while asleep."));

                    if (physicsSleepKeepColliders.boolValue)
                    {
                        EditorGUILayout.PropertyField(useSingleColliderSleepProxy,
                            new GUIContent("Single Collider Sleep Proxy",
                                "Recommended: ON. While sleeping, one polygon collider preserves the platform " +
                                "surface and every generated soft-body Rigidbody2D is removed from Box2D.\n\n" +
                                "Disable only if a complex or self-intersecting outline cannot be represented " +
                                "correctly by a PolygonCollider2D."));

                        if (useSingleColliderSleepProxy.boolValue)
                        {
                            EditorGUILayout.HelpBox(
                                "Optimized platform sleep: one stationary polygon remains collideable; ring, " +
                                "lattice, rest-anchor, centre, and chain-link bodies are fully unsimulated.",
                                MessageType.Info);
                        }
                        else
                        {
                            EditorGUILayout.HelpBox(
                                "Legacy platform sleep keeps every outer collider registered as Kinematic. " +
                                "This is substantially more expensive and should only be used as a compatibility fallback.",
                                MessageType.Warning);

                            EditorGUILayout.Space(4);
                            EditorGUILayout.PropertyField(sleepDisableLattice,
                                new GUIContent("Sleep: Disable Lattice",
                                    "Legacy mode only. Removes interior lattice bodies while outer ring bodies " +
                                    "remain Kinematic and collideable."));
                        }
                    }
                    else
                    {
                        EditorGUILayout.HelpBox(
                            "Full sleep (simulated = false): maximum CPU saving.\n" +
                            "Colliders are removed — objects resting ON this body will fall through while it is culled.\n" +
                            "Safe for free-floating soft bodies that nothing stands on.",
                            MessageType.Warning);
                    }

                    bool usesFullPhysicsSuspension = !physicsSleepKeepColliders.boolValue ||
                                                     useSingleColliderSleepProxy.boolValue;
                    if (usesFullPhysicsSuspension)
                    {
                        EditorGUILayout.Space(4);
                        EditorGUILayout.PropertyField(deactivateGeneratedObjectsWhileSleeping,
                            new GUIContent("Deactivate Generated Objects",
                                "Deactivates ring points, lattice points, centre points, and chain links while " +
                                "physics sleeps. Rest anchors remain active as stable transform references but are " +
                                "unsimulated. The complete network is aligned before simulation resumes."));
                    }


                    EditorGUILayout.Space(4);

                    // ── Repair on transition ──────────────────────────────────
                    EditorGUILayout.PropertyField(sleepRepairOnTransition,
                        new GUIContent("Sleep: Repair On Transition",
                            "When enabled, RepairJointIntegrity() runs automatically each time the soft body " +
                            "transitions into or out of physics sleep.\n\n" +
                            "On sleep: repairs broken joints before freezing the spring network.\n" +
                            "On wake: verifies and rebuilds the spring network before physics resumes, " +
                            "preventing a partially-broken body from exploding on the first active frame.\n\n" +
                            "Adds a small one-frame cost per transition. Recommended: ON for bodies " +
                            "subject to collisions or high forces that can break joints."));

                    if (sleepRepairOnTransition.boolValue)
                    {
                        EditorGUILayout.HelpBox(
                            "RepairJointIntegrity() will run on every sleep and wake transition.\n" +
                            "Spring network is verified and rebuilt if any joints were destroyed.",
                            MessageType.Info);
                    }

                    EditorGUILayout.Space(4);

                    EditorGUILayout.PropertyField(enableDistanceSleep,
                        new GUIContent("Distance Sleep",
                            "Sleeps this body when every active camera is further than the threshold distance " +
                            "(measured in the XY plane, Z is ignored).\n\n" +
                            "This is the recommended option for PLATFORM soft bodies — they are always visible " +
                            "while on-screen so the standard frustum-based cull never fires, but this will " +
                            "sleep them as soon as they scroll beyond the threshold distance.\n\n" +
                            "Does NOT require Visibility Culling to be enabled. Works standalone."));

                    if (enableDistanceSleep.boolValue)
                    {
                        EditorGUI.indentLevel++;
                        EditorGUILayout.PropertyField(distanceSleepThreshold,
                            new GUIContent("Distance Threshold",
                                "XY-plane world-unit distance. When every active camera is further than this " +
                                "from the soft body centre, Physics Sleep is triggered.\n\n" +
                                "Set to roughly half your camera's visible world-width. Typical: 20–60 units."));
                        EditorGUI.indentLevel--;

                        EditorGUILayout.HelpBox(
                            "Distance Sleep fires when all cameras are beyond the threshold in XY space.\n" +
                            "Ideal for platforms: they sleep when off-screen and wake before they re-enter the frame.",
                            MessageType.Info);
                    }

                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.HelpBox(
                    Application.isPlaying
                        ? "Visibility culling active — simulation pauses while off-screen."
                        : "Visibility culling active. Requires a Renderer child — run Setup first.",
                    MessageType.None);

                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(6);

            // ── Fixed Timestep Override ───────────────────────────────────────
            EditorGUILayout.LabelField("Fixed Timestep", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(overrideFixedTimestep,
                new GUIContent("Override Fixed Timestep",
                    "Applies a custom Fixed Timestep value (Time.fixedDeltaTime) when Setup runs, " +
                    "and restores the original value on Cleanup.\n\n" +
                    "WARNING: this is GLOBAL — it affects ALL physics in the scene, not just this body.\n\n" +
                    "Raising the timestep (e.g. 0.033 or 0.04) reduces physics CPU cost significantly. " +
                    "Jelly/flesh soft bodies tolerate higher values well."));

            if (overrideFixedTimestep.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(overrideFixedTimestepValue,
                    new GUIContent("Timestep Value",
                        "Fixed Timestep to apply on Setup.\n\n" +
                        "0.02 = 50 Hz (Unity default)\n" +
                        "0.033 = 33 Hz (recommended — saves ~33% physics CPU)\n" +
                        "0.04 = 25 Hz (saves ~50%, bodies feel slightly floatier)\n" +
                        "0.05 = 20 Hz (maximum practical — noticeable on rigid bodies)"));

                float hz = 1f / Mathf.Max(0.001f, overrideFixedTimestepValue.floatValue);
                MessageType msgType = overrideFixedTimestepValue.floatValue > 0.05f
                    ? MessageType.Warning : MessageType.Info;
                EditorGUILayout.HelpBox(
                    $"≈ {hz:F0} Hz physics. Current project default: {1f / Time.fixedDeltaTime:F0} Hz " +
                    $"({Time.fixedDeltaTime:F4} s). Applied globally on Setup.",
                    msgType);
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(6);

            // ── Update Throttle ───────────────────────────────────────────────
            EditorGUILayout.LabelField("Update Throttle", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(enableUpdateThrottle,
                new GUIContent("Update Throttle",
                    "Runs overlay code (pressure, damping, ripple, morph bounds, mesh deformation) " +
                    "every N steps instead of every frame.\n\n" +
                    "The spring network still simulates every FixedUpdate via Unity's physics — " +
                    "only your custom overlay passes are throttled.\n\n" +
                    "At interval 2: ~50% cost. At interval 3: ~33% cost.\n" +
                    "Recommended for background or distant soft bodies."));

            if (enableUpdateThrottle.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(updateThrottleInterval,
                    new GUIContent("Throttle Interval",
                        "Run overlay code every N physics/render steps.\n\n" +
                        "2 = every other step (~50% cost).\n" +
                        "3 = every third step (~33% cost).\n" +
                        "Values above 4 may cause visible temporal aliasing at normal physics rates.\n" +
                        "Recommended: 2–3."));
                EditorGUILayout.HelpBox(
                    $"Overlay code runs every {updateThrottleInterval.intValue} steps. " +
                    "Spring physics still simulates every FixedUpdate.",
                    MessageType.None);
                EditorGUI.indentLevel--;
            }
        });

        // ── Ripple Propagation ────────────────────────────────────────────────
        foldRipple = DrawSection("Ripple Propagation", foldRipple, 2, () =>
        {
            EditorGUILayout.PropertyField(enableRipple,
                new GUIContent("Enable Ripple",
                    "When a ring point receives a sudden velocity spike (collision, impulse, or " +
                    "external force), a sine-pulse wave is generated and travels around the ring " +
                    "in both directions, applying a brief radial outward force to each point as the " +
                    "wavefront passes.\n\n" +
                    "The result is a jello/jiggle ripple — the impact site deforms first, then the " +
                    "wave travels to the opposite side of the body.\n\n" +
                    "Works on top of the normal spring network. No Re-Setup required.\n\n" +
                    "Use TriggerRippleAt() or TriggerRippleAtPoint() to fire ripples from code."));

            if (enableRipple.boolValue)
            {
                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(rippleVelocityThreshold,
                    new GUIContent("Velocity Threshold",
                        "Minimum speed gain (units/s) a ring point must receive in a single FixedUpdate " +
                        "to be treated as a collision and trigger a ripple.\n\n" +
                        "Lower = more sensitive (gentle touches trigger ripples).\n" +
                        "Higher = only strong impacts trigger ripples.\n" +
                        "Recommended: 1–5 for gameplay, 0.5–2 for jiggle physics."));

                EditorGUILayout.PropertyField(rippleForce,
                    new GUIContent("Ripple Force",
                        "Peak radial force (Newtons) applied to each ring point as the wavefront passes.\n\n" +
                        "Actual impulse is modulated by the sine envelope, spatial decay, and time fade — " +
                        "so points near the impact get the full force and distant points get a fraction.\n" +
                        "Recommended: 5–20 for subtle jiggle, 20–40 for exaggerated jello."));

                EditorGUILayout.PropertyField(ripplePropagationSpeed,
                    new GUIContent("Propagation Speed",
                        "How fast the wavefront travels around the ring in ring-steps per second.\n\n" +
                        "At speed 6 with 12 ring points, the wave reaches the opposite side in ~1 s.\n" +
                        "Recommended: 4–10 for jiggle, 2–4 for slow jello."));

                EditorGUILayout.PropertyField(rippleWaveWidth,
                    new GUIContent("Wave Width",
                        "Width of the sine pulse in ring-steps.\n\n" +
                        "1 = narrow pulse (one point at a time). 3 = wide pulse (several points simultaneously).\n" +
                        "Recommended: 1–2 for crisp wave, 2–4 for soft jello."));

                EditorGUILayout.PropertyField(rippleSpatialDecay,
                    new GUIContent("Spatial Decay",
                        "Exponential decay of the ripple force per ring-step from the origin.\n\n" +
                        "0 = no decay (all points hit equally). Higher = wave dies out faster with distance.\n" +
                        "Recommended: 0.2–0.8 for a natural wave; 0 for a full-body jello shake."));

                EditorGUILayout.PropertyField(rippleTimeFade,
                    new GUIContent("Time Fade",
                        "Exponential decay of the ripple force over time after it was spawned.\n\n" +
                        "Higher = short sharp pop. Lower = long ringing resonance.\n" +
                        "Recommended: 1–4."));

                EditorGUILayout.PropertyField(rippleMaxConcurrent,
                    new GUIContent("Max Concurrent",
                        "Maximum number of ripple waves active at the same time.\n\n" +
                        "When the cap is reached the oldest wave is evicted for the new one.\n" +
                        "4 is sufficient for normal gameplay."));

                EditorGUILayout.Space(2);
                string rippleHint = Application.isPlaying
                    ? "Ripple is live. Collide with the body or call TriggerRippleAt() to see the wave."
                    : "No Re-Setup needed — ripple is purely runtime. Adjust and test in Play Mode.";
                EditorGUILayout.HelpBox(rippleHint, MessageType.None);

                EditorGUI.indentLevel--;
            }
        });

        // ── Interior Lattice ───────────────────────────────────────────────────
        foldLattice = DrawSection("Interior Lattice", foldLattice, 2, () =>
        {
            EditorGUILayout.HelpBox(
                "Adds concentric inner rings of physics points connected in a " +
                "web-like grid to improve ripple propagation through the body volume.\n\n" +
                "Performance cost is significant: each ring adds roughly the same number of " +
                "joints as the outer ring. Enable and test to ensure it is worth the cost for your use case.",
                MessageType.Warning);

            EditorGUILayout.PropertyField(enableInteriorLattice,
                new GUIContent("Enable Interior Lattice",
                    "Spawns inner physics rings inside the body connected to the outer ring and to each " +
                    "other with springs. Waves initiated on the outer ring propagate inward and back out, " +
                    "creating a richer volumetric ripple effect.\n\n" +
                    "Requires Re-Setup."));

            if (enableInteriorLattice.boolValue)
            {
                EditorGUI.indentLevel++;

                SafePropertyField(latticeArrangement,
                    new GUIContent("Arrangement",
                        "Radial — concentric rings shrunk from the sprite outline inward. " +
                        "Naturally conforms to the body shape. Best for round, organic, or blob-like sprites.\n\n" +
                        "Uniform Grid — Cartesian grid clipped to the sprite outline. " +
                        "Gives even interior point density and deforms more predictably for rectangular " +
                        "or boxy shapes such as water pools, blocks, or pillows.\n\n" +
                        "Requires Re-Setup."));

                bool isRadial = latticeArrangement.enumValueIndex == 0;

                if (isRadial)
                {
                    SafePropertyField(latticeRingCount,
                        new GUIContent("Ring Count",
                            "Number of concentric inner rings.\n\n" +
                            "1 = one ring at 50% radius (~×2 joints).\n" +
                            "2 = rings at 66% and 33% radius (~×3 joints).\n" +
                            "3 = rings at 75%, 50%, 25% radius (~×4 joints).\n" +
                            "Start with 1."));
                }
                else
                {
                    SafePropertyField(latticeGridResX,
                        new GUIContent("Grid Columns (X)",
                            "Number of physics point columns along the horizontal axis.\n\n" +
                            "Increase for wide sprites; decrease for narrow ones.\n" +
                            "The preview gizmo updates live — tweak until the dot density looks right.\n\n" +
                            "Requires Re-Setup."));
                    SafePropertyField(latticeGridResY,
                        new GUIContent("Grid Rows (Y)",
                            "Number of physics point rows along the vertical axis.\n\n" +
                            "Increase for tall sprites; decrease for flat ones.\n" +
                            "The preview gizmo updates live — tweak until the dot density looks right.\n\n" +
                            "Requires Re-Setup."));
                    SafePropertyField(latticeGridAlphaClip,
                        new GUIContent("Sprite Alpha Clip",
                            "Skip grid lattice points that fall on transparent sprite pixels.\n\n" +
                            "Eliminates physics bodies inside holes or cutouts (e.g. pretzel holes, " +
                            "letter gaps) — fewer Rigidbody2D instances, better performance.\n\n" +
                            "Requires Read/Write enabled on the sprite texture Import Settings.\n\n" +
                            "Requires Re-Setup."));
                    if (latticeGridAlphaClip.boolValue)
                    {
                        EditorGUI.indentLevel++;
                        SafePropertyField(latticeGridAlphaThreshold,
                            new GUIContent("Alpha Threshold",
                                "Grid points with sprite alpha below this value are skipped.\n\n" +
                                "0.1 = skip nearly-transparent pixels (recommended).\n" +
                                "0.5 = skip anything less than half-opaque.\n\n" +
                                "Requires Re-Setup."));
                        EditorGUI.indentLevel--;
                    }
                }

                SafePropertyField(latticeFrequencyScale,
                    new GUIContent("Frequency Scale",
                        "Lattice spring frequency as a multiplier of the main Frequency.\n\n" +
                        "0.5 = softer lattice (ripple-friendly, less rigid).\n" +
                        "1.0 = same stiffness as outer neighbour springs.\n" +
                        "Recommended: 0.4–0.8."));

                SafePropertyField(latticeDampingRatio,
                    new GUIContent("Damping Ratio",
                        "Damping ratio for all lattice springs.\n" +
                        "Recommended: match the main Damping Ratio (0.3–0.7)."));

                SafePropertyField(latticePointMass,
                    new GUIContent("Point Mass",
                        "Mass of each interior lattice Rigidbody2D.\n\n" +
                        "Keep lighter than ring Point Mass (30–60 %) so interior nodes " +
                        "transmit wave energy without overpowering the outer ring.\n" +
                        "Recommended: ~0.1–0.2 when Point Mass is 0.3."));

                EditorGUILayout.Space(4);
                SafePropertyField(latticeInsetFraction,
                    new GUIContent("Lattice Inset",
                        "Pulls all lattice points inward from the sprite outline, leaving a clear " +
                        "band between the outer physics ring and the nearest lattice point.\n\n" +
                        "0 = lattice fills the full interior (default).\n" +
                        "0.25 = inner 75 % of the sprite area is used.\n" +
                        "0.5 = inner half only — keeps lattice well away from the skin.\n\n" +
                        "The cyan boundary in the Scene gizmo shows the inset zone live.\n\n" +
                        "Requires Re-Setup."));

                EditorGUILayout.Space(4);
                SafePropertyField(latticePointRadius,
                    new GUIContent("Lattice Point Radius",
                        "Radius of each interior lattice point's CircleCollider2D.\n\n" +
                        "Set smaller than Point Radius so lattice bodies fit inside the outer ring " +
                        "without physically overlapping it. Recommended: 50–70 % of Point Radius.\n\n" +
                        "Requires Re-Setup."));

                EditorGUILayout.Space(4);
                SafePropertyField(useLatticeRestSprings,
                    new GUIContent("Use Rest Springs",
                        "Give each lattice point its own kinematic rest anchor. A zero-distance spring " +
                        "pulls each lattice point back toward its spawn position independently, giving " +
                        "the interior lattice shape memory.\n\n" +
                        "Requires Re-Setup."));

                if (useLatticeRestSprings.boolValue)
                {
                    EditorGUI.indentLevel++;
                    SafePropertyField(latticeRestFrequency,
                        new GUIContent("Rest Frequency",
                            "Spring frequency for lattice rest-position springs. " +
                            "Higher = snappier return. Recommended: 4–10."));
                    SafePropertyField(latticeRestDampingRatio,
                        new GUIContent("Rest Damping Ratio",
                            "Damping ratio for lattice rest-position springs. " +
                            "Recommended: 0.5–0.7."));
                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Partial Lattice — Freeze Nodes", EditorStyles.boldLabel);
                SafePropertyField(usePartialLattice,
                    new GUIContent("Enable Partial Lattice",
                        "When enabled, selected lattice points are set Kinematic — they lock to their " +
                        "rest position while the remaining points stay fully dynamic.\n\n" +
                        "Use the paint tool below for per-point control, or the Frozen Radius slider " +
                        "for an automatic radial cutoff.\n\n" +
                        "Requires Re-Setup."));

                if (usePartialLattice.boolValue)
                {
                    EditorGUI.indentLevel++;

                    // ── Paint mask status ──────────────────────────────────────────
                    var ssb = (SpriteSoftBody2D)target;
                    bool hasPaintMask = HasValidPaintMask(ssb);

                    if (hasPaintMask)
                    {
                        EditorGUILayout.HelpBox(
                            "Paint mask active — radius slider is overridden by per-point paint data.",
                            MessageType.Info);
                    }

                    // ── Radius fallback (disabled when paint mask is active) ────────
                    EditorGUI.BeginDisabledGroup(hasPaintMask);
                    SafePropertyField(latticeFrozenRadiusFraction,
                        new GUIContent("Frozen Radius (fallback)",
                            "Normalised radial threshold (0 = centre, 1 = outer edge).\n\n" +
                            "Lattice nodes with (restPos / outerRadius) > this value are frozen. " +
                            "E.g. 0.6 locks the outer 40 % of the lattice rigid.\n\n" +
                            "Ignored when a paint mask is active. Requires Re-Setup."));
                    EditorGUI.EndDisabledGroup();

                    EditorGUILayout.Space(4);

                    // ── Paint tool toggle ──────────────────────────────────────────
                    Color prevBg = GUI.backgroundColor;
                    GUI.backgroundColor = _paintModeActive
                        ? new Color(0.4f, 1f, 0.4f)
                        : new Color(0.9f, 0.9f, 0.9f);

                    string paintBtnLabel = _paintModeActive
                        ? (_paintFreezing ? "● Painting: FREEZE  (click to change mode)" : "● Painting: THAW  (click to change mode)")
                        : "Open Paint Tool  (drag in Scene view)";

                    if (GUILayout.Button(new GUIContent(paintBtnLabel,
                            "Activate the Scene-view paint tool. " +
                            "Left-drag over lattice nodes to toggle their frozen state.\n\n" +
                            "Green dot = dynamic  |  Red dot = frozen\n\n" +
                            "Changes take effect after Re-Setup."),
                        GUILayout.Height(26)))
                    {
                        if (!_paintModeActive)
                        {
                            _paintModeActive = true;
                            _paintFreezing   = true;
                        }
                        else
                        {
                            // Cycle: freeze → thaw → off
                            if (_paintFreezing) _paintFreezing = false;
                            else                _paintModeActive = false;
                        }
                        SceneView.RepaintAll();
                    }
                    GUI.backgroundColor = prevBg;

                    if (_paintModeActive)
                    {
                        EditorGUILayout.HelpBox(
                            "Paint mode ON. Drag over nodes in the Scene view.\n" +
                            "Click button above to switch between FREEZE / THAW, then click again to exit.",
                            MessageType.None);
                    }

                    // ── Clear paint mask ───────────────────────────────────────────
                    EditorGUI.BeginDisabledGroup(!hasPaintMask);
                    if (GUILayout.Button(new GUIContent("Clear Paint Mask  (revert to radius mode)",
                            "Removes all per-point paint data and reverts to the Frozen Radius slider. " +
                            "Requires Re-Setup to take effect.")))
                    {
                        ssb.SetLatticePaintMask(null);
                        _paintModeActive = false;
                        SceneView.RepaintAll();
                    }
                    EditorGUI.EndDisabledGroup();

                    EditorGUI.indentLevel--;
                }

                EditorGUILayout.Space(2);
                EditorGUILayout.HelpBox(
                    "Requires Re-Setup after any change. Watch the profiler — " +
                    "Physics.Simulate cost will increase proportionally to Ring Count.",
                    MessageType.Info);

                EditorGUI.indentLevel--;
            }
        });

        // ── Chain Links ───────────────────────────────────────────────────────
        foldChain = DrawSection("Chain Links (Physical Skin)", foldChain, 2, () =>
        {
            EditorGUILayout.PropertyField(enableChainLinks,
                new GUIContent("Enable Chain Links",
                    "Spawns a rigid CapsuleCollider2D segment between every pair of adjacent ring points. " +
                    "Creates a continuous physical skin that prevents small objects slipping between ring gaps. " +
                    "CPU cost scales with Point Count. Requires Re-Setup to rebuild geometry."));

            if (enableChainLinks.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(chainLinkThickness,
                    new GUIContent("Chain Link Thickness",
                        "Half-thickness of each chain capsule in local units. " +
                        "Increase to block smaller objects from passing through the surface. " +
                        "Very large values cause visible segment overlap. " +
                        "Recommended range: 0.02–0.08."));

                EditorGUILayout.PropertyField(chainLinkMass,
                    new GUIContent("Chain Link Mass",
                        "Mass of each chain-link Rigidbody2D. " +
                        "Keep ~10–20x lighter than Point Mass so links don't overpower ring dynamics. " +
                        "Typical range: 0.01–0.1."));

                EditorGUILayout.PropertyField(chainLinkLinearDamping,
                    new GUIContent("Chain Link Damping",
                        "Linear drag applied to each chain-link Rigidbody2D, independently of ring point damping. " +
                        "Higher values make the skin layer resist fast movement and damp surface oscillation " +
                        "while the interior ring points can still move freely — simulating the high-friction " +
                        "outer skin layer of flesh over a softer interior. " +
                        "0 = no extra skin drag. Recommended for flesh jiggle: 2–5."));

                EditorGUILayout.PropertyField(chainLinkMaterial,
                    new GUIContent("Chain Link Material",
                        "Physics Material 2D applied to all chain link colliders. " +
                        "Controls surface friction (how things slide along the body) and bounciness. " +
                        "Leave empty for Unity default (frictionless, no bounce)."));
                EditorGUI.indentLevel--;
                EditorGUILayout.HelpBox(
                    "Chain links are rebuilt on Setup. Use 'Apply Settings' at runtime to push mass/material changes; " +
                    "use Re-Setup to rebuild geometry.",
                    MessageType.Info);
            }
        });

        // ── Pressure ──────────────────────────────────────────────────────────
        foldPressure = DrawSection("Pressure", foldPressure, 2, () =>
        {
            EditorGUILayout.PropertyField(enablePressure,
                new GUIContent("Enable Pressure",
                    "Simulates internal gas pressure — pushes ring points outward when the enclosed area shrinks. " +
                    "Gives a balloon or blob feel, resisting squashing and partially rebounding. " +
                    "No effect if the ring collapses completely (area = 0)."));

            if (enablePressure.boolValue)
            {
                EditorGUILayout.PropertyField(pressureStrength,
                    new GUIContent("Pressure Strength",
                        "Magnitude of the outward force when current area < rest area. " +
                        "Higher → resists squashing more aggressively (stiff balloon). " +
                        "Lower → allows more compression before pushing back (soft pillow). " +
                        "Recommended range: 2–20. Very high values can cause explosive instability."));

                EditorGUILayout.PropertyField(pressureDamping,
                    new GUIContent("Pressure Damping",
                        "Fraction of pressure force subtracted as a stabilising damper per edge. " +
                        "Increase if the body vibrates or pulsates under pressure. " +
                        "Recommended range: 0.02–0.15."));
            }
        });

        // ── Collision ─────────────────────────────────────────────────────────
        // ── Flesh Feel ────────────────────────────────────────────────────────
        foldFleshFeel = DrawSection("Flesh Feel", foldFleshFeel, 2, () =>
        {
            EditorGUILayout.PropertyField(enableStiffnessHardening,
                new GUIContent("Enable Stiffness Hardening",
                    "Applies a nonlinear (hardening) restoring force on top of the normal spring. " +
                    "At small deformations the body behaves normally. Once a spring stretches or " +
                    "compresses beyond the Hardening Threshold, an extra force proportional to " +
                    "excess stretch² is added — making the body much stiffer under heavy deformation. " +
                    "This is the defining physical property of biological tissue: soft when gently " +
                    "pressed, firm and resistant when deformed heavily. Has no effect when disabled."));

            if (enableStiffnessHardening.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(stiffnessHardening,
                    new GUIContent("Stiffness Hardening",
                        "Strength of the extra nonlinear force added once the spring exceeds the threshold. " +
                        "Force = stiffnessHardening × excessStretch². " +
                        "0 = no hardening. Recommended for flesh jiggle: 1.5–4. " +
                        "Very high values (> 8) can cause instability under fast impacts."));

                EditorGUILayout.PropertyField(hardeningThreshold,
                    new GUIContent("Hardening Threshold",
                        "Fractional spring deviation (relative to rest distance) before hardening activates. " +
                        "0.1 = hardening starts once the spring is 10% away from rest length. " +
                        "Lower → hardening engages sooner (firmer overall). " +
                        "Higher → softness is maintained over a wider deformation range. " +
                        "Recommended for flesh: 0.05–0.15."));
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.Space(4);

            EditorGUILayout.PropertyField(enableViscousDamping,
                new GUIContent("Enable Viscous Damping",
                    "Applies velocity-squared drag to every ring point each physics step. " +
                    "Unlike the linear Rigidbody2D damping, viscous drag scales with speed — " +
                    "it barely affects slow wobble but strongly kills fast oscillation. " +
                    "This produces the 'thud and stop' quality of flesh, as opposed to the " +
                    "endless ringing oscillation of jelly. Has no effect when disabled."));

            if (enableViscousDamping.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.PropertyField(viscousDamping,
                    new GUIContent("Viscous Damping",
                        "Strength of the velocity-squared drag force. Force = -velocity × viscousDamping × speed. " +
                        "0 = no viscous drag. Recommended for flesh jiggle: 1–3. " +
                        "Values above 6 will make the body feel stuck and sluggish."));
                EditorGUI.indentLevel--;
            }

            EditorGUILayout.HelpBox(
                "Recommended flesh preset: Stiffness Hardening ON (2, threshold 0.08) · " +
                "Viscous Damping ON (1.5) · Chain Link Damping 3 · Frequency 7 · Damping Ratio 0.7.",
                MessageType.Info);
        });

        foldCollision = DrawSection("Collision", foldCollision, 3, () =>
        {
            EditorGUILayout.PropertyField(surfaceMaterial,
                new GUIContent("Surface Material",
                    "Physics Material 2D applied to every ring point CircleCollider2D. " +
                    "High friction → grips surfaces. High bounciness → ricochets on impact. " +
                    "Leave empty for Unity default (no friction, no bounce)."));

            EditorGUI.BeginChangeCheck();
            int newLayer = EditorGUILayout.LayerField(
                new GUIContent("Point Layer",
                    "Physics layer for every ring point GameObject. " +
                    "Use the Physics 2D Layer Collision Matrix to control what the ring collides with. " +
                    "Put ring points on a dedicated layer and disable self-collision in the matrix " +
                    "instead of relying solely on Ignore Internal Collisions."),
                pointLayer.intValue);
            if (EditorGUI.EndChangeCheck())
                pointLayer.intValue = newLayer;

            EditorGUI.BeginChangeCheck();
            string newRingTag = EditorGUILayout.TagField(
                new GUIContent("Ring Point Tag",
                    "Gameplay tag assigned to every ring point GameObject on Setup. " +
                    "Useful for detecting soft body hits via tag comparison in collision callbacks. " +
                    "Tag must already exist in Edit → Project Settings → Tags & Layers."),
                ringPointTag.stringValue);
            if (EditorGUI.EndChangeCheck())
                ringPointTag.stringValue = newRingTag;

            EditorGUILayout.PropertyField(ignoreInternalCollisions,
                new GUIContent("Ignore Internal Collisions",
                    "Prevents ring points colliding with each other and with ancestor colliders. " +
                    "Recommended: keep enabled to avoid jitter from self-collision. " +
                    "Disable only if ring points must interact with a parent collider."));

            EditorGUILayout.Space(4);
            EditorGUILayout.HelpBox(
                "Recommended — Dedicated Soft Body Layer:\n" +
                "Create a physics layer (e.g. 'SoftBody') and assign it to Point Layer above. " +
                "Then open Edit \u2192 Project Settings \u2192 Physics 2D \u2192 Layer Collision Matrix " +
                "and disable the 'SoftBody vs SoftBody' row.\n\n" +
                "This prevents ring points and lattice nodes colliding with each other — " +
                "the most common cause of jitter, buckling, or explosion. " +
                "'Ignore Internal Collisions' handles some of this at runtime, but a proper " +
                "layer matrix entry is more robust and has zero per-frame overhead.",
                MessageType.Info);
        });

        // ── Component Override Settings ───────────────────────────────────────
        foldOverrides = DrawSection("Component Override Settings", foldOverrides, 3, () =>
        {
            EditorGUILayout.PropertyField(useComponentOverrides,
                new GUIContent("Enable Overrides",
                    "Batch-applies the layer masks below to all generated Rigidbody2Ds and Collider2Ds. " +
                    "Applied on Setup and when 'Apply Settings' is clicked at runtime. " +
                    "Useful for fine-grained collision filtering without opening each generated component. " +
                    "Disable to manage each component's layers individually after Setup."));

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Ring Point Rigidbody2D", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(pointGravityScale,
                new GUIContent("Gravity Scale",
                    "Gravity multiplier for every ring point Rigidbody2D. " +
                    "1 = normal gravity. 0 = weightless (floats in place). " +
                    "Negative = floats upward. Applied via 'Apply Settings' at runtime."));
            EditorGUILayout.PropertyField(pointInterpolation,
                new GUIContent("Interpolation",
                    "Physics interpolation mode for every ring point Rigidbody2D. " +
                    "Interpolate gives the smoothest visual result at the cost of one frame of latency. " +
                    "Applied via 'Apply Settings' at runtime."));
            EditorGUILayout.PropertyField(pointCollisionDetection,
                new GUIContent("Collision Detection",
                    "Collision detection mode for every ring point Rigidbody2D.\n\n" +
                    "Discrete (recommended) — cheap; sufficient for all slow-moving or stationary soft bodies.\n" +
                    "Continuous — expensive sweep tests every fixed step; only needed if points risk tunnelling through thin colliders at high speed."));

            if (useComponentOverrides.boolValue)
            {
                EditorGUI.indentLevel++;
                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Include / Exclude Layers", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(rbIncludeLayers,
                    new GUIContent("Include Layers",
                        "Layers this Rigidbody2D will participate in collision detection with."));
                EditorGUILayout.PropertyField(rbExcludeLayers,
                    new GUIContent("Exclude Layers",
                        "Layers this Rigidbody2D will ignore. Add the soft body's own layer here to skip self-collision."));

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Ring Point CircleCollider2D", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(colIncludeLayers,
                    new GUIContent("Include Layers",
                        "Layers the ring point colliders will detect collisions with."));
                EditorGUILayout.PropertyField(colExcludeLayers,
                    new GUIContent("Exclude Layers",
                        "Layers the ring point colliders will skip. Useful for ignoring trigger zones or hidden geometry."));
                EditorGUILayout.PropertyField(colForceSendLayers,
                    new GUIContent("Force Send Layers",
                        "Layers that ring point colliders are allowed to send contact forces TO.\n\n" +
                        "Skeleton shape constraint: exclude the character's layer (e.g. 'Player') so " +
                        "ring points cannot push the character's Rigidbody2D when pressing against " +
                        "an internal skeleton collider. The skeleton continues to push ring points " +
                        "back normally — only the reverse impulse is suppressed.\n\n" +
                        "Collision detection is unaffected: ring points still physically stop at the skeleton."));
                EditorGUILayout.PropertyField(colForceReceiveLayers,
                    new GUIContent("Force Receive Layers",
                        "Layers that are allowed to send contact forces TO ring points. " +
                        "Defaults to Everything. Narrow this only if ring points should ignore " +
                        "pushback from specific layers."));

                if (enableChainLinks.boolValue)
                {
                    EditorGUILayout.Space(4);
                    EditorGUILayout.LabelField("Chain Link CapsuleCollider2D", EditorStyles.boldLabel);
                    EditorGUILayout.PropertyField(chainColIncludeLayers,
                        new GUIContent("Include Layers",
                            "Layers the chain link capsule colliders will detect collisions with."));
                    EditorGUILayout.PropertyField(chainColExcludeLayers,
                        new GUIContent("Exclude Layers",
                            "Layers the chain link capsule colliders will skip. " +
                            "Typically exclude the ring point layer so capsules don't collide with their own ring points."));
                    EditorGUILayout.PropertyField(chainColForceSendLayers,
                        new GUIContent("Force Send Layers",
                            "Layers that chain link colliders are allowed to send contact forces TO. " +
                            "Set identically to the ring point Force Send Layers when using the skeleton approach."));
                    EditorGUILayout.PropertyField(chainColForceReceiveLayers,
                        new GUIContent("Force Receive Layers",
                            "Layers that are allowed to send contact forces to chain links. Defaults to Everything."));

                    EditorGUI.BeginChangeCheck();
                    string newChainTag = EditorGUILayout.TagField(
                        new GUIContent("Chain Link Tag",
                            "Gameplay tag assigned to every chain link GameObject on Setup. " +
                            "Tag must already exist in Edit → Project Settings → Tags & Layers."),
                        chainLinkTag.stringValue);
                    if (EditorGUI.EndChangeCheck())
                        chainLinkTag.stringValue = newChainTag;
                }

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Lattice Point Rigidbody2D", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(latticeRbIncludeLayers,
                    new GUIContent("Include Layers",
                        "Layers each lattice point Rigidbody2D will participate in collision detection with."));
                EditorGUILayout.PropertyField(latticeRbExcludeLayers,
                    new GUIContent("Exclude Layers",
                        "Layers each lattice point Rigidbody2D will ignore. " +
                        "Add the SoftBody layer here to prevent lattice points colliding with ring points."));

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Lattice Point CircleCollider2D", EditorStyles.boldLabel);
                EditorGUILayout.PropertyField(latticeColIncludeLayers,
                    new GUIContent("Include Layers",
                        "Layers the lattice point colliders will detect collisions with."));
                EditorGUILayout.PropertyField(latticeColExcludeLayers,
                    new GUIContent("Exclude Layers",
                        "Layers the lattice point colliders will skip. " +
                        "Typically mirrors the ring point Exclude Layers — add SoftBody to avoid internal collisions."));
                EditorGUILayout.PropertyField(latticeColForceSendLayers,
                    new GUIContent("Force Send Layers",
                        "Layers that lattice point colliders are allowed to send contact forces TO."));
                EditorGUILayout.PropertyField(latticeColForceReceiveLayers,
                    new GUIContent("Force Receive Layers",
                        "Layers that are allowed to send contact forces TO lattice points. Defaults to Everything."));

                EditorGUILayout.Space(4);
                EditorGUILayout.LabelField("Tags", EditorStyles.boldLabel);
                EditorGUI.BeginChangeCheck();
                string newLatticeTag = EditorGUILayout.TagField(
                    new GUIContent("Lattice Point Tag",
                        "Gameplay tag assigned to every interior lattice point GameObject on Setup. " +
                        "Useful for distinguishing lattice hits from ring point hits in collision callbacks. " +
                        "Tag must already exist in Edit → Project Settings → Tags & Layers."),
                    latticePointTag.stringValue);
                if (EditorGUI.EndChangeCheck())
                    latticePointTag.stringValue = newLatticeTag;

                EditorGUI.indentLevel--;
                EditorGUILayout.HelpBox(
                    "These overrides are applied on Setup and when 'Apply Settings' is clicked at runtime.",
                    MessageType.Info);
            }
        });

        // ── Outline ───────────────────────────────────────────────────────────
        bool refreshOutlinePreview = false;
        foldOutline = DrawSection("LineRenderer Outline", foldOutline, 2, () =>
        {
            EditorGUI.BeginChangeCheck();
            EditorGUILayout.PropertyField(enableOutline,
                new GUIContent("Enable Outline",
                    "Draws the sprite's physics contour when Use Sprite Silhouette is enabled, or a circular rest outline otherwise. " +
                    "The outline follows the deforming ring. Update cost is proportional to Point Count × Subdivisions."));

            if (enableOutline.boolValue)
            {
                EditorGUILayout.PropertyField(outlineRenderer,
                    new GUIContent("Line Renderer",
                        "The LineRenderer used to draw the outline. Leave empty to auto-create one on Setup. " +
                        "Assign an existing renderer to reuse its material and width curve."));

                EditorGUILayout.PropertyField(outlineSubdivisions,
                    new GUIContent("Subdivisions",
                        "Samples per pair of ring points. Higher values follow more of the source contour without adding physics points. " +
                        "A coarse source physics shape can still have visible corners."));

                EditorGUILayout.PropertyField(catmullRomTension,
                    new GUIContent("Catmull-Rom Tension",
                        "Controls how neighboring ring points influence the outline during deformation. " +
                        "Higher values reduce tangent influence without changing the rest contour."));
            }

            refreshOutlinePreview |= EditorGUI.EndChangeCheck();
            if (!Application.isPlaying && enableOutline.boolValue && ssb.IsSetup &&
                outlineRenderer.objectReferenceValue != null && GUILayout.Button("Refresh Outline Preview"))
            {
                refreshOutlinePreview = true;
            }
        });

        // ── Physics Anchor ────────────────────────────────────────────────────
        foldAnchor = DrawSection("Physics Anchor", foldAnchor, 5, () =>
        {
            EditorGUILayout.PropertyField(useKinematicAnchor,
                new GUIContent("Use Kinematic Anchor",
                    "Sets the parent Rigidbody2D to Kinematic — unaffected by gravity and physics forces. " +
                    "Enable for stationary objects: bushes, decorations, UI elements. " +
                    "Disable if the soft body should travel under physics (rolling slime, falling blob)."));

            if (!useKinematicAnchor.boolValue)
            {
                EditorGUILayout.PropertyField(freezeAnchorRotation,
                    new GUIContent("Freeze Anchor Rotation",
                        "Prevents the parent Rigidbody2D from rotating. " +
                        "Enable to keep the body upright (characters, NPCs). " +
                        "Disable for full tumbling physics (rolling blob, bouncing object)."));

                EditorGUILayout.HelpBox(
                    "The anchor Rigidbody2D has no collider — it will fall under gravity. " +
                    "Enable 'Use Kinematic Anchor' for decorations or props that should not move.",
                    MessageType.Warning);
            }
        });

        // ── Bone Tracking ─────────────────────────────────────────────────────
        foldBoneTracking = DrawSection("Bone Tracking (SpriteSkin)", foldBoneTracking, 2, () =>
        {
            EditorGUILayout.HelpBox(
                "Drives every ring and lattice rest anchor using the SpriteSkin bone transforms.\n\n" +
                "Layer 1 — Parenting: each rest anchor is grouped under a named container that is " +
                "a child of its nearest bone, so it translates and rotates with the bone for free.\n\n" +
                "Layer 2 — SpriteSkin Vertex Sampling: every FixedUpdate the SpriteSkin's full " +
                "linear blend skinning output is read and MovePosition() is called on each anchor — " +
                "giving accurate multi-bone blending at joint boundaries (shoulder, hip, etc.) on " +
                "top of the parenting layer.\n\n" +
                "Requires: Use Rest Position Springs ON.",
                MessageType.Info);

            EditorGUILayout.PropertyField(useBoneTracking,
                new GUIContent("Use Bone Tracking",
                    "When ON, each rest anchor is reparented under its nearest bone container so it " +
                    "follows bone translation and rotation automatically."));

            if (useBoneTracking.boolValue)
            {
                EditorGUILayout.PropertyField(boneTrackingSpriteSkin,
                    new GUIContent("SpriteSkin",
                        "The SpriteSkin component whose bone transforms drive the rest anchors. " +
                        "Leave empty to auto-find on this GameObject."));

                EditorGUI.indentLevel++;

                EditorGUILayout.PropertyField(useSpriteSkinVertexSampling,
                    new GUIContent("Use SpriteSkin Vertex Sampling",
                        "When ON, SpriteSkin is kept enabled with Force CPU Deformation. Each FixedUpdate " +
                        "the deformed vertex positions are read and MovePosition() is called on every rest " +
                        "anchor so it tracks the exact skinned position — including multi-bone blending " +
                        "at joint boundaries.\n\n" +
                        "The SpriteRenderer is automatically hidden at Setup; the soft body's child " +
                        "MeshRenderer is the visible output.\n\n" +
                        "Requires Render Mode: Mesh Deformation."));

                if (useSpriteSkinVertexSampling.boolValue)
                {
                    EditorGUILayout.PropertyField(boneTrackingStrength,
                        new GUIContent("Tracking Strength",
                            "How strongly the skinned vertex position is applied each FixedUpdate.\n\n" +
                            "1.0 = anchor snaps exactly to the SpriteSkin output (tight tracking).\n" +
                            "< 1.0 = anchor lags behind the skin — secondary physics dynamics.\n" +
                            "Recommended: 1.0 for limbs, 0.5–0.8 for fleshy parts."));

                    EditorGUILayout.HelpBox(
                        "At Setup, SpriteSkin stays enabled (Force CPU Deformation ON) and " +
                        "the SpriteRenderer is hidden. Re-setup required after changing these settings.",
                        MessageType.None);
                }
                else
                {
                    EditorGUILayout.HelpBox(
                        "Vertex Sampling OFF: SpriteSkin is disabled at Setup to prevent mesh write " +
                        "conflicts. Anchors follow bones via transform parenting only.",
                        MessageType.None);
                }

                EditorGUI.indentLevel--;

                EditorGUILayout.HelpBox(
                    "Setup Requirements:\n" +
                    "• Use Rest Position Springs must be ON\n" +
                    "• SpriteSkin must have bones assigned\n" +
                    "• For lattice tracking: Use Lattice Rest Springs must also be ON\n" +
                    "• For vertex sampling: Render Mode must be Mesh Deformation",
                    MessageType.None);
            }
        });

        // ── Scene & Setup ─────────────────────────────────────────────────────
        foldRuntime = DrawSection("Scene & Setup", foldRuntime, 5, () =>
        {
            EditorGUILayout.PropertyField(autoSetupOnStart,
                new GUIContent("Auto Setup On Start",
                    "Automatically calls Setup() when the scene starts. " +
                    "Disable to delay Setup — e.g. wait until a sprite is assigned at runtime — " +
                    "then call ssb.Setup() manually from another script."));

            EditorGUILayout.Space(4);
            EditorGUILayout.LabelField("Scene View Overlays", EditorStyles.boldLabel);

            EditorGUILayout.PropertyField(showGizmos,
                new GUIContent("Show Gizmos",
                    "Draws ring point positions and spring connections in the Scene view. " +
                    "Works in both Edit Mode and Play Mode — no runtime overhead. " +
                    "Useful for tuning Point Count and Body Radius without entering Play Mode."));

            EditorGUILayout.PropertyField(showInfluenceMap,
                new GUIContent("Show Influence Map",
                    "Overlays each mesh triangle with a colour representing the physics handle " +
                    "(outer ring or interior lattice point) that dominates its deformation.\n\n" +
                    "Works in both Edit Mode and Play Mode — no runtime overhead. " +
                    "Use this while painting the Partial Lattice freeze mask to see exactly " +
                    "which body region each handle drives.\n\n" +
                    "Only visible after Setup."));
        });

        serializedObject.ApplyModifiedProperties();
        if (refreshOutlinePreview && !Application.isPlaying && enableOutline.boolValue && ssb.IsSetup &&
            outlineRenderer.objectReferenceValue is LineRenderer previewRenderer)
        {
            Undo.RecordObject(previewRenderer, "Refresh Soft Body Outline");
            ssb.RefreshOutline();
            PrefabUtility.RecordPrefabInstancePropertyModifications(previewRenderer);
            SceneView.RepaintAll();
        }

        // ── Bottom Action Buttons (Runtime) ───────────────────────────────────
        EditorGUILayout.Space(6);

        bool inPlayMode = Application.isPlaying;

        EditorGUI.BeginDisabledGroup(!inPlayMode || !ssb.IsSetup);
        if (GUILayout.Button(new GUIContent(
                "Apply Settings (Runtime)",
                "Pushes current inspector values (springs, mass, materials, overrides, etc.) " +
                "to the live physics network without rebuilding the soft body. " +
                "Point Count changes require Re-Setup — this button cannot add or remove ring points."),
            GUILayout.Height(24)))
        {
            ssb.ApplySettings();
        }

        EditorGUILayout.Space(2);

        if (GUILayout.Button(new GUIContent(
                "Recover Shape",
                "Teleports all ring points back to their original spawn positions and zeroes " +
                "their velocities. Use this to recover from a collapsed or permanently deformed " +
                "state without tearing down and rebuilding the soft body."),
            GUILayout.Height(24)))
        {
            ssb.RecoverShape();
        }
        EditorGUI.EndDisabledGroup();

        if (!inPlayMode)
            EditorGUILayout.HelpBox("Enter Play Mode to use Apply Settings and Recover Shape.", MessageType.Info);
    }

    // ─── Lattice Paint Tool State ─────────────────────────────────────────────

    /// <summary>Whether the Scene-view lattice paint mode is currently active.</summary>
    private bool _paintModeActive = false;

    /// <summary>
    /// When true the brush freezes nodes; when false it thaws them.
    /// </summary>
    private bool _paintFreezing = true;

    // ─── Ring Paint Tool State ────────────────────────────────────────────────

    /// <summary>Whether the Scene-view ring (outline) paint mode is currently active.</summary>
    private bool _ringPaintModeActive = false;

    /// <summary>When true the ring brush freezes points; when false it thaws them.</summary>
    private bool _ringPaintFreezing = true;

    /// <summary>World-space radius for the paint brush hit-test (in scene units).</summary>
    private const float PaintBrushRadius = 0.15f;

    // ─── Scene GUI ────────────────────────────────────────────────────────────

    private void OnSceneGUI()
    {
        var ssb = (SpriteSoftBody2D)target;
        if (ssb == null) return;

        // ── Influence map overlay ─────────────────────────────────────────────
        if (showInfluenceMap != null && showInfluenceMap.boolValue && ssb.IsSetup && Event.current.type == EventType.Repaint)
            DrawInfluenceMapOverlay(ssb);

        float handleSize = HandleUtility.GetHandleSize(ssb.transform.position) * 0.08f;

        // ── Ring paint tool ───────────────────────────────────────────────────
        if (usePartialSoftBody.boolValue && useRestPositionSprings.boolValue)
        {
            if (ssb.GetRingPreviewPositions(out Vector2[] ringPositions, out bool[] ringFrozen))
            {
                int rn = ringPositions.Length;
                for (int i = 0; i < rn; i++)
                {
                    Vector3 wp = new Vector3(ringPositions[i].x, ringPositions[i].y, ssb.transform.position.z);
                    Handles.color = ringFrozen[i]
                        ? new Color(1f, 1f, 1f, 0.9f)       // white = frozen
                        : new Color(0f, 0.9f, 1f, 0.9f);    // cyan  = soft
                    Handles.DrawSolidDisc(wp, Vector3.forward, handleSize);
                    Handles.color = new Color(0f, 0f, 0f, 0.35f);
                    Handles.DrawWireDisc(wp, Vector3.forward, handleSize);
                }

                if (_ringPaintModeActive)
                    PaintPoints(ssb, ringPositions, ringFrozen, _ringPaintFreezing,
                                isPaintingRing: true, handleSize);
            }
        }

        // ── Lattice paint tool ────────────────────────────────────────────────
        if (enableInteriorLattice.boolValue && usePartialLattice.boolValue)
        {
            if (ssb.GetLatticePreviewPositions(out Vector2[] positions, out bool[] frozen))
            {
                int n = positions.Length;
                for (int i = 0; i < n; i++)
                {
                    Vector3 wp = new Vector3(positions[i].x, positions[i].y, ssb.transform.position.z);
                    Handles.color = frozen[i]
                        ? new Color(1f, 0.25f, 0.25f, 0.85f)  // red   = frozen
                        : new Color(0.25f, 1f, 0.4f,  0.85f); // green = dynamic
                    Handles.DrawSolidDisc(wp, Vector3.forward, handleSize);
                    Handles.color = new Color(1f, 1f, 1f, 0.4f);
                    Handles.DrawWireDisc(wp, Vector3.forward, handleSize);
                }

                if (_paintModeActive)
                    PaintPoints(ssb, positions, frozen, _paintFreezing,
                                isPaintingRing: false, handleSize);
            }
        }

        // Keep scene view hot while either paint mode is on.
        if (_paintModeActive || _ringPaintModeActive)
            HandleUtility.AddDefaultControl(GUIUtility.GetControlID(FocusType.Passive));
    }

    /// <summary>
    /// Fills each mesh triangle with a colour that identifies the nearest physics handle
    /// (outer ring or interior lattice point), mirroring Unity's Skinning Editor weight view.
    /// Drawn via Handles in OnSceneGUI so it renders correctly in the URP Scene view.
    /// </summary>
    private void DrawInfluenceMapOverlay(SpriteSoftBody2D ssb)
    {
        // ── Resolve mesh ──────────────────────────────────────────────────────
        // MeshFilter lives on the "SoftBody_Mesh" child — its local space is
        // offset by _outlineCentroid, so we MUST use mf.transform for all
        // vertex transforms, not ssb.transform.
        var mf   = ssb.GetComponentInChildren<MeshFilter>();
        Mesh mesh = mf != null ? mf.sharedMesh : null;
        if (mesh == null) return;

        Vector3[] verts = mesh.vertices;
        int[]     tris  = mesh.triangles;
        if (verts == null || tris == null || verts.Length == 0 || tris.Length < 3) return;

        // ── Collect handle world positions + frozen state ─────────────────────
        // Re-use the same public API the paint tools use so we stay in sync.
        var handlePositions = new System.Collections.Generic.List<Vector3>();
        var handleFrozen    = new System.Collections.Generic.List<bool>();

        if (ssb.GetRingPreviewPositions(out Vector2[] ringPos, out bool[] ringFrozen))
        {
            for (int i = 0; i < ringPos.Length; i++)
            {
                handlePositions.Add(new Vector3(ringPos[i].x, ringPos[i].y, 0f));
                handleFrozen.Add(ringFrozen != null && ringFrozen[i]);
            }
        }

        if (enableInteriorLattice.boolValue &&
            ssb.GetLatticePreviewPositions(out Vector2[] latPos, out bool[] latFrozen))
        {
            for (int i = 0; i < latPos.Length; i++)
            {
                handlePositions.Add(new Vector3(latPos[i].x, latPos[i].y, 0f));
                handleFrozen.Add(latFrozen != null && latFrozen[i]);
            }
        }

        int totalHandles = handlePositions.Count;
        if (totalHandles == 0) return;

        // ── Assign colours: warm hues for frozen, cool hues for dynamic ───────
        // Frozen  → red / orange / yellow  (HSV hue 0.00 – 0.12)
        // Dynamic → cyan / blue / violet   (HSV hue 0.50 – 0.75)
        int frozenCount = 0, dynamicCount = 0;
        for (int h = 0; h < totalHandles; h++)
            if (handleFrozen[h]) frozenCount++; else dynamicCount++;

        var handleColors = new Color[totalHandles];
        int fi = 0, di = 0;
        for (int h = 0; h < totalHandles; h++)
        {
            if (handleFrozen[h])
            {
                float t = frozenCount > 1 ? (float)fi / (frozenCount - 1) : 0f;
                handleColors[h] = Color.HSVToRGB(Mathf.Lerp(0.00f, 0.12f, t), 0.90f, 1.0f);
                fi++;
            }
            else
            {
                float t = dynamicCount > 1 ? (float)di / (dynamicCount - 1) : 0f;
                handleColors[h] = Color.HSVToRGB(Mathf.Lerp(0.50f, 0.75f, t), 0.85f, 1.0f);
                di++;
            }
        }

        // ── Per-vertex: find nearest handle ───────────────────────────────────
        // Transform from the MeshFilter child's local space — this is the fix for
        // the position offset caused by the SoftBody_Mesh child's localPosition.
        var vertHandle = new int[verts.Length];
        for (int v = 0; v < verts.Length; v++)
        {
            Vector3 wp  = mf.transform.TransformPoint(verts[v]);
            int   best  = 0;
            float bestSq = float.MaxValue;
            for (int h = 0; h < totalHandles; h++)
            {
                float sq = (wp - handlePositions[h]).sqrMagnitude;
                if (sq < bestSq) { bestSq = sq; best = h; }
            }
            vertHandle[v] = best;
        }

        // ── Draw one filled triangle per mesh face ────────────────────────────
        float spriteZ = mf.transform.position.z - 0.01f;

        for (int i = 0; i < tris.Length; i += 3)
        {
            int i0 = tris[i], i1 = tris[i + 1], i2 = tris[i + 2];
            int h0 = vertHandle[i0], h1 = vertHandle[i1], h2 = vertHandle[i2];

            // Majority vote: 2-of-3 wins.
            int dominant = h0;
            if (h1 == h0 || h1 == h2) dominant = h1;
            if (h0 == h2)             dominant = h0;

            Color c = handleColors[dominant];
            c.a = 0.45f;
            Handles.color = c;

            Vector3 p0 = mf.transform.TransformPoint(verts[i0]); p0.z = spriteZ;
            Vector3 p1 = mf.transform.TransformPoint(verts[i1]); p1.z = spriteZ;
            Vector3 p2 = mf.transform.TransformPoint(verts[i2]); p2.z = spriteZ;

            Handles.DrawAAConvexPolygon(p0, p1, p2);
        }
    }

    /// <summary>
    /// Shared hit-test + write-back for both ring and lattice paint tools.
    /// </summary>
    private void PaintPoints(SpriteSoftBody2D ssb, Vector2[] positions, bool[] currentFrozen,
                             bool paintingFrozen, bool isPaintingRing, float handleSize)
    {
        Event e = Event.current;
        if ((e.type == EventType.MouseDown || e.type == EventType.MouseDrag) && e.button == 0 && !e.alt)
        {
            Ray    ray        = HandleUtility.GUIPointToWorldRay(e.mousePosition);
            Vector2 mouseWorld = ray.origin;
            float   brushR    = PaintBrushRadius * HandleUtility.GetHandleSize(ssb.transform.position) * 1.5f;

            bool[] mask       = new bool[currentFrozen.Length];
            System.Array.Copy(currentFrozen, mask, currentFrozen.Length);
            bool anyChanged   = false;

            for (int i = 0; i < positions.Length; i++)
            {
                if (Vector2.Distance(mouseWorld, positions[i]) <= brushR && mask[i] != paintingFrozen)
                {
                    mask[i]    = paintingFrozen;
                    anyChanged = true;
                }
            }

            if (anyChanged)
            {
                Undo.RecordObject(ssb, isPaintingRing ? "Paint Ring Freeze Mask" : "Paint Lattice Freeze Mask");
                if (isPaintingRing) ssb.SetPartialPaintMask(mask);
                else                ssb.SetLatticePaintMask(mask);
                Repaint();
            }
            e.Use();
        }
    }

    // ─── Helpers ──────────────────────────────────────────────────────────────

    /// <summary>
    /// Returns true when <paramref name="ssb"/> has a serialized paint mask whose
    /// length is greater than zero. Does not validate against live lattice point count.
    /// </summary>
    private static bool HasValidPaintMask(SpriteSoftBody2D ssb)
    {
        // We can't access private `latticePaintMask` directly; ask via GetLatticePreviewPositions
        // and check whether any mask entry is true (means it's been authored).
        if (!ssb.GetLatticePreviewPositions(out _, out bool[] frozen)) return false;
        if (frozen == null || frozen.Length == 0) return false;
        // A mask is considered "active" if the serialized field is non-null and
        // has matching length — GetLatticePreviewPositions already reflects that.
        // We detect this indirectly: if any node is frozen via the mask it came from there.
        // The cleanest signal is to check the serialized property directly.
        using var so = new UnityEditor.SerializedObject(ssb);
        var prop = so.FindProperty("latticePaintMask");
        return prop != null && prop.isArray && prop.arraySize == frozen.Length;
    }

    /// <summary>
    /// Returns true when <paramref name="ssb"/> has a serialized ring paint mask
    /// whose length matches the component's point count.
    /// </summary>
    private static bool HasValidRingPaintMask(SpriteSoftBody2D ssb)
    {
        using var so = new UnityEditor.SerializedObject(ssb);
        var prop      = so.FindProperty("partialPaintMask");
        if (prop == null || !prop.isArray || prop.arraySize == 0) return false;
        var pcProp = so.FindProperty("pointCount");
        if (pcProp == null) return prop.arraySize > 0;
        return prop.arraySize == pcProp.intValue;
    }

    /// <summary>
    /// Renders the tab navigation bar. Updates <c>_activeTab</c> on click.
    /// Packs tabs greedily into as many rows as needed based on the current
    /// Inspector width — no hard row cap. Each row is a separate
    /// <c>BeginHorizontal</c> block so GUILayout stretches buttons to fill it.
    /// Colors are defined in <c>TabColors</c>; icons in <c>SsbIcons</c>.
    /// </summary>
    private void DrawTabBar()
    {
        EnsureTabContents();
        EditorGUILayout.Space(4);

        // currentViewWidth includes the scroll bar; subtract margins + scroll bar.
        float available = Mathf.Max(60f, EditorGUIUtility.currentViewWidth - 30f);

        // Recalculate width estimates only when the inspector width changes —
        // not on every repaint — using the actual tab button style for accuracy.
        if (_cachedTabWidths == null || !Mathf.Approximately(_cachedViewWidth, available))
        {
            _cachedViewWidth = available;
            _cachedTabWidths = new float[TabLabels.Length];
            GUIStyle sty = GetTabButtonStyle();
            for (int i = 0; i < TabLabels.Length; i++)
                _cachedTabWidths[i] = Mathf.Max(50f, sty.CalcSize(_tabContents[i]).x);
        }

        // Greedy row packing — unlimited rows, zero allocations per repaint.
        Color prevBg = GUI.backgroundColor;
        int   idx    = 0;
        while (idx < TabLabels.Length)
        {
            float rowUsed = 0f;
            int   count   = 0;
            while (idx + count < TabLabels.Length)
            {
                float w = _cachedTabWidths[idx + count];
                if (rowUsed + w > available && count > 0) break;
                rowUsed += w;
                count++;
            }
            if (count == 0) count = 1;

            EditorGUILayout.BeginHorizontal();
            for (int j = idx; j < idx + count; j++)
            {
                GUI.backgroundColor = j == _activeTab ? TabColorsActive[j] : TabColors[j];
                if (GUILayout.Button(_tabContents[j], GetTabButtonStyle(), GUILayout.Height(28)))
                {
                    _activeTab = j;
                    Repaint(); // flush immediately so colour changes without waiting for the next event
                }
            }
            GUI.backgroundColor = prevBg;
            EditorGUILayout.EndHorizontal();

            idx += count;
        }

        // Accent underline strip in the active tab's neon color.
        Rect lineRect = EditorGUILayout.GetControlRect(false, 2f);
        EditorGUI.DrawRect(lineRect, TabColorsActive[_activeTab]);
        EditorGUILayout.Space(2);
    }

    /// <summary>
    /// Tab-aware section header. Only draws content when <paramref name="tab"/>
    /// matches <c>_activeTab</c>. Use the three-argument overload for nested
    /// sections that are already guarded by an outer tab-aware call.
    /// </summary>
    private bool DrawSection(string title, bool foldout, int tab, System.Action drawContent)
    {
        if (_activeTab != tab) return foldout;
        return DrawSection(title, foldout, drawContent);
    }

    private bool DrawSection(string title, bool foldout, System.Action drawContent)
    {
        EditorGUILayout.Space(2);
        Rect headerRect = EditorGUILayout.GetControlRect(false, 20f);

        // Header tinted with the active tab's neon accent color (dark, semi-transparent).
        Color accent = TabColorsActive[_activeTab];
        EditorGUI.DrawRect(headerRect, new Color(accent.r * 0.28f, accent.g * 0.28f, accent.b * 0.28f, 0.58f));

        // Draw section icon (custom PNG or built-in Unity icon fallback).
        Texture2D sectionIcon = SsbIcons.GetSectionIcon(title);
        Rect foldRect = headerRect;
        if (sectionIcon != null)
        {
            float iconSize = headerRect.height - 4f;
            GUI.DrawTexture(
                new Rect(headerRect.x + 2f, headerRect.y + 2f, iconSize, iconSize),
                sectionIcon, ScaleMode.ScaleToFit, true);
            foldRect = new Rect(headerRect.x + iconSize + 4f, headerRect.y,
                                headerRect.width - iconSize - 4f, headerRect.height);
        }

        foldout = EditorGUI.Foldout(foldRect, foldout, "  " + title, true, EditorStyles.boldLabel);
        if (foldout)
        {
            EditorGUI.indentLevel++;
            try { drawContent(); }
            catch (System.Exception e) { EditorGUILayout.HelpBox($"Inspector draw error: {e.Message}", MessageType.Error); }
            EditorGUI.indentLevel--;
        }
        return foldout;
    }

    /// <summary>
    /// Safe wrapper around EditorGUILayout.PropertyField — silently skips null properties
    /// so a missing serialized field never crashes the Inspector.
    /// </summary>
    private static void SafePropertyField(SerializedProperty prop, GUIContent label, params GUILayoutOption[] options)
    {
        if (prop == null) return;
        EditorGUILayout.PropertyField(prop, label, options);
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// SoftBody Prefab Cleanup Tools
// ─────────────────────────────────────────────────────────────────────────────
// Provides a menu item to strip missing-script components from all prefabs in
// the project. Use this if SoftBodyVisibilityProxy was previously baked into a
// prefab (e.g. before the proxy was moved to its own file) and shows as a
// "Missing Script" on SoftBody_Mesh.
// ─────────────────────────────────────────────────────────────────────────────

internal static class SoftBodyPrefabCleanupTools
{
    private const string MenuPath = "Tools/SpriteSoftBody2D/Remove Missing Scripts from All Prefabs";

    /// <summary>
    /// Scans every .prefab in the project and removes any MonoBehaviour components
    /// whose script reference is missing (null). Saves all modified prefabs.
    /// Run this once after updating the package to fix previously-corrupted prefabs.
    /// </summary>
    [MenuItem(MenuPath)]
    private static void RemoveMissingScriptsFromAllPrefabs()
    {
        string[] guids = AssetDatabase.FindAssets("t:Prefab");
        int fixedPrefabs = 0;
        int fixedComponents = 0;

        AssetDatabase.StartAssetEditing();
        try
        {
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (prefab == null) continue;

                int removed = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(prefab);
                if (removed > 0)
                {
                    // Walk children too.
                    foreach (Transform child in prefab.GetComponentsInChildren<Transform>(includeInactive: true))
                    {
                        int childRemoved = GameObjectUtility.RemoveMonoBehavioursWithMissingScript(child.gameObject);
                        removed += childRemoved;
                    }

                    EditorUtility.SetDirty(prefab);
                    fixedComponents += removed;
                    fixedPrefabs++;
                    Debug.Log($"[SoftBodyCleanup] Removed {removed} missing script(s) from '{path}'");
                }
            }
        }
        finally
        {
            AssetDatabase.StopAssetEditing();
            AssetDatabase.SaveAssets();
        }

        string msg = fixedPrefabs == 0
            ? "No prefabs with missing scripts found."
            : $"Done. Removed {fixedComponents} missing script(s) from {fixedPrefabs} prefab(s). Check the Console for details.";

        EditorUtility.DisplayDialog("SoftBody Prefab Cleanup", msg, "OK");
        Debug.Log($"[SoftBodyCleanup] {msg}");
    }
}

// ─────────────────────────────────────────────────────────────────────────────
// SoftBodyMeshCacheSettings — project-wide global mesh cache folder
// ─────────────────────────────────────────────────────────────────────────────
// Stores the global default mesh cache folder in EditorPrefs so it persists
// across sessions without being serialized into any scene or prefab.
// Access via Tools > SpriteSoftBody2D > Mesh Cache Settings, or directly
// through the Mesh Cache section in any SpriteSoftBody2D Inspector.
// ─────────────────────────────────────────────────────────────────────────────

internal static class SoftBodyMeshCacheSettings
{
    private const string PrefKey     = "SpriteSoftBody2D_GlobalMeshCacheFolder";
    private const string DefaultPath = "Assets/Convert_SpriteToSoftBody2D/MeshCache";

    /// <summary>
    /// Project-wide default mesh cache folder (project-relative path).
    /// Components with an empty per-component override use this value.
    /// Stored in EditorPrefs — machine-local, not committed to version control.
    /// </summary>
    public static string GlobalFolder
    {
        get => EditorPrefs.GetString(PrefKey, DefaultPath);
        set => EditorPrefs.SetString(PrefKey, string.IsNullOrWhiteSpace(value) ? DefaultPath : value.TrimEnd('/', '\\'));
    }

    /// <summary>
    /// Creates the given project-relative folder path, building all missing parent
    /// directories step by step so AssetDatabase tracks every level correctly.
    /// </summary>
    public static void CreateFolder(string projectRelativePath)
    {
        if (string.IsNullOrWhiteSpace(projectRelativePath)) return;
        string[] parts   = projectRelativePath.TrimEnd('/', '\\').Split('/');
        string   running = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = running + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(running, parts[i]);
            running = next;
        }
        AssetDatabase.Refresh();
        Debug.Log($"[SpriteSoftBody2D] Mesh cache folder created: {projectRelativePath}");
    }

    // ── Tools menu window ─────────────────────────────────────────────────────

    [MenuItem("Tools/SpriteSoftBody2D/Mesh Cache Settings")]
    private static void OpenSettingsWindow()
    {
        MeshCacheSettingsWindow.ShowWindow();
    }
}

/// <summary>
/// Lightweight EditorWindow for managing the project-wide mesh cache folder
/// without needing a SpriteSoftBody2D component selected.
/// Open via Tools > SpriteSoftBody2D > Mesh Cache Settings.
/// </summary>
internal class MeshCacheSettingsWindow : EditorWindow
{
    public static void ShowWindow()
    {
        var win = GetWindow<MeshCacheSettingsWindow>(utility: true, title: "Mesh Cache Settings");
        win.minSize = new Vector2(440, 180);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("SpriteSoftBody2D — Global Mesh Cache Folder", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        EditorGUILayout.HelpBox(
            "This folder is used by every SpriteSoftBody2D component whose 'Override Cache Folder' field is empty.\n" +
            "Change it once here to redirect the whole project. The path is stored in EditorPrefs (machine-local).",
            MessageType.None);

        EditorGUILayout.Space(6);

        string current = SoftBodyMeshCacheSettings.GlobalFolder;

        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        string edited = EditorGUILayout.TextField("Global Cache Folder", current);
        if (EditorGUI.EndChangeCheck())
            SoftBodyMeshCacheSettings.GlobalFolder = edited;

        if (GUILayout.Button("Browse", GUILayout.Width(60)))
        {
            string chosen = EditorUtility.OpenFolderPanel("Select Global Mesh Cache Folder", current, "");
            if (!string.IsNullOrEmpty(chosen))
            {
                string root = System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(Application.dataPath, "..")).Replace('\\', '/').TrimEnd('/');
                chosen = chosen.Replace('\\', '/');
                if (chosen.StartsWith(root))
                    chosen = chosen.Substring(root.Length).TrimStart('/');
                SoftBodyMeshCacheSettings.GlobalFolder = chosen;
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        string folderVal = SoftBodyMeshCacheSettings.GlobalFolder;
        bool   valid     = AssetDatabase.IsValidFolder(folderVal);

        if (valid)
        {
            EditorGUILayout.HelpBox($"Folder exists: {folderVal}", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox(
                $"Folder not found: {folderVal}\nCreate it below or pick a valid path.",
                MessageType.Warning);

            if (GUILayout.Button("Create Folder Now"))
                SoftBodyMeshCacheSettings.CreateFolder(folderVal);
        }
    }
}

} // namespace RoundBoxGames.SpriteSoftBody2D

// ─────────────────────────────────────────────────────────────────────────────
// SoftBodyMaterialCacheSettings — project-wide global material cache folder
// ─────────────────────────────────────────────────────────────────────────────
// Mirrors SoftBodyMeshCacheSettings but for .mat assets generated by
// BuildMeshChild(). Without a saved material asset, the MeshRenderer's
// sharedMaterial becomes null after a domain reload or prefab drag-and-drop.
// Access via Tools > SpriteSoftBody2D > Material Cache Settings, or directly
// through the Material Cache section in any SpriteSoftBody2D Inspector.
// ─────────────────────────────────────────────────────────────────────────────

namespace RoundBoxGames.SpriteSoftBody2D
{

internal static class SoftBodyMaterialCacheSettings
{
    private const string PrefKey     = "SpriteSoftBody2D_GlobalMaterialCacheFolder";
    private const string DefaultPath = "Assets/Convert_SpriteToSoftBody2D/MaterialCache";

    /// <summary>
    /// Project-wide default material cache folder (project-relative path).
    /// Components with an empty per-component override use this value.
    /// Stored in EditorPrefs — machine-local, not committed to version control.
    /// </summary>
    public static string GlobalFolder
    {
        get => EditorPrefs.GetString(PrefKey, DefaultPath);
        set => EditorPrefs.SetString(PrefKey, string.IsNullOrWhiteSpace(value) ? DefaultPath : value.TrimEnd('/', '\\'));
    }

    /// <summary>
    /// Creates the given project-relative folder path, building all missing parent
    /// directories step by step so AssetDatabase tracks every level correctly.
    /// </summary>
    public static void CreateFolder(string projectRelativePath)
    {
        if (string.IsNullOrWhiteSpace(projectRelativePath)) return;
        string[] parts   = projectRelativePath.TrimEnd('/', '\\').Split('/');
        string   running = parts[0];
        for (int i = 1; i < parts.Length; i++)
        {
            string next = running + "/" + parts[i];
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(running, parts[i]);
            running = next;
        }
        AssetDatabase.Refresh();
        Debug.Log($"[SpriteSoftBody2D] Material cache folder created: {projectRelativePath}");
    }

    // ── Tools menu window ─────────────────────────────────────────────────────

    [MenuItem("Tools/SpriteSoftBody2D/Material Cache Settings")]
    private static void OpenSettingsWindow()
    {
        MaterialCacheSettingsWindow.ShowWindow();
    }
}

/// <summary>
/// Lightweight EditorWindow for managing the project-wide material cache folder
/// without needing a SpriteSoftBody2D component selected.
/// Open via Tools > SpriteSoftBody2D > Material Cache Settings.
/// </summary>
internal class MaterialCacheSettingsWindow : EditorWindow
{
    public static void ShowWindow()
    {
        var win = GetWindow<MaterialCacheSettingsWindow>(utility: true, title: "Material Cache Settings");
        win.minSize = new Vector2(440, 180);
    }

    private void OnGUI()
    {
        EditorGUILayout.Space(8);
        EditorGUILayout.LabelField("SpriteSoftBody2D — Global Material Cache Folder", EditorStyles.boldLabel);
        EditorGUILayout.Space(4);

        EditorGUILayout.HelpBox(
            "This folder is used by every SpriteSoftBody2D component whose 'Override Cache Folder' (material) field is empty.\n" +
            "Change it once here to redirect the whole project. The path is stored in EditorPrefs (machine-local).",
            MessageType.None);

        EditorGUILayout.Space(6);

        string current = SoftBodyMaterialCacheSettings.GlobalFolder;

        EditorGUILayout.BeginHorizontal();
        EditorGUI.BeginChangeCheck();
        string edited = EditorGUILayout.TextField("Global Cache Folder", current);
        if (EditorGUI.EndChangeCheck())
            SoftBodyMaterialCacheSettings.GlobalFolder = edited;

        if (GUILayout.Button("Browse", GUILayout.Width(60)))
        {
            string chosen = EditorUtility.OpenFolderPanel("Select Global Material Cache Folder", current, "");
            if (!string.IsNullOrEmpty(chosen))
            {
                string root = System.IO.Path.GetFullPath(
                    System.IO.Path.Combine(Application.dataPath, "..")).Replace('\\', '/').TrimEnd('/');
                chosen = chosen.Replace('\\', '/');
                if (chosen.StartsWith(root))
                    chosen = chosen.Substring(root.Length).TrimStart('/');
                SoftBodyMaterialCacheSettings.GlobalFolder = chosen;
            }
        }
        EditorGUILayout.EndHorizontal();

        EditorGUILayout.Space(4);

        string folderVal = SoftBodyMaterialCacheSettings.GlobalFolder;
        bool   valid     = AssetDatabase.IsValidFolder(folderVal);

        if (valid)
        {
            EditorGUILayout.HelpBox($"Folder exists: {folderVal}", MessageType.Info);
        }
        else
        {
            EditorGUILayout.HelpBox(
                $"Folder not found: {folderVal}\nCreate it below or pick a valid path.",
                MessageType.Warning);

            if (GUILayout.Button("Create Folder Now"))
                SoftBodyMaterialCacheSettings.CreateFolder(folderVal);
        }
    }
}

} // namespace RoundBoxGames.SpriteSoftBody2D (MaterialCache)
