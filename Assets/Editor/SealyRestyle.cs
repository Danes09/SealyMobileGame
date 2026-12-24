using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Gives every screen the same cartoon look: swaps the old flat buttons, cream panels, ribbons and icons
/// for the GUIPackCartoon ones, and makes text on the new blue panels white with an outline.
/// Runs over the menu, the HUD and panel prefabs, and every level scene.
/// </summary>
public static class SealyRestyle
{
    private const string Pack = "Assets/GUIPackCartoon/Demo/Sprites/";
    private const string Ico = Pack + "Icons/Icons Colored/";

    private static Dictionary<string, string> wide, square;
    private static HashSet<string> panels;
    private static Material outline;
    private static int swapped, texts;

    private static void Setup()
    {
        wide = new Dictionary<string, string>
        {
            { "UI/Sealy/btn_blue.png", Pack + "Buttons/Rectangles/Blue.png" },
            { "UI/Sealy/btn_green.png", Pack + "Buttons/Rectangles/Green.png" },
            { "UI/Sealy/btn_yellow.png", Pack + "Buttons/Rectangles/Yellow.png" },
            { "UI/Sealy/btn_red.png", Pack + "Buttons/Rectangles/Red.png" },
            { "UI/Sealy/btn_grey.png", Pack + "Buttons/Rectangles/Gray.png" },
            { "UI/Sealy/panel_card.png", Pack + "Backgrounds/Popup/Blue.png" },
            { "UI/Sealy/panel_ice.png", Pack + "Backgrounds/Popup/Blue.png" },
            { "Sprites/paperpanels/png/paper_panel_242_x_240.png", Pack + "Backgrounds/Popup/Blue.png" },
            { "Sprites/paperpanels/png/paper_panel_360_x_150.png", Pack + "Backgrounds/Popup/Blue.png" },
            { "UI/Sealy/ribbon_blue.png", Pack + "Backgrounds/Popup/Headline - Flag.png" },
            { "UI/Sealy/ribbon_gold.png", Pack + "Backgrounds/Popup/Headline - Flag.png" },
            { "UI/Sealy/ribbon_red.png", Pack + "Backgrounds/Popup/Headline - Flag.png" },
            { "UI/Sealy/icon_lock.png", Ico + "Lock - Key/Lock - Gold.png" },
            { "UI/Sealy/icon_gear.png", Ico + "Basic/Settings.png" },
            { "Asset imports/UI game collection/pngs/faceon_gold_coin.png", Ico + "Coins/Coin.png" },
            { "Asset imports/UI game collection/pngs/tilted_gold_coin.png", Ico + "Coins/Coin.png" },
            { "Asset imports/UI game collection/pngs/face_on_star.png", Ico + "Stars/Star Yellow.png" },
        };
        // Square-ish buttons (pause, level numbers) use the square pictures.
        square = new Dictionary<string, string>
        {
            { "UI/Sealy/btn_blue.png", Pack + "Buttons/Square/Blue.png" },
            { "UI/Sealy/btn_green.png", Pack + "Buttons/Square/Green.png" },
            { "UI/Sealy/btn_yellow.png", Pack + "Buttons/Square/Yellow.png" },
            { "UI/Sealy/btn_red.png", Pack + "Buttons/Square/Red.png" },
            { "UI/Sealy/btn_grey.png", Pack + "Buttons/Square/Gray.png" },
        };
        panels = new HashSet<string> { "UI/Sealy/panel_card.png", "UI/Sealy/panel_ice.png", "Sprites/paperpanels/png/paper_panel_242_x_240.png", "Sprites/paperpanels/png/paper_panel_360_x_150.png" };
        outline = AssetDatabase.LoadAssetAtPath<Material>("Assets/UI/Sealy/Fonts/Sealy SDF Outline.mat");
    }

    [MenuItem("Sealy Bounce/Setup/Restyle all UI (cartoon pack)")]
    public static void Run()
    {
        Setup();
        swapped = 0; texts = 0;

        // The shop and map use the game's own font too.
        var theme = AssetDatabase.LoadAssetAtPath<SealyUITheme>("Assets/Resources/SealyUITheme.asset");
        var config = AssetDatabase.LoadAssetAtPath<JuiceConfig>("Assets/Resources/SealyJuiceConfig.asset");
        if (theme != null && config != null) { theme.font = config.font; EditorUtility.SetDirty(theme); }

        foreach (var path in AssetDatabase.FindAssets("t:Prefab", new[] { "Assets/Prefabs" }).Select(AssetDatabase.GUIDToAssetPath))
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            int before = swapped + texts;
            Restyle(root.GetComponentsInChildren<Image>(true), root.GetComponentsInChildren<TMP_Text>(true), false);
            if (swapped + texts != before) { PrefabUtility.SaveAsPrefabAsset(root, path); Debug.Log("SEALY RESTYLE prefab " + path); }
            PrefabUtility.UnloadPrefabContents(root);
        }

        var scenes = new List<string> { "Assets/Scenes/MainMenuScene.unity" };
        for (int i = 1; i <= LevelInfo.Count; i++) scenes.Add("Assets/Scenes/GameLevel_C01_L" + i.ToString("00") + ".unity");
        foreach (var path in scenes)
        {
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            int before = swapped + texts;
            Restyle(Object.FindObjectsByType<Image>(FindObjectsInactive.Include), Object.FindObjectsByType<TMP_Text>(FindObjectsInactive.Include), true);
            if (path.Contains("MainMenu") && FixSettingsRow()) texts++;
            if (swapped + texts != before) { EditorSceneManager.SaveScene(scene); Debug.Log("SEALY RESTYLE scene " + path); }
        }
        AssetDatabase.SaveAssets();
        Debug.Log("SEALY RESTYLE done: " + swapped + " pictures, " + texts + " texts");
    }

    private static void Restyle(IEnumerable<Image> images, IEnumerable<TMP_Text> allTexts, bool skipPrefabParts)
    {
        var newPanels = new List<RectTransform>();
        foreach (var img in images)
        {
            if (img.sprite == null) continue;
            if (skipPrefabParts && PrefabUtility.IsPartOfPrefabInstance(img)) continue;
            string from = AssetDatabase.GetAssetPath(img.sprite).Replace("Assets/", "");
            string to;
            if (!wide.TryGetValue(from, out to)) continue;
            var rt = img.rectTransform;
            float w = Mathf.Abs(rt.rect.width), h = Mathf.Abs(rt.rect.height);
            bool isSquare = h > 1f && w / h < 1.35f;
            string sq;
            if (isSquare && square.TryGetValue(from, out sq)) to = sq;
            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(to);
            if (sprite == null) { Debug.LogWarning("SEALY RESTYLE missing " + to); continue; }

            Undo.RecordObject(img, "restyle");
            img.sprite = sprite;
            bool sliced = sprite.border != Vector4.zero;
            if (panels.Contains(from))
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = 2.2f;
                img.color = Color.white;
                newPanels.Add(rt);
            }
            else if (to.Contains("Headline"))
            {
                // The flag is wavy and taller than the old ribbon: give it its own shape.
                img.type = Image.Type.Simple;
                img.preserveAspect = false;
                float fw = Mathf.Min(w * 1.1f, 640f);
                rt.sizeDelta += new Vector2(fw - w, fw / (sprite.rect.width / sprite.rect.height) - h);
                img.color = from.Contains("red") ? new Color(1f, 0.62f, 0.6f) : Color.white;
            }
            else if (to.Contains("Icons"))
            {
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
            }
            else if (sliced)
            {
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = h > 1f ? sprite.rect.height / h : 1f;
                img.color = Color.white;
            }
            else
            {
                img.type = Image.Type.Simple;
                img.preserveAspect = false;
                img.color = Color.white;
            }
            EditorUtility.SetDirty(img);
            swapped++;
        }

        // On/off buttons swap their own pictures at runtime: point them at the new ones too.
        foreach (var img in images)
        {
            var toggle = img.GetComponentInParent<AudioToggle>(true);
            if (toggle == null || toggle.background != img) continue;
            if (skipPrefabParts && PrefabUtility.IsPartOfPrefabInstance(toggle)) continue;
            var rt = img.rectTransform;
            bool isSquare = rt.rect.height > 1f && rt.rect.width / rt.rect.height < 1.35f;
            Undo.RecordObject(toggle, "restyle toggle");
            toggle.onSprite = Swap(toggle.onSprite, isSquare);
            toggle.offSprite = Swap(toggle.offSprite, isSquare);
            EditorUtility.SetDirty(toggle);
        }

        // Dark text that sat on a cream panel now sits on blue: make it white with the game's outline.
        foreach (var t in allTexts)
        {
            if (skipPrefabParts && PrefabUtility.IsPartOfPrefabInstance(t)) continue;
            if (!newPanels.Any(p => t.transform.IsChildOf(p))) continue;
            Color c = t.color;
            float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            if (lum > 0.5f) continue;
            Undo.RecordObject(t, "restyle text");
            t.color = Color.white;
            if (outline != null && t.font != null && t.font.name.StartsWith("Sealy")) t.fontSharedMaterial = outline;
            EditorUtility.SetDirty(t);
            texts++;
        }
    }

    private static Sprite Swap(Sprite old, bool isSquare)
    {
        if (old == null) return null;
        string from = AssetDatabase.GetAssetPath(old).Replace("Assets/", "");
        string to;
        if (isSquare && square.TryGetValue(from, out to)) return AssetDatabase.LoadAssetAtPath<Sprite>(to) ?? old;
        if (wide.TryGetValue(from, out to)) return AssetDatabase.LoadAssetAtPath<Sprite>(to) ?? old;
        return old;
    }

    /// <summary>
    /// The menu's settings card: gives the VIBRATE button its own row (icon + label like MUSIC and SOUND)
    /// and makes the card taller so BACK sits below it.
    /// </summary>
    private static bool FixSettingsRow()
    {
        var toggles = Object.FindObjectsByType<AudioToggle>(FindObjectsInactive.Include);
        var vib = toggles.FirstOrDefault(t => t.kind == AudioToggle.Kind.Vibration);
        var sound = toggles.FirstOrDefault(t => t.kind == AudioToggle.Kind.Sound);
        var music = toggles.FirstOrDefault(t => t.kind == AudioToggle.Kind.Music);
        if (vib == null || sound == null || music == null) return false;
        var card = (RectTransform)sound.transform.parent;
        if (card.Find("VibrateRowLabel") != null) { Debug.Log("SEALY RESTYLE settings row already done"); return false; }
        var srt = (RectTransform)sound.transform;
        float step = srt.position.y - music.transform.position.y; // world units, negative = down
        float stepLocal = srt.anchoredPosition.y - ((RectTransform)music.transform).anchoredPosition.y;

        // Copy the SOUND row's label and icon (siblings on the same line as the sound button).
        foreach (Transform child in card.Cast<Transform>().ToList())
        {
            if (child == sound.transform || child == vib.transform) continue;
            if (Mathf.Abs(child.position.y - srt.position.y) > Mathf.Abs(step) * 0.4f) continue;
            var copy = Object.Instantiate(child.gameObject, card);
            copy.transform.position = child.position + new Vector3(0f, step, 0f);
            var text = copy.GetComponentInChildren<TMP_Text>(true);
            if (text != null) { text.text = "VIBRATE"; copy.name = "VibrateRowLabel"; }
            else
            {
                copy.name = "VibrateRowIcon";
                var img = copy.GetComponentInChildren<Image>(true);
                var phone = AssetDatabase.LoadAssetAtPath<Sprite>(Ico + "Media/Mobile.png");
                if (img != null && phone != null) { img.sprite = phone; img.preserveAspect = true; img.color = Color.white; }
            }
        }
        vib.transform.position = srt.position + new Vector3(0f, step, 0f);

        // Everything below the sound row moves down one row, and the card grows to fit.
        foreach (Transform child in card)
        {
            if (child == vib.transform || child.name.StartsWith("VibrateRow")) continue;
            if (child.position.y < srt.position.y - Mathf.Abs(step) * 0.4f) child.position += new Vector3(0f, step, 0f);
        }
        var kids = card.Cast<Transform>().Select(c => new { c, pos = c.position }).ToList();
        card.sizeDelta += new Vector2(0f, Mathf.Abs(stepLocal));
        card.anchoredPosition += new Vector2(0f, -Mathf.Abs(stepLocal) * (1f - card.pivot.y));
        foreach (var k in kids) k.c.position = k.pos; // keep children where they were placed
        Debug.Log("SEALY RESTYLE settings: VIBRATE row added, card +" + Mathf.Abs(stepLocal));
        return true;
    }

    /// <summary>Lifts the settings card's BACK button inside the card.</summary>
    public static void NudgeBackBatch()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity", OpenSceneMode.Single);
        var vib = Object.FindObjectsByType<AudioToggle>(FindObjectsInactive.Include).FirstOrDefault(t => t.kind == AudioToggle.Kind.Vibration);
        if (vib != null)
        {
            var card = vib.transform.parent;
            foreach (var b in card.GetComponentsInChildren<Button>(true))
            {
                var label = b.GetComponentInChildren<TMP_Text>(true);
                if (label == null || label.text.Trim().ToUpper() != "BACK") continue;
                var rt = (RectTransform)b.transform;
                rt.anchoredPosition += new Vector2(0f, 70f);
                EditorUtility.SetDirty(rt);
                Debug.Log("SEALY RESTYLE BACK lifted to " + rt.anchoredPosition);
            }
            EditorSceneManager.SaveScene(scene);
        }
        EditorApplication.Exit(0);
    }

    public static void RunBatch()
    {
        Run();
        EditorApplication.Exit(0);
    }
}
