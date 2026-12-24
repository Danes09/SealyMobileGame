using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hooks up the GUIPackCartoon pack: makes Resources/SealyUITheme (buttons, panels, font, icons for the
/// shop, world map and ad screens) and adds a VIBRATE on/off button next to the sound buttons.
/// </summary>
public static class SealyUIPackSetup
{
    private const string Root = "Assets/GUIPackCartoon/Demo/";
    private const string Icons = Root + "Sprites/Icons/Icons Colored/";

    [MenuItem("Sealy Bounce/Setup/Use cartoon UI pack")]
    public static void Run()
    {
        const string path = "Assets/Resources/SealyUITheme.asset";
        var theme = AssetDatabase.LoadAssetAtPath<SealyUITheme>(path);
        if (theme == null) { theme = ScriptableObject.CreateInstance<SealyUITheme>(); AssetDatabase.CreateAsset(theme, path); }

        theme.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(Root + "Fonts/LilitaOne - Regular SDF.asset");
        string[] names = { "Blue", "Green", "Orange", "Purple", "Red", "Gray", "Yellow", "Teal" };
        theme.buttonColours = new[]
        {
            new Color(0.25f, 0.62f, 0.95f), new Color(0.33f, 0.78f, 0.36f), new Color(1f, 0.6f, 0.2f), new Color(0.6f, 0.42f, 0.95f),
            new Color(0.95f, 0.35f, 0.35f), new Color(0.55f, 0.58f, 0.65f), new Color(1f, 0.85f, 0.3f), new Color(0.3f, 0.8f, 0.8f),
        };
        theme.buttons = names.Select(n => Sprite(Root + "Sprites/Buttons/Rectangles/" + n + ".png")).ToArray();
        theme.circles = names.Select(n => Sprite(Root + "Sprites/Buttons/Circles/" + n + ".png")).ToArray();
        theme.panel = Sprite(Root + "Sprites/Backgrounds/Popup/Blue.png");
        theme.headline = Sprite(Root + "Sprites/Backgrounds/Popup/Headline - Flag.png");
        theme.coin = Sprite(Icons + "Coins/Coin.png");
        theme.coinBag = Sprite(Icons + "Coins/Coins - Bag.png");
        theme.coinPile = Sprite(Icons + "Coins/Coins x4.png");
        theme.coinChest = Sprite(Icons + "Coins/Coins - Chest.png");
        theme.lockIcon = Sprite(Icons + "Lock - Key/Lock - Gold.png");
        theme.star = Sprite(Icons + "Stars/Star Yellow.png");
        theme.heart = Sprite(Icons + "Heart - Health/Heart - Red.png");
        theme.adIcon = Sprite(Icons + "Media/Mobile.png");
        theme.close = Sprite(Icons + "Basic/Cancel.png");
        EditorUtility.SetDirty(theme);
        AssetDatabase.SaveAssets();
        Debug.Log("SEALY UI: theme set, " + theme.buttons.Count(b => b != null) + " buttons, font " + (theme.font != null));

        // VIBRATE button next to the sound button, in the main menu and in the in-game HUD.
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/MainMenuScene.unity", OpenSceneMode.Single);
        if (AddVibrationToggle(Object.FindObjectsByType<AudioToggle>(FindObjectsInactive.Include, FindObjectsSortMode.None), theme)) EditorSceneManager.SaveScene(scene);
        const string hud = "Assets/Prefabs/SceneSetup/SealyHUD.prefab";
        var root = PrefabUtility.LoadPrefabContents(hud);
        if (AddVibrationToggle(root.GetComponentsInChildren<AudioToggle>(true), theme)) PrefabUtility.SaveAsPrefabAsset(root, hud);
        PrefabUtility.UnloadPrefabContents(root);
        AssetDatabase.SaveAssets();
    }

    private static bool AddVibrationToggle(AudioToggle[] toggles, SealyUITheme theme)
    {
        if (toggles.Any(t => t.kind == AudioToggle.Kind.Vibration)) { Debug.Log("SEALY UI: vibration toggle already there"); return false; }
        var sound = toggles.FirstOrDefault(t => t.kind == AudioToggle.Kind.Sound);
        var music = toggles.FirstOrDefault(t => t.kind == AudioToggle.Kind.Music);
        if (sound == null) { Debug.LogWarning("SEALY UI: no sound toggle found"); return false; }
        var copy = Object.Instantiate(sound.gameObject, sound.transform.parent);
        copy.name = "VibrationToggle";
        copy.transform.SetSiblingIndex(sound.transform.GetSiblingIndex() + 1);
        var toggle = copy.GetComponent<AudioToggle>();
        toggle.kind = AudioToggle.Kind.Vibration;
        var rt = (RectTransform)copy.transform;
        var srt = (RectTransform)sound.transform;
        // Same step as music -> sound, so it lines up with them (a layout group overrides this anyway).
        Vector2 step = music != null ? srt.anchoredPosition - ((RectTransform)music.transform).anchoredPosition : new Vector2(0f, -srt.rect.height - 20f);
        if (step.sqrMagnitude < 1f) step = new Vector2(0f, -srt.rect.height - 20f);
        rt.anchoredPosition = srt.anchoredPosition + step;
        var icon = toggle.icon as Image;
        if (icon != null && theme.adIcon != null) { icon.sprite = theme.adIcon; icon.preserveAspect = true; }
        foreach (var text in copy.GetComponentsInChildren<TMP_Text>(true))
        {
            if (text == toggle.label) continue;
            string up = text.text.ToUpperInvariant();
            if (up.Contains("SOUND") || up.Contains("SFX") || up.Contains("EFFECT")) text.text = "VIBRATE";
        }
        Debug.Log("SEALY UI: vibration toggle added at " + rt.anchoredPosition + " under " + copy.transform.parent.name);
        return true;
    }

    private static Sprite Sprite(string path)
    {
        var s = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (s == null) Debug.LogWarning("SEALY UI: missing sprite " + path);
        return s;
    }

    public static void RunBatch()
    {
        Run();
        EditorApplication.Exit(0);
    }
}
