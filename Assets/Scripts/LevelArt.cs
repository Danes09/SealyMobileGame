using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Art from Sprites/New Sprites/Environment used at runtime (Resources/LevelArt):
///  * the snowy stone ledges dress the platforms of the ice levels (Antarctica, North Pole, Survival)
///    and make a ledge for a boss that has none under its feet;
///  * the crate-break frames play when a crate is smashed.
/// </summary>
[CreateAssetMenu(menuName = "Sealy/Level Art")]
public class LevelArt : ScriptableObject
{
    public Sprite snowLedge;
    public Sprite snowLedgeSmall;
    public Sprite[] crateBreak;
    /// <summary>The team's "Value & Timer Display UI" ring, used for running power-ups.</summary>
    public GameObject timerRing;

    private static LevelArt loaded;
    public static LevelArt Get { get { return loaded != null ? loaded : (loaded = Resources.Load<LevelArt>("LevelArt")); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Dress(scene);
        Dress(SceneManager.GetActiveScene());
    }

    public static bool IsIceLevel(string sceneName)
    {
        if (sceneName == SurvivalMode.SceneName) return true;
        int level = LevelProgress.LevelNumberOf(sceneName);
        var area = level > 0 ? LevelAreas.Of(level) : null;
        return area != null && area.style == 3;
    }

    // Snow on every platform of the ice levels.
    private static void Dress(Scene scene)
    {
        if (!scene.name.StartsWith("GameLevel") || !IsIceLevel(scene.name) || Get == null || Get.snowLedge == null) return;
        foreach (var c in Object.FindObjectsByType<Collider2D>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (c.isTrigger || !c.name.StartsWith("Platform") || c.transform.Find("SnowLedge") != null) continue;
            var sr = c.GetComponent<SpriteRenderer>();
            Bounds b = sr != null && sr.sprite != null ? sr.bounds : c.bounds;
            var snow = Ledge(c.transform, b, sr != null ? sr.sortingLayerID : 0, sr != null ? sr.sortingOrder + 1 : 2);
            if (sr != null) sr.enabled = false;
            snow.name = "SnowLedge";
        }
    }

    /// <summary>A snowy ledge picture covering the box b (in world units), as a child of parent.</summary>
    public static GameObject Ledge(Transform parent, Bounds b, int sortingLayer, int order)
    {
        var art = Get;
        float ratio = b.size.x / Mathf.Max(0.01f, b.size.y);
        var sprite = ratio < 4f && art.snowLedgeSmall != null ? art.snowLedgeSmall : art.snowLedge;
        var go = new GameObject("SnowLedge");
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingLayerID = sortingLayer;
        sr.sortingOrder = order;
        Vector3 size = sprite.bounds.size;
        // Keep the bricks from squashing flat: at least 60% of the picture's own height for this width.
        float h = Mathf.Max(b.size.y, b.size.x * size.y / size.x * 0.6f);
        go.transform.localScale = new Vector3(b.size.x / size.x, h / size.y, 1f);
        // Top of the picture (snow) at the top of the platform, a little proud of it.
        Vector3 centreOffset = Vector3.Scale(sprite.bounds.center, go.transform.localScale);
        go.transform.position = new Vector3(b.center.x, b.max.y + h * 0.08f - h * 0.5f, b.center.z) - centreOffset;
        if (parent != null) go.transform.SetParent(parent, true);
        return go;
    }

    /// <summary>Plays the crate-break frames at a smashed crate.</summary>
    public static void CrateBreak(Vector3 at, float size)
    {
        var art = Get;
        if (art == null || art.crateBreak == null || art.crateBreak.Length == 0) return;
        var fx = new GameObject("CrateBreak").AddComponent<CrateBreakFx>();
        fx.frames = art.crateBreak;
        fx.transform.position = at;
        float s = size / Mathf.Max(0.01f, art.crateBreak[0].bounds.size.x);
        fx.transform.localScale = Vector3.one * s;
    }

    private class CrateBreakFx : MonoBehaviour
    {
        public Sprite[] frames;
        private SpriteRenderer sr;
        private float started;
        private void Start() { sr = gameObject.AddComponent<SpriteRenderer>(); sr.sortingOrder = 30; started = Time.time; }
        private void Update()
        {
            int i = (int)((Time.time - started) / 0.045f);
            if (i >= frames.Length) { Destroy(gameObject); return; }
            sr.sprite = frames[i];
        }
    }
}
