using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Gives every level the colours of its world-map area (pond, outside the house, aquarium, Antarctica),
/// so the game picture is as bright as the cartoon buttons instead of grey and washed out.
/// The old brick background and side walls are swapped for light grey copies (Resources/LevelLook)
/// and coloured here. Nothing has to be set in the level scenes.
/// </summary>
public static class LevelLook
{
    public class Look
    {
        public Color background, wall, water, waterTop;
    }

    // One look per area, in the same order as LevelAreas.All.
    private static readonly Look[] Looks =
    {
        new Look { background = Cosmetics.Hex("8EE3C2"), wall = Cosmetics.Hex("4FB88A"), water = new Color(0.15f, 0.78f, 0.72f, 0.40f), waterTop = new Color(0.75f, 1f, 0.95f, 0.75f) }, // the pond
        new Look { background = Cosmetics.Hex("FFD39A"), wall = Cosmetics.Hex("E0955A"), water = new Color(0.3f, 0.82f, 0.95f, 0.3f), waterTop = new Color(0.8f, 0.96f, 1f, 0.75f) },    // outside the house
        new Look { background = Cosmetics.Hex("7CCFFF"), wall = Cosmetics.Hex("3C8FD6"), water = new Color(0.08f, 0.50f, 1f, 0.40f), waterTop = new Color(0.7f, 0.95f, 1f, 0.75f) },    // the aquarium
        new Look { background = Cosmetics.Hex("CDEBFF"), wall = Cosmetics.Hex("8FB8DD"), water = new Color(0.30f, 0.70f, 1f, 0.38f), waterTop = new Color(0.9f, 0.98f, 1f, 0.8f) },     // Antarctica
        new Look { background = Cosmetics.Hex("A6EDE6"), wall = Cosmetics.Hex("3FAFB8"), water = new Color(0.05f, 0.55f, 0.75f, 0.42f), waterTop = new Color(0.85f, 1f, 1f, 0.8f) },   // the wild sea
        new Look { background = Cosmetics.Hex("FFC9E4"), wall = Cosmetics.Hex("B07BE0"), water = new Color(0.45f, 0.75f, 1f, 0.32f), waterTop = new Color(0.9f, 0.95f, 1f, 0.75f) },   // toy town
        new Look { background = Cosmetics.Hex("4F8FD6"), wall = Cosmetics.Hex("23508F"), water = new Color(0.05f, 0.30f, 0.70f, 0.45f), waterTop = new Color(0.5f, 0.85f, 1f, 0.7f) },  // the deep sea
        new Look { background = Cosmetics.Hex("E8F1FF"), wall = Cosmetics.Hex("A7B8E8"), water = new Color(0.35f, 0.65f, 0.95f, 0.38f), waterTop = new Color(0.95f, 0.98f, 1f, 0.85f) }, // the north pole
    };

    private static Sprite background, wall;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Apply(scene);
        Apply(SceneManager.GetActiveScene());
    }

    /// <summary>Level number from a scene called GameLevel_C01_L07, or 0 for menus and test scenes.</summary>
    public static int LevelOf(Scene scene)
    {
        if (scene.name == SurvivalMode.SceneName) return 42;   // Survival uses the North Pole look
        var m = Regex.Match(scene.name, @"_L(\d+)$");
        return m.Success ? int.Parse(m.Groups[1].Value) : 0;
    }

    public static Look For(int level)
    {
        int i = LevelAreas.All.IndexOf(LevelAreas.Of(level));
        return Looks[Mathf.Clamp(i, 0, Looks.Length - 1)];
    }

    public static void Apply(Scene scene)
    {
        int level = LevelOf(scene);
        if (level <= 0 || !scene.isLoaded) return;
        var look = For(level);
        if (background == null) background = Resources.Load<Sprite>("LevelLook/level_bg_light");
        if (wall == null) wall = Resources.Load<Sprite>("LevelLook/level_wall_light");

        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>(true))
            {
                string sprite = sr.sprite != null ? sr.sprite.name : "";
                string name = sr.gameObject.name;
                if (sr.color.a < 0.05f) continue; // hidden helper sprites stay hidden

                if (sprite.StartsWith("Ice Well Background") || sprite == "level_bg_light")
                {
                    if (background != null) sr.sprite = background;
                    sr.color = look.background;
                }
                else if (sprite == "WashedOutStoneTiles" || sprite == "level_wall_light")
                {
                    if (wall != null) sr.sprite = wall;
                    sr.color = look.wall;
                }
                else if (name.StartsWith("WaterBody"))
                {
                    sr.color = look.water;
                }
                else if (name == "WaterSurface")
                {
                    sr.color = look.waterTop;
                }
            }
        }

        var cam = Camera.main;
        if (cam != null) cam.backgroundColor = look.wall;
    }
}
