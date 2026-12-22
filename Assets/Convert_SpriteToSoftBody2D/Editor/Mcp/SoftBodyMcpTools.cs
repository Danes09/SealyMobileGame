#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.U2D.Animation;
using Object = UnityEngine.Object;
using SoftBody = RoundBoxGames.SpriteSoftBody2D.SpriteSoftBody2D;

namespace RoundBoxGames.SpriteSoftBody2D.Editor.Mcp
{
    /// <summary>Bounded scene-authoring tools. The transport must dispatch these on the editor main thread.</summary>
    internal static class SoftBodyMcpTools
    {
        private const int DefaultLimit = 25;
        private const int MaximumLimit = 100;
        private const int MaximumOffset = 100000;
        private const int MaximumSceneObjects = 100000;
        private const int MaximumAssetPaths = 256;
        private const int MaximumSubAssets = 4096;
        private const int MaximumGeneratedObjects = 4096;
        private const int MaximumSpriteVertices = 2048;
        private const int MaximumNameLength = 128;
        private const int MaximumPathLength = 512;
        private const int MaximumIdLength = 256;
        private const int MaximumDialogLabelLength = 180;
        private const int MaximumDialogActionLength = 3072;
        private const int MaximumDialogSummaryLength = 4096;
        private const int MaximumSettingSummaryLength = 64;
        private const int MaximumErrorLength = 512;
        private const int MinimumPointCount = 3;
        private const int MaximumPointCount = 64;
        private const int MinimumGridResolution = 2;
        private const int MaximumGridResolution = 32;
        private const int MaximumLayer = 31;
        private const double MinimumPositive = 0.001;
        private const double MaximumLocalDistance = 100;
        private const double MaximumMass = 1000;
        private const double MaximumDamping = 100;
        private const double MaximumFrequency = 100;
        private const double MaximumWorldPosition = 100000;
        // Mirrors the core's private fallback constants; cache fields are never changed by MCP.
        private const string DefaultMeshCacheFolder = "Assets/Convert_SpriteToSoftBody2D/MeshCache";
        private const string DefaultMaterialCacheFolder = "Assets/Convert_SpriteToSoftBody2D/MaterialCache";
        private const string UndoLabel = "MCP SpriteSoftBody2D";
        private const string ReSetupInstructions = "Settings do not rebuild generated objects. Reset first, patch setup-dependent settings, then call softbody_setup explicitly. Setup/reset are not Undo-supported.";
        private const string SetupWarning = "Setup destroys/rebuilds generated objects and may change source renderer visibility and the root Rigidbody2D. Core Setup can create or update generated mesh/material cache assets and call AssetDatabase.SaveAssets, which can also save unrelated dirty project assets. These scene changes, cache writes and saves are NOT Undo-supported. No scene save is requested. SpriteSkin/bone-tracked bodies remain unsupported.";
        private const string ResetWarning = "Core ResetBody destroys generated objects without Undo support. The component and parent remain; the source SpriteRenderer will be enabled. No scene or asset save is requested. SpriteSkin/bone-tracked bodies remain unsupported.";

        private enum SettingKind { Boolean, Integer, Number, Enumeration, Vector2 }

        private sealed class Setting
        {
            internal readonly string Name;
            internal readonly SettingKind Kind;
            internal readonly double Minimum;
            internal readonly double Maximum;
            internal readonly bool NeedsReSetup;
            internal readonly bool ReadOnly;
            internal readonly string Description;
            internal readonly string[] EnumNames;

            internal Setting(string name, SettingKind kind, string description, double minimum = 0,
                double maximum = 1, bool needsReSetup = true, bool readOnly = false, params string[] enumNames)
            {
                Name = name;
                Kind = kind;
                Description = description;
                Minimum = minimum;
                Maximum = maximum;
                NeedsReSetup = needsReSetup;
                ReadOnly = readOnly;
                EnumNames = enumNames;
            }
        }

        // Range attributes are mirrored explicitly; unannotated fields have conservative operational bounds.
        private static readonly Setting[] Settings =
        {
            new Setting("renderMode", SettingKind.Enumeration, "Rendering backend; reset before changing.", enumNames: new[] { "MeshDeformation", "SpriteShapeSpline" }),
            new Setting("pointCount", SettingKind.Integer, "Physics ring point count; safe MCP bound.", MinimumPointCount, MaximumPointCount),
            new Setting("bodyRadius", SettingKind.Number, "Local ring radius; ignored when automatic sizing is enabled.", MinimumPositive, MaximumLocalDistance),
            new Setting("autoSizeFromSprite", SettingKind.Boolean, "Derive radius from the source sprite."),
            new Setting("useSpriteSilhouette", SettingKind.Boolean, "Use the sprite Physics Shape; otherwise use a circle."),
            new Setting("outlineScale", SettingKind.Number, "Uniform collision outline scale (runtime Range).", 0.5, 1.5),
            new Setting("outlineOffset", SettingKind.Vector2, "Local outline displacement; exact x/y object; safe bounds per axis.", -MaximumLocalDistance, MaximumLocalDistance),
            new Setting("pointRadius", SettingKind.Number, "Generated ring collider radius; safe local-unit bounds.", MinimumPositive, MaximumLocalDistance),
            new Setting("pointMass", SettingKind.Number, "Generated point mass; safe operational bounds.", MinimumPositive, MaximumMass),
            new Setting("pointLinearDamping", SettingKind.Number, "Generated point linear damping; safe operational bounds.", 0, MaximumDamping),
            new Setting("frequency", SettingKind.Number, "Spring frequency; safe operational bounds.", 0, MaximumFrequency),
            new Setting("dampingRatio", SettingKind.Number, "Spring damping ratio (runtime Range)."),
            new Setting("maxStretchMultiplier", SettingKind.Number, "Maximum ring stretch (runtime Range).", 1, 3),
            new Setting("enableCenterSprings", SettingKind.Boolean, "Generate radial anchor springs."),
            new Setting("centerFrequencyScale", SettingKind.Number, "Center spring frequency multiplier (runtime Range).", 0, 2),
            new Setting("crossConnectionStep", SettingKind.Integer, "Cross-connection step; zero disables (runtime Range).", 0, 8),
            new Setting("crossFrequencyScale", SettingKind.Number, "Cross spring frequency multiplier (runtime Range).", 0, 2),
            new Setting("useRestPositionSprings", SettingKind.Boolean, "Generate per-point rest anchors and springs."),
            new Setting("restPositionFrequency", SettingKind.Number, "Rest spring frequency; safe operational bounds.", 0, MaximumFrequency),
            new Setting("restPositionDampingRatio", SettingKind.Number, "Rest spring damping (runtime Range)."),
            new Setting("enableRestLeash", SettingKind.Boolean, "Generate hard distance caps to rest anchors."),
            new Setting("restLeashMultiplier", SettingKind.Number, "Rest leash radius multiplier (runtime Range).", 0.01, 2),
            new Setting("enableMorphBounds", SettingKind.Boolean, "Visual-only deformation bounds. Reset before toggling, then Setup to initialize the core's per-point caches."),
            new Setting("morphBoundsMode", SettingKind.Enumeration, "Visual bounds mode; applies live.", needsReSetup: false, enumNames: new[] { "SpriteOutline", "PerPointRadius" }),
            new Setting("morphOuterOffset", SettingKind.Number, "Outward sprite contour allowance; applies live (runtime Range).", 0, 0.5, false),
            new Setting("morphInnerOffset", SettingKind.Number, "Inward contour allowance; zero disables inward limit; applies live (runtime Range).", 0, 0.5, false),
            new Setting("morphPointRadius", SettingKind.Number, "Per-point visual radius; applies live (runtime Range).", 0.01, 1, false),
            new Setting("enableInteriorLattice", SettingKind.Boolean, "Generate interior physics handles (MCP setup supports MeshDeformation only)."),
            new Setting("latticeArrangement", SettingKind.Enumeration, "Interior layout; SkinnedMeshVertices samples the sprite mesh without enabling bone tracking.", enumNames: new[] { "Radial", "UniformGrid", "SkinnedMeshVertices" }),
            new Setting("latticeGridResX", SettingKind.Integer, "Grid column count (verified runtime Range).", MinimumGridResolution, MaximumGridResolution),
            new Setting("latticeGridResY", SettingKind.Integer, "Grid row count (verified runtime Range).", MinimumGridResolution, MaximumGridResolution),
            new Setting("useBoneTracking", SettingKind.Boolean, "Read-only in MCP v1: setup/reset of SpriteSkin or bone-driven bodies is unsupported.", readOnly: true),
            new Setting("useGPUForVisualInterpolation", SettingKind.Boolean, "GPU visual interpolation preference; runtime may fall back to CPU.", needsReSetup: false),
            new Setting("autoSetupOnStart", SettingKind.Boolean, "Whether the runtime automatically sets up on Start. MCP never enters Play Mode.", needsReSetup: false),
            new Setting("showGizmos", SettingKind.Boolean, "Display body gizmos.", needsReSetup: false)
        };

        private static readonly Dictionary<string, Setting> SettingsByName = Settings.ToDictionary(setting => setting.Name, StringComparer.Ordinal);
        private static readonly HashSet<string> GeneratedRootNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "SoftBody_Points", "SoftBody_RestAnchors", "SoftBody_ChainLinks", "SoftBody_Mesh",
            "SoftBody_SpriteShape", "SoftBody_Centre", "SoftBody_SleepCollisionProxy", "SoftBody_Lattice", "SoftBody_LatticeRest"
        };
        private static readonly string[] GeneratedReferenceFields =
        {
            "physicsPoints", "pointBodies", "chainLinks", "physicsPointsContainer", "restPoints",
            "restPointsContainer", "restPointBodies", "chainLinksContainer", "meshChild", "centrePointObject",
            "centreBody", "_latticeContainer", "_latticePoints", "_latticeBodies", "_latticeRestContainer",
            "_latticeRestPoints", "_latticeRestBodies", "spriteShapeController"
        };

        private sealed class ToolFailure : Exception
        {
            internal ToolFailure(string message) : base(message) { }
        }

        /// <summary>Returns fresh MCP tool descriptors; no editor state is changed.</summary>
        internal static JArray GetTools()
        {
            var target = StringSchema("GlobalObjectId of a listed scene GameObject, SpriteRenderer or SpriteSoftBody2D component.", MaximumIdLength);
            var pagination = new JObject
            {
                ["filter"] = StringSchema("Optional case-insensitive name/hierarchy substring.", MaximumNameLength),
                ["limit"] = IntegerSchema(1, MaximumLimit, DefaultLimit),
                ["offset"] = IntegerSchema(0, MaximumOffset, 0)
            };
            return new JArray
            {
                Tool("softbody_list_bodies", "List bodies in regular loaded scenes, including inactive objects. Bounded pagination; stable component/object IDs, hierarchy, scene, status and eligibility. Unsaved scenes are listed but cannot be addressed until manually saved.", ObjectSchema((JObject)pagination.DeepClone()), true),
                Tool("softbody_list_targets", "List eligible existing scene SpriteRenderers including inactive objects, excluding existing/nested bodies, generated content, prefab stages, assets and hidden internals. A sprite need not be assigned to add a component.", ObjectSchema((JObject)pagination.DeepClone()), true),
                Tool("softbody_inspect", "Read one body's status, sprite identity, allowlisted settings, read-only safety flags, generated counts and setup/reset blockers. Does not repair or rebuild anything.", ObjectSchema(new JObject { ["targetId"] = target.DeepClone() }, "targetId"), true),
                Tool("softbody_get_settings_schema", "Read the exact typed patch allowlist, ranges, enum names, reset/re-setup requirements and read-only bone tracking status. Global timestep, object references and arbitrary serialized fields are never writable.", ObjectSchema(new JObject()), true),
                Tool("softbody_find_sprites", "Find Sprite assets, including subassets, using a bounded literal name search. Returns exact GUID plus string localFileId for creation. No imports or importer edits. Search scans at most 256 asset paths and 4096 subassets; refine the search when truncated.", ObjectSchema(new JObject
                {
                    ["search"] = StringSchema("Optional literal name words, not AssetDatabase filter syntax; no colon, slash, quotes or wildcards.", MaximumNameLength),
                    ["limit"] = IntegerSchema(1, MaximumLimit, DefaultLimit),
                    ["offset"] = IntegerSchema(0, MaximumOffset, 0)
                }), true),
                Tool("softbody_add_component", "With write opt-in and confirmation, add SpriteSoftBody2D and any missing Rigidbody2D to one existing eligible SpriteRenderer. Undo-supported; no setup, sprite assignment or scene save.", ObjectSchema(new JObject { ["targetId"] = target.DeepClone() }, "targetId"), false, false),
                Tool("softbody_create", "With write opt-in and confirmation, create a root scene GameObject with SpriteRenderer, Rigidbody2D and SpriteSoftBody2D using one unambiguous Sprite GUID/localFileId pair. Optional world position/name and exact already-loaded scenePath; defaults to active scene. Destination scene must have been saved manually. Undo-supported; no setup or scene save.", ObjectSchema(new JObject
                {
                    ["spriteGuid"] = new JObject { ["type"] = "string", ["pattern"] = "^[a-fA-F0-9]{32}$" },
                    ["spriteLocalFileId"] = new JObject { ["type"] = "string", ["pattern"] = "^-?[0-9]{1,19}$", ["description"] = "Exact nonzero signed 64-bit local file ID string returned by softbody_find_sprites; never a numeric JSON token." },
                    ["name"] = StringSchema("Optional plain object name; no control characters or hierarchy slashes.", MaximumNameLength),
                    ["position"] = PositionSchema(),
                    ["scenePath"] = StringSchema("Optional exact path of an already loaded regular scene; does not open or save scenes.", MaximumPathLength)
                }, "spriteGuid", "spriteLocalFileId"), false, false),
                Tool("softbody_patch_settings", "Validate the entire patch, then confirm and update only allowlisted typed settings with Undo/prefab overrides. Unknown keys/types are errors, not coerced. Setup-dependent changes require Reset first if generated state exists. Morph mode/offsets apply live. Never automatically sets up. Read softbody_get_settings_schema first.", ObjectSchema(new JObject
                {
                    ["targetId"] = target.DeepClone(), ["settings"] = PatchSchema()
                }, "targetId", "settings"), false, true, true),
                Tool("softbody_setup", "Explicit core setup/re-setup with per-request destructive confirmation; NOT Undo-supported. Rebuilds generated objects and modifies root Rigidbody2D/source visibility. Uses normal core caching: may create/update generated mesh/material cache assets and call AssetDatabase.SaveAssets, including unrelated dirty project assets. Effective cache folders must be under Assets/ without traversal. Inspect returns effective paths and folder availability. Requires sprite, unpacked scene target, no nested bodies/SpriteSkin/bone tracking/global timestep override/external controllers/outline, and locally owned clean generated state. No scene save is requested; no bone-authoring support.", ObjectSchema(new JObject { ["targetId"] = target.DeepClone() }, "targetId"), false, true),
                Tool("softbody_reset", "Explicitly remove generated state while keeping the component and parent object, with per-request destructive confirmation; NOT Undo-supported. Same ownership/SpriteSkin/timestep/prefab/outline safety limits as setup, but no sprite required. Enables the source SpriteRenderer after core ResetBody so the original sprite is visible again. Does not save scenes/assets.", ObjectSchema(new JObject { ["targetId"] = target.DeepClone() }, "targetId"), false, true)
            };
        }

        /// <summary>Dispatches only the finite catalog; failures use MCP text results with isError=true.</summary>
        internal static JObject CallTool(string name, JObject arguments)
        {
            try
            {
                JObject args = arguments ?? new JObject();
                switch (name)
                {
                    case "softbody_list_bodies": return Success(ListSceneObjects(args, true));
                    case "softbody_list_targets": return Success(ListSceneObjects(args, false));
                    case "softbody_inspect":
                        RequireKeys(args, "targetId");
                        return Success(Inspect(ResolveBody(RequiredString(args, "targetId", MaximumIdLength))));
                    case "softbody_get_settings_schema":
                        RequireKeys(args);
                        return Success(SettingsSchema());
                    case "softbody_find_sprites": return Success(FindSprites(args));
                    case "softbody_add_component": return Success(AddComponent(args));
                    case "softbody_create": return Success(CreateBody(args));
                    case "softbody_patch_settings": return Success(PatchSettings(args));
                    case "softbody_setup": return SetupOrReset(args, true);
                    case "softbody_reset": return SetupOrReset(args, false);
                    default: throw new ToolFailure("Unknown SpriteSoftBody2D tool name.");
                }
            }
            catch (ToolFailure failure) { return Error(failure.Message); }
            catch (Exception)
            {
                return Error("The Unity operation failed. Inspect the scene and Unity Console before retrying. No scene save was requested; setup/reset may leave partial generated state.");
            }
        }

        private static JObject Tool(string name, string description, JObject inputSchema, bool readOnly,
            bool destructive = false, bool idempotent = false)
        {
            return new JObject
            {
                ["name"] = name, ["description"] = description, ["inputSchema"] = inputSchema,
                ["annotations"] = new JObject
                {
                    ["readOnlyHint"] = readOnly, ["destructiveHint"] = destructive,
                    ["idempotentHint"] = readOnly || idempotent, ["openWorldHint"] = false
                }
            };
        }

        private static JObject ObjectSchema(JObject properties, params string[] required)
        {
            return new JObject { ["type"] = "object", ["properties"] = properties,
                ["required"] = new JArray(required), ["additionalProperties"] = false };
        }

        private static JObject StringSchema(string description, int maximumLength)
        {
            return new JObject { ["type"] = "string", ["maxLength"] = maximumLength, ["description"] = description };
        }

        private static JObject IntegerSchema(int minimum, int maximum, int defaultValue)
        {
            return new JObject { ["type"] = "integer", ["minimum"] = minimum, ["maximum"] = maximum, ["default"] = defaultValue };
        }

        private static JObject PositionSchema()
        {
            var axis = new JObject { ["type"] = "number", ["minimum"] = -MaximumWorldPosition, ["maximum"] = MaximumWorldPosition };
            return ObjectSchema(new JObject { ["x"] = axis.DeepClone(), ["y"] = axis.DeepClone(), ["z"] = axis.DeepClone() }, "x", "y", "z");
        }

        private static JObject SettingSchema(Setting setting)
        {
            JObject schema;
            switch (setting.Kind)
            {
                case SettingKind.Boolean: schema = new JObject { ["type"] = "boolean" }; break;
                case SettingKind.Enumeration:
                    schema = new JObject { ["type"] = "string", ["enum"] = new JArray(setting.EnumNames) }; break;
                case SettingKind.Vector2:
                    var axis = new JObject { ["type"] = "number", ["minimum"] = setting.Minimum, ["maximum"] = setting.Maximum };
                    schema = ObjectSchema(new JObject { ["x"] = axis.DeepClone(), ["y"] = axis.DeepClone() }, "x", "y"); break;
                default:
                    schema = new JObject { ["type"] = setting.Kind == SettingKind.Integer ? "integer" : "number",
                        ["minimum"] = setting.Minimum, ["maximum"] = setting.Maximum }; break;
            }
            schema["description"] = setting.Description;
            schema["readOnly"] = setting.ReadOnly;
            schema["x-needsReSetup"] = setting.NeedsReSetup;
            schema["x-requiresResetWhenSetup"] = setting.NeedsReSetup && !setting.ReadOnly;
            return schema;
        }

        private static JObject PatchSchema()
        {
            var properties = new JObject();
            foreach (Setting setting in Settings.Where(setting => !setting.ReadOnly)) properties[setting.Name] = SettingSchema(setting);
            JObject schema = ObjectSchema(properties);
            schema["minProperties"] = 1;
            return schema;
        }

        private static JObject SettingsSchema()
        {
            var readOnly = new JObject();
            foreach (Setting setting in Settings.Where(setting => setting.ReadOnly)) readOnly[setting.Name] = SettingSchema(setting);
            return new JObject
            {
                ["patchSchema"] = PatchSchema(), ["readOnlySettings"] = readOnly,
                ["instructions"] = ReSetupInstructions,
                ["limits"] = new JObject
                {
                    ["boneTrackingWrites"] = false, ["arbitraryReferences"] = false, ["globalPhysicsWrites"] = false,
                    ["setupResetUndoSupported"] = false, ["setupResetPrefabInstances"] = false,
                    ["setupUsesCoreAssetCaching"] = true, ["setupMayCreateOrUpdateCacheAssets"] = true,
                    ["setupMaySaveUnrelatedDirtyAssets"] = true, ["setupCacheFoldersMustBeUnderAssets"] = true,
                    ["generatedResourcesSurviveReloadGuaranteed"] = false,
                    ["maximumSpriteVerticesForSetup"] = MaximumSpriteVertices,
                    ["setupRequiresNoSpriteSkin"] = true, ["setupRequiresNoOutline"] = true
                }
            };
        }

        private static JObject ListSceneObjects(JObject args, bool bodies)
        {
            RequireKeys(args, "filter", "limit", "offset");
            string filter = OptionalString(args, "filter", MaximumNameLength, string.Empty);
            int limit = OptionalInteger(args, "limit", 1, MaximumLimit, DefaultLimit);
            int offset = OptionalInteger(args, "offset", 0, MaximumOffset, 0);
            var matches = new List<JObject>();
            int scanned = 0;
            bool scanTruncated = false;
            foreach (GameObject gameObject in LoadedSceneObjects())
            {
                if (scanned >= MaximumSceneObjects) { scanTruncated = true; break; }
                scanned++;
                string hierarchy = HierarchyPath(gameObject.transform);
                if (!string.IsNullOrEmpty(filter) && hierarchy.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0 &&
                    gameObject.name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (bodies)
                {
                    foreach (SoftBody body in gameObject.GetComponents<SoftBody>())
                    {
                        if (body == null || body.hideFlags != HideFlags.None) continue;
                        JObject item = Describe(gameObject);
                        item["bodyId"] = StableId(body);
                        item["isSetup"] = body.IsSetup;
                        item["pointCount"] = body.PointCount;
                        item["renderMode"] = body.RenderMode.ToString();
                        item["canAuthor"] = !string.IsNullOrEmpty(gameObject.scene.path) && AuthoringBlocker(gameObject, false) == null;
                        matches.Add(item);
                    }
                }
                else
                {
                    SpriteRenderer renderer = gameObject.GetComponent<SpriteRenderer>();
                    if (renderer == null || renderer.hideFlags != HideFlags.None || AuthoringBlocker(gameObject, true) != null) continue;
                    JObject item = Describe(gameObject);
                    item["rendererId"] = StableId(renderer);
                    item["sprite"] = DescribeSprite(renderer.sprite);
                    matches.Add(item);
                }
            }
            matches.Sort((left, right) => string.CompareOrdinal((string)left["objectId"], (string)right["objectId"]));
            return Page(matches, offset, limit, scanTruncated, new JObject { ["scannedObjects"] = scanned });
        }

        private static IEnumerable<GameObject> LoadedSceneObjects()
        {
            for (int sceneIndex = 0; sceneIndex < SceneManager.sceneCount; sceneIndex++)
            {
                Scene scene = SceneManager.GetSceneAt(sceneIndex);
                if (!IsRegularScene(scene)) continue;
                var stack = new Stack<Transform>(scene.GetRootGameObjects().Reverse().Select(root => root.transform));
                while (stack.Count > 0)
                {
                    Transform current = stack.Pop();
                    if (current == null || current.gameObject.hideFlags != HideFlags.None || current.hideFlags != HideFlags.None) continue;
                    yield return current.gameObject;
                    for (int childIndex = current.childCount - 1; childIndex >= 0; childIndex--) stack.Push(current.GetChild(childIndex));
                }
            }
        }

        private static JObject Page(List<JObject> matches, int offset, int limit, bool scanTruncated, JObject result)
        {
            result["items"] = new JArray(matches.Skip(offset).Take(limit));
            result["totalMatchesInScan"] = matches.Count;
            result["returnedCount"] = Math.Min(limit, Math.Max(0, matches.Count - offset));
            result["scanTruncated"] = scanTruncated;
            result["offset"] = offset;
            result["nextOffset"] = offset + limit < matches.Count ? (JToken)new JValue(offset + limit) : JValue.CreateNull();
            return result;
        }

        private static JObject Inspect(SoftBody body)
        {
            var serialized = new SerializedObject(body);
            serialized.Update();
            var values = new JObject();
            foreach (Setting setting in Settings) values[setting.Name] = ReadSetting(FindProperty(serialized, setting.Name), setting);
            var renderer = body.GetComponent<SpriteRenderer>();
            string setupBlocker = OperationBlocker(body, true);
            string resetBlocker = OperationBlocker(body, false);
            JObject result = Describe(body.gameObject);
            result["bodyId"] = StableId(body);
            result["rendererId"] = renderer == null ? JValue.CreateNull() : StableId(renderer);
            result["sourceRendererEnabled"] = renderer != null && renderer.enabled;
            result["sprite"] = DescribeSprite(renderer == null ? null : renderer.sprite);
            result["isSetup"] = body.IsSetup;
            result["pointCount"] = body.PointCount;
            result["bodyRadius"] = SafeFloat(body.BodyRadius);
            result["renderMode"] = body.RenderMode.ToString();
            result["settings"] = values;
            result["effectiveCachePaths"] = DescribeCachePaths(serialized);
            result["hasGeneratedState"] = HasGeneratedState(body);
            result["generatedCounts"] = GeneratedCounts(body);
            result["safety"] = new JObject
            {
                ["allowWrites"] = SoftBodyMcpWindow.AllowWrites,
                ["editorBusy"] = EditorBusy(),
                ["overrideFixedTimestep"] = FindProperty(serialized, "overrideFixedTimestep").boolValue,
                ["hasSpriteSkin"] = body.GetComponent<SpriteSkin>() != null,
                ["isPrefabInstance"] = PrefabUtility.IsPartOfPrefabInstance(body.gameObject),
                ["canSetup"] = setupBlocker == null, ["setupBlocker"] = setupBlocker,
                ["canReset"] = resetBlocker == null, ["resetBlocker"] = resetBlocker,
                ["setupResetNonUndoable"] = true
            };
            result["instructions"] = ReSetupInstructions;
            return result;
        }

        private static JObject FindSprites(JObject args)
        {
            RequireKeys(args, "search", "limit", "offset");
            string search = OptionalString(args, "search", MaximumNameLength, string.Empty).Trim();
            if (search.Any(character => char.IsControl(character) || ":/\\\"'*?[]{}".IndexOf(character) >= 0))
                throw new ToolFailure("search must contain literal name words only, not paths, quotes, wildcards or filter syntax.");
            int limit = OptionalInteger(args, "limit", 1, MaximumLimit, DefaultLimit);
            int offset = OptionalInteger(args, "offset", 0, MaximumOffset, 0);
            string[] paths = AssetDatabase.FindAssets("t:Sprite " + search).Select(AssetDatabase.GUIDToAssetPath)
                .Where(path => !string.IsNullOrEmpty(path)).Distinct(StringComparer.Ordinal).OrderBy(path => path, StringComparer.Ordinal).ToArray();
            var matches = new List<JObject>();
            int scannedPaths = 0;
            int scannedAssets = 0;
            bool truncated = paths.Length > MaximumAssetPaths;
            foreach (string path in paths.Take(MaximumAssetPaths))
            {
                if (scannedAssets >= MaximumSubAssets) { truncated = true; break; }
                Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
                scannedPaths++;
                foreach (Object asset in assets)
                {
                    if (scannedAssets >= MaximumSubAssets) { truncated = true; break; }
                    scannedAssets++;
                    var sprite = asset as Sprite;
                    if (sprite == null) continue;
                    // Unity's search uses whitespace-separated words. Keep these literal when filtering subassets too.
                    if (!search.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).All(word =>
                        sprite.name.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0 || path.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                    matches.Add(DescribeSprite(sprite));
                }
            }
            matches.Sort((left, right) => string.CompareOrdinal((string)left["guid"] + ":" + (string)left["localFileId"], (string)right["guid"] + ":" + (string)right["localFileId"]));
            return Page(matches, offset, limit, truncated, new JObject
            {
                ["candidateAssetPathCount"] = paths.Length, ["scannedAssetPaths"] = scannedPaths,
                ["scannedSubAssets"] = scannedAssets, ["instructions"] = truncated ? "Refine search to avoid the scan cap; nextOffset paginates only the scanned matches." : string.Empty
            });
        }

        private static JObject AddComponent(JObject args)
        {
            RequireWriteState();
            RequireKeys(args, "targetId");
            GameObject target = ResolveGameObject(RequiredString(args, "targetId", MaximumIdLength));
            RequireAuthoringTarget(target, true);
            if (target.GetComponent<SpriteRenderer>() == null) throw new ToolFailure("The target needs an existing SpriteRenderer.");
            Confirm("Add SpriteSoftBody2D and a missing Rigidbody2D (Undo-supported; no setup)", target);
            RequireAuthoringTarget(target, true);
            int undoGroup = BeginUndo("Add component");
            SoftBody body;
            try
            {
                if (target.GetComponent<Rigidbody2D>() == null) Undo.AddComponent<Rigidbody2D>(target);
                body = Undo.AddComponent<SoftBody>(target);
                Dirty(target, body, target.GetComponent<Rigidbody2D>());
                Undo.CollapseUndoOperations(undoGroup);
            }
            catch { Undo.RevertAllDownToGroup(undoGroup); throw; }
            JObject result = Inspect(body);
            result["undoSupported"] = true;
            result["setupPerformed"] = false;
            return result;
        }

        private static JObject CreateBody(JObject args)
        {
            RequireWriteState();
            RequireKeys(args, "spriteGuid", "spriteLocalFileId", "name", "position", "scenePath");
            string guid = RequiredString(args, "spriteGuid", MaximumIdLength);
            string localId = RequiredString(args, "spriteLocalFileId", MaximumIdLength);
            Sprite sprite = ResolveSprite(guid, localId);
            string objectName = OptionalString(args, "name", MaximumNameLength, sprite.name);
            if (IsGeneratedName(objectName)) throw new ToolFailure("Choose a name without a reserved soft-body generated-content prefix.");
            if (string.IsNullOrWhiteSpace(objectName) || objectName.Length > MaximumNameLength ||
                objectName.Any(character => char.IsControl(character) || character == '/' || character == '\\'))
                throw new ToolFailure("name must be nonempty, at most 128 characters, without controls or hierarchy slashes.");
            Vector3 position = args.Property("position") == null ? Vector3.zero : ReadPosition(args["position"]);
            Scene scene = DestinationScene(args);
            string summary = "Create '" + DialogLabel(objectName) + "' in '" + DialogLabel(scene.path) + "'\nSprite: " + DialogLabel(sprite.name) +
                "\nGUID: " + guid + "; local ID: " + localId + "\nPosition: " + position.ToString() + "\nUndo-supported; no setup or scene save.";
            ConfirmDialog(summary);
            if (string.IsNullOrEmpty(scene.path) || !IsRegularScene(scene) || PrefabStageUtility.GetCurrentPrefabStage() != null || sprite == null || !EditorUtility.IsPersistent(sprite))
                throw new ToolFailure("Destination scene, Sprite asset, or editor stage changed; request creation again after inspecting the editor.");
            int undoGroup = BeginUndo("Create body");
            GameObject target = null;
            SoftBody body;
            try
            {
                target = new GameObject(objectName);
                Undo.RegisterCreatedObjectUndo(target, UndoLabel);
                if (target.scene != scene) Undo.MoveGameObjectToScene(target, scene, UndoLabel);
                Undo.RecordObject(target.transform, UndoLabel);
                target.transform.position = position;
                SpriteRenderer renderer = Undo.AddComponent<SpriteRenderer>(target);
                Undo.RecordObject(renderer, UndoLabel);
                renderer.sprite = sprite;
                Undo.AddComponent<Rigidbody2D>(target);
                body = Undo.AddComponent<SoftBody>(target);
                Dirty(target, renderer, target.transform, body, target.GetComponent<Rigidbody2D>());
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(undoGroup);
            }
            catch { Undo.RevertAllDownToGroup(undoGroup); throw; }
            JObject result = Inspect(body);
            result["undoSupported"] = true;
            result["setupPerformed"] = false;
            return result;
        }

        private static JObject PatchSettings(JObject args)
        {
            RequireWriteState();
            RequireKeys(args, "targetId", "settings");
            SoftBody body = ResolveBody(RequiredString(args, "targetId", MaximumIdLength));
            RequireAuthoringTarget(body.gameObject, false);
            JObject patch = args["settings"] as JObject;
            if (patch == null || !patch.HasValues) throw new ToolFailure("settings must be a nonempty object.");
            var serialized = new SerializedObject(body);
            serialized.Update();
            bool needsReSetup = false;
            foreach (JProperty entry in patch.Properties())
            {
                if (!SettingsByName.TryGetValue(entry.Name, out Setting setting) || setting.ReadOnly)
                    throw new ToolFailure("Unknown or read-only setting: " + Short(entry.Name, MaximumNameLength));
                ValidateSetting(entry.Value, setting);
                SerializedProperty property = FindProperty(serialized, entry.Name);
                RequirePropertyType(property, setting.Kind);
                if (setting.Kind == SettingKind.Enumeration && Array.IndexOf(property.enumNames, (string)entry.Value) < 0)
                    throw new ToolFailure("The runtime enum no longer matches the MCP schema.");
                needsReSetup |= setting.NeedsReSetup;
            }
            if (needsReSetup && HasGeneratedState(body)) throw new ToolFailure("Reset this body explicitly before patching setup-dependent settings. " + ReSetupInstructions);
            Confirm("Patch " + patch.Count + " settings (Undo-supported; no rebuild):\n" + string.Join(", ", patch.Properties().Select(entry =>
                entry.Name + "=" + Short(entry.Value.ToString(Formatting.None), MaximumSettingSummaryLength))), body.gameObject);
            RequireAuthoringTarget(body.gameObject, false);
            if (needsReSetup && HasGeneratedState(body)) throw new ToolFailure("Generated state changed; reset before applying this patch.");
            int undoGroup = BeginUndo("Patch settings");
            try
            {
                Undo.RecordObject(body, UndoLabel);
                serialized.Update();
                foreach (JProperty entry in patch.Properties()) WriteSetting(FindProperty(serialized, entry.Name), SettingsByName[entry.Name], entry.Value);
                serialized.ApplyModifiedPropertiesWithoutUndo();
                Dirty(body.gameObject, body);
                Undo.FlushUndoRecordObjects();
                Undo.CollapseUndoOperations(undoGroup);
            }
            catch { Undo.RevertAllDownToGroup(undoGroup); throw; }
            JObject result = Inspect(body);
            result["changedSettings"] = new JArray(patch.Properties().Select(entry => entry.Name));
            result["needsReSetup"] = needsReSetup;
            result["undoSupported"] = true;
            result["instructions"] = needsReSetup ? ReSetupInstructions : "Settings applied without rebuilding generated objects.";
            return result;
        }

        private static JObject SetupOrReset(JObject args, bool setup)
        {
            RequireWriteState();
            RequireKeys(args, "targetId");
            SoftBody body = ResolveBody(RequiredString(args, "targetId", MaximumIdLength));
            RequireOperationSafe(body, setup);
            string warning = setup ? SetupWarning : ResetWarning;
            string cacheSummary = string.Empty;
            if (setup)
            {
                var serialized = new SerializedObject(body);
                serialized.Update();
                cacheSummary = "\nEffective mesh cache: " + EffectiveCachePath(serialized, "meshCacheFolder", DefaultMeshCacheFolder) +
                    "\nEffective material cache: " + EffectiveCachePath(serialized, "materialCacheFolder", DefaultMaterialCacheFolder);
            }
            Confirm((setup ? "Setup/re-setup: destroy existing generated objects and rebuild" : "Reset: destroy generated state; keep component and parent; enable the source SpriteRenderer") +
                "\n" + warning + cacheSummary, body.gameObject);
            RequireOperationSafe(body, setup);
            // Do NOT wrap this in partial Undo: the core's DestroyImmediate/new GameObject calls are not Undo-aware.
            try
            {
                if (setup) body.Setup();
                else
                {
                    body.ResetBody();
                    // In non-bone bodies the core's saved renderer-enabled flag is never initialized.
                    // Reset would leave the sprite invisible, so the confirmed MCP reset restores it.
                    SpriteRenderer renderer = body.GetComponent<SpriteRenderer>();
                    if (renderer != null) renderer.enabled = true;
                }
            }
            catch (Exception)
            {
                DirtyGenerated(body);
                return Error("Core " + (setup ? "Setup" : "ResetBody") + " failed and may have partially changed generated objects." +
                    (setup ? " Cache assets may already have been created/updated and SaveAssets may have saved unrelated dirty assets." : string.Empty) +
                    " This operation is not Undo-supported. Inspect the scene and Console before retrying.", true);
            }
            finally { if (body != null) DirtyGenerated(body); }
            JObject result = Inspect(body);
            result["nonUndoable"] = true;
            result["warning"] = warning;
            result["coreAssetCachingUsed"] = setup;
            result["cacheAssetsMayHaveBeenCreatedOrUpdated"] = setup;
            result["unrelatedDirtyAssetsMayHaveBeenSaved"] = setup;
            result["needsReSetup"] = !setup;
            if (setup && !body.IsSetup) return Error("Setup did not report a completed body. Generated objects/cache assets may have changed, and SaveAssets may have saved unrelated dirty assets. Not Undo-supported; inspect the scene and Console before retrying.", true);
            return Success(result);
        }

        private static string EffectiveCachePath(SerializedObject serialized, string field, string fallback)
        {
            string configured = FindProperty(serialized, field).stringValue;
            // Exactly mirrors core fallback and trailing-separator handling, without modifying the field.
            return string.IsNullOrWhiteSpace(configured) ? fallback : configured.TrimEnd('/', '\\');
        }

        private static bool IsSafeCachePath(string path)
        {
            if (string.IsNullOrEmpty(path) || path.Length > MaximumPathLength ||
                !path.StartsWith("Assets/", StringComparison.Ordinal) || path.Any(char.IsControl) ||
                path.IndexOf('\\') >= 0 || path.IndexOf(':') >= 0) return false;
            // Require canonical project-relative paths; never accept traversal or alternate separators.
            return path.Split('/').All(component => component.Length > 0 && component != "." && component != "..");
        }

        private static void RequireSafeCachePaths(SerializedObject serialized)
        {
            string meshPath = EffectiveCachePath(serialized, "meshCacheFolder", DefaultMeshCacheFolder);
            string materialPath = EffectiveCachePath(serialized, "materialCacheFolder", DefaultMaterialCacheFolder);
            if (!IsSafeCachePath(meshPath) || !IsSafeCachePath(materialPath))
                throw new ToolFailure("Setup cache folders must be canonical project-relative paths starting Assets/, at most 512 characters, with no dot/traversal components, backslashes, colons or controls. Packages and outside-project paths are refused. Correct cache settings manually.");
        }

        private static JObject DescribeCachePaths(SerializedObject serialized)
        {
            string meshPath = EffectiveCachePath(serialized, "meshCacheFolder", DefaultMeshCacheFolder);
            string materialPath = EffectiveCachePath(serialized, "materialCacheFolder", DefaultMaterialCacheFolder);
            bool meshSafe = IsSafeCachePath(meshPath);
            bool materialSafe = IsSafeCachePath(materialPath);
            return new JObject
            {
                ["meshCacheFolder"] = Short(meshPath, MaximumPathLength),
                ["materialCacheFolder"] = Short(materialPath, MaximumPathLength),
                ["pathsValidForSetup"] = meshSafe && materialSafe,
                ["pathsTruncated"] = meshPath.Length > MaximumPathLength || materialPath.Length > MaximumPathLength,
                ["meshFolderExists"] = meshSafe && AssetDatabase.IsValidFolder(meshPath),
                ["materialFolderExists"] = materialSafe && AssetDatabase.IsValidFolder(materialPath),
                ["behavior"] = "Normal core Setup caching is unchanged. Existing valid cache folders may receive generated assets; core SaveAssets may also save unrelated dirty project assets. Missing folders are not created by MCP; core may fall back to transient resources and warn."
            };
        }

        private static string OperationBlocker(SoftBody body, bool setup)
        {
            try { RequireOperationSafe(body, setup); return null; }
            catch (ToolFailure failure) { return failure.Message; }
        }

        private static void RequireOperationSafe(SoftBody body, bool setup)
        {
            RequireAuthoringTarget(body.gameObject, false);
            if (PrefabUtility.IsPartOfPrefabInstance(body.gameObject)) throw new ToolFailure("Setup/reset requires an unpacked scene object; prefab instance generated-object deletion is unsupported. Unpack manually if appropriate.");
            var serialized = new SerializedObject(body);
            serialized.Update();
            if (FindProperty(serialized, "overrideFixedTimestep").boolValue)
                throw new ToolFailure("Setup/reset is blocked while overrideFixedTimestep is enabled; the core can change global Time.fixedDeltaTime, including during cleanup. Disable it manually.");
            if (FindProperty(serialized, "useBoneTracking").boolValue || FindProperty(serialized, "boneTrackingSpriteSkin").objectReferenceValue != null || body.GetComponent<SpriteSkin>() != null ||
                HasReferences(FindProperty(serialized, "_boneRestContainers")) || HasReferences(FindProperty(serialized, "_boneLatticeRestContainers")))
                throw new ToolFailure("MCP v1 does not setup/reset SpriteSkin or bone-tracked bodies, including existing bone containers. Use the native inspector for these bodies.");
            if (FindProperty(serialized, "enableOutline").boolValue || FindProperty(serialized, "outlineRenderer").objectReferenceValue != null || body.transform.Find("SoftBody_Outline") != null)
                throw new ToolFailure("MCP v1 setup/reset does not support LineRenderer outline state; the core does not fully clean that state. Manage it manually.");
            foreach (string field in GeneratedReferenceFields) ValidateOwnedReferences(FindProperty(serialized, field), body);
            ValidateGeneratedChildren(body);
            if (!setup) return;
            RequireSafeCachePaths(serialized);
            SpriteRenderer renderer = body.GetComponent<SpriteRenderer>();
            if (renderer == null || renderer.sprite == null) throw new ToolFailure("Assign a sprite to the source SpriteRenderer before setup.");
            if (renderer.hideFlags != HideFlags.None || body.GetComponent<Rigidbody2D>() == null || body.GetComponent<Rigidbody2D>().hideFlags != HideFlags.None)
                throw new ToolFailure("Setup requires ordinary visible SpriteRenderer and Rigidbody2D components on the same object.");
            foreach (Setting setting in Settings.Where(setting => !setting.ReadOnly)) ValidateStoredSetting(FindProperty(serialized, setting.Name), setting);
            if (renderer.sprite.vertices.Length > MaximumSpriteVertices) throw new ToolFailure("Sprite mesh exceeds the safe MCP setup limit of 2048 vertices; use the native inspector for larger meshes.");
            if (FindProperty(serialized, "autoSizeFromSprite").boolValue)
            {
                Vector3 extents = renderer.sprite.bounds.extents;
                Numeric(new JValue(Mathf.Max(extents.x, extents.y)), MinimumPositive, MaximumLocalDistance, "automatic sprite radius");
            }
            Vector3 worldPosition = body.transform.position;
            Numeric(new JValue(worldPosition.x), -MaximumWorldPosition, MaximumWorldPosition, "world position.x");
            Numeric(new JValue(worldPosition.y), -MaximumWorldPosition, MaximumWorldPosition, "world position.y");
            Numeric(new JValue(worldPosition.z), -MaximumWorldPosition, MaximumWorldPosition, "world position.z");
            if (FindProperty(serialized, "enableInteriorLattice").boolValue && body.RenderMode != SoftBody.SoftBodyRenderMode.MeshDeformation)
                throw new ToolFailure("MCP v1 interior lattice setup requires MeshDeformation mode.");
            int ringCount = FindProperty(serialized, "latticeRingCount").intValue;
            if (ringCount < 1 || ringCount > 3) throw new ToolFailure("Existing latticeRingCount must be within its runtime Range (1..3). Correct it in the inspector.");
            int layer = FindProperty(serialized, "pointLayer").intValue;
            if (layer < 0 || layer > MaximumLayer) throw new ToolFailure("Existing pointLayer is invalid. Correct it manually before setup.");
            Vector3 scale = body.transform.lossyScale;
            if (!Finite(scale.x) || !Finite(scale.y) || !Finite(scale.z) || Mathf.Abs(scale.x) < MinimumPositive || Mathf.Abs(scale.y) < MinimumPositive ||
                Mathf.Abs(scale.x) > MaximumLocalDistance || Mathf.Abs(scale.y) > MaximumLocalDistance)
                throw new ToolFailure("Setup requires finite, nonzero XY world scale with magnitudes 0.001..100.");
            if (body.RenderMode == SoftBody.SoftBodyRenderMode.SpriteShapeSpline && Shader.Find("Custom/SoftBodyFill") == null)
                throw new ToolFailure("SpriteShapeSpline setup requires the installed Custom/SoftBodyFill shader.");
        }

        private static void ValidateOwnedReferences(SerializedProperty property, SoftBody body)
        {
            if (property.isArray && property.propertyType != SerializedPropertyType.String)
            {
                if (property.arraySize > MaximumGeneratedObjects) throw new ToolFailure("Generated reference array exceeds the safe inspection limit.");
                for (int index = 0; index < property.arraySize; index++) ValidateOwnedReferences(property.GetArrayElementAtIndex(index), body);
                return;
            }
            if (property.propertyType != SerializedPropertyType.ObjectReference) throw new ToolFailure("Runtime generated-reference schema does not match this MCP version.");
            Object reference = property.objectReferenceValue;
            if (reference == null)
            {
                if (property.objectReferenceEntityIdValue != default) throw new ToolFailure("Generated state contains unresolved object references; inspect it manually before setup/reset.");
                return;
            }
            GameObject referencedObject = reference is GameObject gameObject ? gameObject : (reference as Component)?.gameObject;
            if (referencedObject == null || reference.hideFlags != HideFlags.None || !IsAllowedSceneObject(referencedObject) || referencedObject == body.gameObject ||
                referencedObject.scene != body.gameObject.scene || !referencedObject.transform.IsChildOf(body.transform))
                throw new ToolFailure("Generated/controller references must belong strictly to this body's regular scene subtree; external, root, hidden and asset references are unsupported.");
            Transform root = referencedObject.transform;
            while (root.parent != body.transform) root = root.parent;
            if (!GeneratedRootNames.Contains(root.name)) throw new ToolFailure("A generated/controller reference points outside recognized generated containers. Inspect ownership manually.");
            if (property.name == "spriteShapeController" && (referencedObject.transform.parent != body.transform || referencedObject.name != "SoftBody_SpriteShape"))
                throw new ToolFailure("Externally assigned SpriteShape controllers are unsupported. Only the auto-generated direct SoftBody_SpriteShape child is allowed.");
        }

        private static void ValidateGeneratedChildren(SoftBody body)
        {
            var serialized = new SerializedObject(body);
            serialized.Update();
            var ownedObjects = new HashSet<GameObject>();
            foreach (string field in GeneratedReferenceFields) CollectReferencedObjects(FindProperty(serialized, field), ownedObjects);
            foreach (SoftBodyVisibilityProxy proxy in body.GetComponentsInChildren<SoftBodyVisibilityProxy>(true))
                if (!ownedObjects.Contains(proxy.gameObject))
                    throw new ToolFailure("A visibility proxy exists outside locally owned generated state. Core setup would remove it; inspect it manually first.");
            int inspected = 0;
            foreach (Transform root in body.transform)
            {
                if (!GeneratedRootNames.Contains(root.name)) continue;
                var stack = new Stack<Transform>();
                stack.Push(root);
                while (stack.Count > 0)
                {
                    Transform current = stack.Pop();
                    if (++inspected > MaximumGeneratedObjects) throw new ToolFailure("Generated subtree exceeds the safe 4096-object inspection limit.");
                    if (!ownedObjects.Contains(current.gameObject))
                        throw new ToolFailure("A generated-named object or child has no serialized ownership reference. Refusing to delete possible user content or orphaned state; inspect it manually.");
                    if (!IsAllowedSceneObject(current.gameObject) || PrefabUtility.IsPartOfPrefabInstance(current.gameObject))
                        throw new ToolFailure("Generated content contains hidden, prefab, or non-scene objects; manual cleanup is required.");
                    foreach (Component component in current.GetComponents<Component>())
                    {
                        if (component == null || component.hideFlags != HideFlags.None || !IsGeneratedComponent(component))
                            throw new ToolFailure("Generated content contains missing/custom components or user content; refusing destructive cleanup. Inspect it manually.");
                    }
                    for (int index = current.childCount - 1; index >= 0; index--) stack.Push(current.GetChild(index));
                }
            }
        }

        private static void CollectReferencedObjects(SerializedProperty property, HashSet<GameObject> objects)
        {
            if (property.isArray && property.propertyType != SerializedPropertyType.String)
            {
                if (property.arraySize > MaximumGeneratedObjects) throw new ToolFailure("Generated reference array exceeds the safe inspection limit.");
                for (int index = 0; index < property.arraySize; index++) CollectReferencedObjects(property.GetArrayElementAtIndex(index), objects);
                return;
            }
            Object reference = property.objectReferenceValue;
            GameObject target = reference as GameObject ?? (reference as Component)?.gameObject;
            if (target != null) objects.Add(target);
            if (objects.Count > MaximumGeneratedObjects) throw new ToolFailure("Generated ownership exceeds the safe inspection limit.");
        }

        private static bool IsGeneratedComponent(Component component)
        {
            return component is Transform || component is Rigidbody2D || component is CircleCollider2D || component is CapsuleCollider2D ||
                component is PolygonCollider2D || component is EdgeCollider2D || component is SpringJoint2D || component is DistanceJoint2D ||
                component is HingeJoint2D || component is MeshFilter || component is MeshRenderer || component is SpriteShapeController ||
                component is SpriteShapeRenderer || component is SoftBodyVisibilityProxy;
        }

        private static bool HasReferences(SerializedProperty property)
        {
            if (property.arraySize > MaximumGeneratedObjects) return true;
            for (int index = 0; index < property.arraySize; index++)
            {
                SerializedProperty element = property.GetArrayElementAtIndex(index);
                if (element.objectReferenceValue != null || element.objectReferenceEntityIdValue != default) return true;
            }
            return false;
        }

        private static bool HasGeneratedState(SoftBody body)
        {
            if (body.IsSetup) return true;
            foreach (Transform child in body.transform) if (GeneratedRootNames.Contains(child.name) || child.name == "SoftBody_Outline") return true;
            var serialized = new SerializedObject(body);
            serialized.Update();
            foreach (string field in GeneratedReferenceFields)
            {
                SerializedProperty property = FindProperty(serialized, field);
                if (property.isArray ? HasReferences(property) : property.objectReferenceValue != null || property.objectReferenceEntityIdValue != default) return true;
            }
            return HasReferences(FindProperty(serialized, "_boneRestContainers")) || HasReferences(FindProperty(serialized, "_boneLatticeRestContainers"));
        }

        private static JObject GeneratedCounts(SoftBody body)
        {
            int roots = 0;
            int objects = 0;
            var stack = new Stack<Transform>();
            foreach (Transform child in body.transform)
            {
                if (!GeneratedRootNames.Contains(child.name) && child.name != "SoftBody_Outline") continue;
                roots++;
                stack.Push(child);
            }
            while (stack.Count > 0 && objects < MaximumGeneratedObjects)
            {
                Transform current = stack.Pop();
                objects++;
                for (int index = 0; index < current.childCount; index++) stack.Push(current.GetChild(index));
            }
            return new JObject { ["directGeneratedContainers"] = roots, ["objectsInLocalGeneratedSubtrees"] = objects, ["truncated"] = stack.Count > 0 };
        }

        private static string AuthoringBlocker(GameObject target, bool adding)
        {
            if (!IsAllowedSceneObject(target)) return "Target must be an ordinary loaded-scene object, not an asset, prefab stage, preview scene, or hidden/DontSave engine object.";
            if (adding && target.GetComponent<SoftBody>() != null) return "Target already has a SpriteSoftBody2D component.";
            if (!adding && target.GetComponents<SoftBody>().Length != 1) return "Exactly one SpriteSoftBody2D component is required on the target.";
            for (Transform ancestor = target.transform.parent; ancestor != null; ancestor = ancestor.parent)
            {
                if (ancestor.GetComponent<SoftBody>() != null || IsGeneratedName(ancestor.name)) return "Nested soft bodies and targets inside generated content are unsupported.";
            }
            if (IsGeneratedName(target.name)) return "A generated-content name cannot be an authoring target.";
            int scanned = 0;
            var stack = new Stack<Transform>();
            for (int index = 0; index < target.transform.childCount; index++) stack.Push(target.transform.GetChild(index));
            while (stack.Count > 0)
            {
                Transform child = stack.Pop();
                if (++scanned > MaximumSceneObjects) return "Target subtree exceeds the safe authoring inspection limit.";
                if (child.GetComponent<SoftBody>() != null) return "Target contains a nested soft body; authoring/rebuild is unsupported.";
                for (int index = 0; index < child.childCount; index++) stack.Push(child.GetChild(index));
            }
            return null;
        }

        private static bool IsGeneratedName(string name)
        {
            return name.StartsWith("SoftBody_", StringComparison.Ordinal) || name.StartsWith("RestPoint_", StringComparison.Ordinal) ||
                name.StartsWith("SoftPoint_", StringComparison.Ordinal) || name.StartsWith("ChainLink_", StringComparison.Ordinal) ||
                name.StartsWith("LatticePoint_", StringComparison.Ordinal) || name.StartsWith("LatticeRest_", StringComparison.Ordinal) ||
                name.StartsWith("PhysicsPoint_", StringComparison.Ordinal);
        }

        private static void RequireAuthoringTarget(GameObject target, bool adding)
        {
            string blocker = AuthoringBlocker(target, adding);
            if (blocker != null) throw new ToolFailure(blocker);
            if (string.IsNullOrEmpty(target.scene.path)) throw new ToolFailure("Save this scene manually before using stable GlobalObjectId authoring tools. MCP never saves scenes.");
            if (adding && target.GetComponent<SpriteRenderer>() == null) throw new ToolFailure("The target needs an existing SpriteRenderer.");
            foreach (Component component in new Component[] { target.GetComponent<SpriteRenderer>(), target.GetComponent<Rigidbody2D>(), target.GetComponent<SoftBody>() })
                if (component != null && component.hideFlags != HideFlags.None) throw new ToolFailure("Hidden component targets are unsupported.");
        }

        private static bool IsRegularScene(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded || EditorSceneManager.IsPreviewScene(scene)) return false;
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            return stage == null || stage.scene != scene;
        }

        private static bool IsAllowedSceneObject(GameObject target)
        {
            if (target == null || EditorUtility.IsPersistent(target) || PrefabUtility.IsPartOfPrefabAsset(target) || !IsRegularScene(target.scene) ||
                PrefabStageUtility.GetPrefabStage(target) != null) return false;
            for (Transform current = target.transform; current != null; current = current.parent)
                if (current.hideFlags != HideFlags.None || current.gameObject.hideFlags != HideFlags.None) return false;
            return true;
        }

        private static GameObject ResolveGameObject(string id)
        {
            if (!GlobalObjectId.TryParse(id, out GlobalObjectId globalId)) throw new ToolFailure("targetId is not a valid Unity GlobalObjectId.");
            Object resolved = GlobalObjectId.GlobalObjectIdentifierToObjectSlow(globalId);
            if (resolved == null || EditorUtility.IsPersistent(resolved) || resolved.hideFlags != HideFlags.None) throw new ToolFailure("targetId does not resolve to an ordinary object in a loaded regular scene.");
            GameObject target = resolved is GameObject gameObject ? gameObject :
                resolved is SpriteRenderer renderer ? renderer.gameObject : resolved is SoftBody body ? body.gameObject : null;
            if (!IsAllowedSceneObject(target)) throw new ToolFailure("targetId must identify a GameObject, SpriteRenderer or SpriteSoftBody2D in a regular loaded scene.");
            if (string.IsNullOrEmpty(target.scene.path) || StableId(resolved).Type != JTokenType.String)
                throw new ToolFailure("The scene must be saved manually to obtain stable object IDs.");
            return target;
        }

        private static SoftBody ResolveBody(string id)
        {
            GameObject target = ResolveGameObject(id);
            SoftBody[] bodies = target.GetComponents<SoftBody>();
            if (bodies.Length != 1 || bodies[0].hideFlags != HideFlags.None) throw new ToolFailure("The target must contain exactly one ordinary SpriteSoftBody2D component.");
            return bodies[0];
        }

        private static Sprite ResolveSprite(string guid, string localId)
        {
            if (guid.Length != 32 || guid.Any(character => !Uri.IsHexDigit(character))) throw new ToolFailure("spriteGuid must contain exactly 32 hexadecimal characters.");
            if (!long.TryParse(localId, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long fileId) || fileId == 0 ||
                fileId.ToString(CultureInfo.InvariantCulture) != localId) throw new ToolFailure("spriteLocalFileId must be a canonical, nonzero signed 64-bit integer string.");
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(path)) throw new ToolFailure("The sprite GUID does not resolve to an existing asset.");
            Object[] assets = AssetDatabase.LoadAllAssetsAtPath(path);
            if (assets.Length > MaximumSubAssets) throw new ToolFailure("The asset has too many subassets for unambiguous bounded resolution.");
            Sprite match = null;
            int count = 0;
            foreach (Object asset in assets)
            {
                if (!(asset is Sprite sprite) || !AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string candidateGuid, out long candidateId) ||
                    !string.Equals(candidateGuid, guid, StringComparison.OrdinalIgnoreCase) || candidateId != fileId) continue;
                match = sprite;
                count++;
            }
            if (count != 1 || match == null || !EditorUtility.IsPersistent(match)) throw new ToolFailure("GUID/local file ID must identify exactly one existing persistent Sprite, not a texture or inferred first subasset.");
            return match;
        }

        private static Scene DestinationScene(JObject args)
        {
            if (PrefabStageUtility.GetCurrentPrefabStage() != null)
                throw new ToolFailure("Close the Prefab Stage before creating a scene body; MCP does not create temporary objects inside prefab stages.");
            Scene scene = SceneManager.GetActiveScene();
            if (args.Property("scenePath") != null)
            {
                string scenePath = RequiredString(args, "scenePath", MaximumPathLength);
                scene = default;
                int count = 0;
                for (int index = 0; index < SceneManager.sceneCount; index++)
                {
                    Scene candidate = SceneManager.GetSceneAt(index);
                    if (!IsRegularScene(candidate) || candidate.path != scenePath) continue;
                    scene = candidate;
                    count++;
                }
                if (count != 1) throw new ToolFailure("scenePath must identify exactly one already loaded regular scene.");
            }
            if (!IsRegularScene(scene) || string.IsNullOrEmpty(scene.path)) throw new ToolFailure("Creation requires a regular loaded scene that has been saved manually; no scene is opened or saved by MCP.");
            return scene;
        }

        private static void ValidateStoredSetting(SerializedProperty property, Setting setting)
        {
            RequirePropertyType(property, setting.Kind);
            // Serialized floats at a Range endpoint may round just outside its decimal double value.
            // Compare stored floats with float endpoints; incoming JSON still uses the strict schema bounds.
            if (setting.Kind == SettingKind.Number)
            {
                float value = property.floatValue;
                if (!Finite(value) || value < (float)setting.Minimum || value > (float)setting.Maximum)
                    throw new ToolFailure(setting.Name + " has an existing invalid/out-of-bounds value. Correct it before setup.");
                return;
            }
            if (setting.Kind == SettingKind.Vector2)
            {
                Vector2 value = property.vector2Value;
                if (!Finite(value.x) || !Finite(value.y) || value.x < (float)setting.Minimum || value.x > (float)setting.Maximum ||
                    value.y < (float)setting.Minimum || value.y > (float)setting.Maximum)
                    throw new ToolFailure(setting.Name + " has an existing invalid/out-of-bounds vector. Correct it before setup.");
                return;
            }
            ValidateSetting(ReadSetting(property, setting), setting);
        }

        private static void ValidateSetting(JToken value, Setting setting)
        {
            switch (setting.Kind)
            {
                case SettingKind.Boolean:
                    if (value == null || value.Type != JTokenType.Boolean) throw new ToolFailure(setting.Name + " must be a JSON boolean.");
                    break;
                case SettingKind.Integer:
                    if (value == null || value.Type != JTokenType.Integer) throw new ToolFailure(setting.Name + " must be a JSON integer, not a string or floating-point token.");
                    Numeric(value, setting.Minimum, setting.Maximum, setting.Name);
                    break;
                case SettingKind.Number: Numeric(value, setting.Minimum, setting.Maximum, setting.Name); break;
                case SettingKind.Enumeration:
                    if (value == null || value.Type != JTokenType.String || !setting.EnumNames.Contains((string)value, StringComparer.Ordinal))
                        throw new ToolFailure(setting.Name + " must be one of: " + string.Join(", ", setting.EnumNames));
                    break;
                case SettingKind.Vector2:
                    JObject vector = value as JObject;
                    if (vector == null) throw new ToolFailure(setting.Name + " must be an exact x/y object.");
                    RequireKeys(vector, "x", "y");
                    Numeric(vector["x"], setting.Minimum, setting.Maximum, setting.Name + ".x");
                    Numeric(vector["y"], setting.Minimum, setting.Maximum, setting.Name + ".y");
                    break;
            }
        }

        private static JToken ReadSetting(SerializedProperty property, Setting setting)
        {
            RequirePropertyType(property, setting.Kind);
            switch (setting.Kind)
            {
                case SettingKind.Boolean: return new JValue(property.boolValue);
                case SettingKind.Integer: return new JValue(property.intValue);
                case SettingKind.Number: return SafeFloat(property.floatValue);
                case SettingKind.Enumeration:
                    int index = property.enumValueIndex;
                    return index >= 0 && index < property.enumNames.Length ? new JValue(property.enumNames[index]) : JValue.CreateNull();
                case SettingKind.Vector2:
                    Vector2 vector = property.vector2Value;
                    return new JObject { ["x"] = SafeFloat(vector.x), ["y"] = SafeFloat(vector.y) };
                default: throw new ToolFailure("Unsupported settings schema.");
            }
        }

        private static void WriteSetting(SerializedProperty property, Setting setting, JToken value)
        {
            RequirePropertyType(property, setting.Kind);
            switch (setting.Kind)
            {
                case SettingKind.Boolean: property.boolValue = (bool)value; break;
                case SettingKind.Integer: property.intValue = checked((int)Numeric(value, setting.Minimum, setting.Maximum, setting.Name)); break;
                case SettingKind.Number: property.floatValue = (float)Numeric(value, setting.Minimum, setting.Maximum, setting.Name); break;
                case SettingKind.Vector2:
                    property.vector2Value = new Vector2((float)Numeric(value["x"], setting.Minimum, setting.Maximum, setting.Name),
                        (float)Numeric(value["y"], setting.Minimum, setting.Maximum, setting.Name)); break;
                case SettingKind.Enumeration:
                    int index = Array.IndexOf(property.enumNames, (string)value);
                    if (index < 0) throw new ToolFailure("The runtime enum no longer matches the MCP schema.");
                    property.enumValueIndex = index;
                    break;
            }
        }

        private static void RequirePropertyType(SerializedProperty property, SettingKind kind)
        {
            SerializedPropertyType expected = kind == SettingKind.Boolean ? SerializedPropertyType.Boolean :
                kind == SettingKind.Integer ? SerializedPropertyType.Integer : kind == SettingKind.Number ? SerializedPropertyType.Float :
                kind == SettingKind.Enumeration ? SerializedPropertyType.Enum : SerializedPropertyType.Vector2;
            if (property.propertyType != expected) throw new ToolFailure("Runtime serialized setting type does not match this MCP version: " + property.name);
        }

        private static SerializedProperty FindProperty(SerializedObject serialized, string name)
        {
            SerializedProperty property = serialized.FindProperty(name);
            if (property == null) throw new ToolFailure("Runtime serialized schema is incompatible with this MCP version: " + name);
            return property;
        }

        private static double Numeric(JToken value, double minimum, double maximum, string name)
        {
            if (value == null || (value.Type != JTokenType.Integer && value.Type != JTokenType.Float)) throw new ToolFailure(name + " must be a finite JSON number.");
            double number;
            try { number = value.Value<double>(); }
            catch (Exception) { throw new ToolFailure(name + " is outside the supported numeric range."); }
            if (double.IsNaN(number) || double.IsInfinity(number) || number < minimum || number > maximum)
                throw new ToolFailure(name + " must be finite and within " + minimum.ToString(CultureInfo.InvariantCulture) + ".." + maximum.ToString(CultureInfo.InvariantCulture) + ".");
            return number;
        }

        private static Vector3 ReadPosition(JToken value)
        {
            JObject position = value as JObject;
            if (position == null) throw new ToolFailure("position must be an exact x/y/z object.");
            RequireKeys(position, "x", "y", "z");
            return new Vector3((float)Numeric(position["x"], -MaximumWorldPosition, MaximumWorldPosition, "position.x"),
                (float)Numeric(position["y"], -MaximumWorldPosition, MaximumWorldPosition, "position.y"),
                (float)Numeric(position["z"], -MaximumWorldPosition, MaximumWorldPosition, "position.z"));
        }

        private static int OptionalInteger(JObject args, string name, int minimum, int maximum, int defaultValue)
        {
            JProperty property = args.Property(name);
            if (property == null) return defaultValue;
            if (property.Value.Type != JTokenType.Integer) throw new ToolFailure(name + " must be a JSON integer.");
            return checked((int)Numeric(property.Value, minimum, maximum, name));
        }

        private static string RequiredString(JObject args, string name, int maximumLength)
        {
            string value = OptionalString(args, name, maximumLength, null);
            if (string.IsNullOrEmpty(value)) throw new ToolFailure(name + " is required and must be a nonempty string.");
            return value;
        }

        private static string OptionalString(JObject args, string name, int maximumLength, string defaultValue)
        {
            JProperty property = args.Property(name);
            if (property == null) return defaultValue;
            if (property.Value.Type != JTokenType.String) throw new ToolFailure(name + " must be a string.");
            string value = (string)property.Value;
            if (value == null || value.Length > maximumLength || value.Any(char.IsControl)) throw new ToolFailure(name + " exceeds its length limit or contains control characters.");
            return value;
        }

        private static void RequireKeys(JObject args, params string[] allowed)
        {
            foreach (JProperty property in args.Properties())
                if (!allowed.Contains(property.Name, StringComparer.Ordinal)) throw new ToolFailure("Unknown argument key: " + Short(property.Name, MaximumNameLength));
        }

        private static bool EditorBusy()
        {
            return EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating;
        }

        private static void RequireWriteState()
        {
            if (!SoftBodyMcpWindow.AllowWrites) throw new ToolFailure("Scene writes are disabled. Enable Allow Writes manually in the SpriteSoftBody2D MCP window.");
            if (EditorBusy()) throw new ToolFailure("Scene writes are refused during Play Mode/transition, compilation or asset updating. Retry only when the editor is idle in Edit Mode.");
        }

        private static void Confirm(string action, GameObject target)
        {
            ConfirmDialog(Short(action, MaximumDialogActionLength) + "\nObject: " + DialogLabel(HierarchyPath(target.transform)) +
                "\nScene: " + DialogLabel(target.scene.path) + "\nID: " + (string)StableId(target));
        }

        private static void ConfirmDialog(string summary)
        {
            RequireWriteState();
            if (!EditorUtility.DisplayDialog("SpriteSoftBody2D MCP scene change", Short(summary, MaximumDialogSummaryLength), "Allow this request", "Refuse"))
                throw new ToolFailure("This scene-change request was refused in the editor confirmation dialog.");
            RequireWriteState();
        }

        private static int BeginUndo(string operation)
        {
            Undo.IncrementCurrentGroup();
            int group = Undo.GetCurrentGroup();
            Undo.SetCurrentGroupName(UndoLabel + ": " + operation);
            return group;
        }

        private static void Dirty(GameObject target, params Object[] changed)
        {
            foreach (Object item in changed)
            {
                if (item == null) continue;
                EditorUtility.SetDirty(item);
                if (PrefabUtility.IsPartOfPrefabInstance(item)) PrefabUtility.RecordPrefabInstancePropertyModifications(item);
            }
            EditorUtility.SetDirty(target);
            EditorSceneManager.MarkSceneDirty(target.scene);
        }

        private static void DirtyGenerated(SoftBody body)
        {
            if (body == null) return;
            Dirty(body.gameObject, body, body.GetComponent<SpriteRenderer>(), body.GetComponent<Rigidbody2D>());
            int count = 0;
            var stack = new Stack<Transform>();
            foreach (Transform child in body.transform) if (GeneratedRootNames.Contains(child.name)) stack.Push(child);
            while (stack.Count > 0 && count++ < MaximumGeneratedObjects)
            {
                Transform current = stack.Pop();
                EditorUtility.SetDirty(current.gameObject);
                foreach (Component component in current.GetComponents<Component>()) if (component != null) EditorUtility.SetDirty(component);
                for (int index = 0; index < current.childCount; index++) stack.Push(current.GetChild(index));
            }
        }

        private static JObject Describe(GameObject target)
        {
            return new JObject
            {
                ["objectId"] = StableId(target), ["name"] = Short(target.name, MaximumNameLength),
                ["hierarchyPath"] = HierarchyPath(target.transform),
                ["scene"] = new JObject { ["name"] = Short(target.scene.name, MaximumNameLength), ["path"] = Short(target.scene.path, MaximumPathLength) },
                ["addressable"] = !string.IsNullOrEmpty(target.scene.path),
                ["activeSelf"] = target.activeSelf, ["activeInHierarchy"] = target.activeInHierarchy
            };
        }

        private static JObject DescribeSprite(Sprite sprite)
        {
            if (sprite == null) return null;
            bool persistent = AssetDatabase.TryGetGUIDAndLocalFileIdentifier(sprite, out string guid, out long localId) && EditorUtility.IsPersistent(sprite);
            return new JObject
            {
                ["name"] = Short(sprite.name, MaximumNameLength), ["assetPath"] = Short(AssetDatabase.GetAssetPath(sprite), MaximumPathLength),
                ["guid"] = persistent ? guid : null,
                ["localFileId"] = persistent ? localId.ToString(CultureInfo.InvariantCulture) : null,
                ["persistent"] = persistent
            };
        }

        private static JToken StableId(Object target)
        {
            if (target == null) return JValue.CreateNull();
            GameObject gameObject = target as GameObject ?? (target as Component)?.gameObject;
            if (gameObject == null || string.IsNullOrEmpty(gameObject.scene.path)) return JValue.CreateNull();
            return new JValue(GlobalObjectId.GetGlobalObjectIdSlow(target).ToString());
        }

        private static string HierarchyPath(Transform target)
        {
            var names = new Stack<string>();
            int length = 0;
            while (target != null && length < MaximumPathLength)
            {
                string name = Short(target.name, MaximumNameLength);
                names.Push(name);
                length += name.Length + 1;
                target = target.parent;
            }
            return Short((target != null ? ".../" : string.Empty) + string.Join("/", names), MaximumPathLength);
        }

        private static string DialogLabel(string value)
        {
            return Short(new string((value ?? string.Empty).Select(character => char.IsControl(character) ? ' ' : character).ToArray()), MaximumDialogLabelLength);
        }

        private static string Short(string value, int maximumLength)
        {
            if (string.IsNullOrEmpty(value)) return string.Empty;
            return value.Length <= maximumLength ? value : value.Substring(0, maximumLength - 3) + "...";
        }

        private static bool Finite(float value) { return !float.IsNaN(value) && !float.IsInfinity(value); }
        private static JToken SafeFloat(float value) { return Finite(value) ? new JValue(value) : JValue.CreateNull(); }

        private static JObject Success(JObject data)
        {
            return new JObject
            {
                ["content"] = new JArray(new JObject { ["type"] = "text", ["text"] = data.ToString(Formatting.None) }),
                ["structuredContent"] = data, ["isError"] = false
            };
        }

        private static JObject Error(string message, bool nonUndoable = false)
        {
            var data = new JObject { ["error"] = Short(message, MaximumErrorLength) };
            if (nonUndoable) data["nonUndoable"] = true;
            return new JObject
            {
                ["content"] = new JArray(new JObject { ["type"] = "text", ["text"] = data.ToString(Formatting.None) }), ["isError"] = true
            };
        }
    }
}
#endif
