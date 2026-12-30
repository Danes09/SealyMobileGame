using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Survival: an endless level (opened from the SURVIVAL button on the main menu).
/// There is no goal; a new wave starts every 30 seconds with tougher, faster penguins
/// (killed penguins come back, plus one more every 2 waves, up to 3 more). Each wave also drops a heart.
/// Every 5 waves the power-ups can be used again.
/// The best time and wave are saved and shown at the top.
/// </summary>
public class SurvivalMode : MonoBehaviour
{
    public const string SceneName = "GameLevel_Survival";
    public const int UnlockAfterLevel = 4;
    private const float WaveSeconds = 30f;
    private const string BestKey = "sealy.survival.bestSeconds", BestWaveKey = "sealy.survival.bestWave";

    private static SurvivalMode current;
    private float time;
    private int wave = 1;
    private TextMeshProUGUI waveLabel, bestLabel;
    private bool over;

    private const int RefillWaves = 5;

    public static bool IsRunning { get { return current != null; } }
    public static bool IsUnlocked { get { return LevelProgress.IsUnlocked(UnlockAfterLevel + 1); } }
    public static float BestSeconds { get { return PlayerPrefs.GetFloat(BestKey, 0f); } }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Begin(scene);
        Begin(SceneManager.GetActiveScene());
    }

    private static void Begin(Scene scene)
    {
        if (scene.name != SceneName || current != null) return;
        current = new GameObject("SurvivalMode").AddComponent<SurvivalMode>();
    }

    public static void Play()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(SceneName);
    }

    private void Start()
    {
        if (GameManagerScript.Instance != null) GameManagerScript.Instance.gameEndCondition = 0;
        foreach (var c in Object.FindObjectsByType<CameraControlScript>(FindObjectsSortMode.None)) c.holdPosition = true;
        KeepTemplates();
        nextSpawnCheck = Time.time + 4f;
        var canvas = SealyUI.Screen("SurvivalHUD", 20);
        var pill = SealyUI.Box(canvas.transform, "WavePill", new Vector2(0f, 700f), new Vector2(440f, 120f), new Color(0.05f, 0.1f, 0.25f, 0.75f));
        pill.raycastTarget = false;
        // Just under the pause button and the points, whatever the phone's height.
        pill.rectTransform.anchorMin = pill.rectTransform.anchorMax = new Vector2(0.5f, 1f);
        pill.rectTransform.anchoredPosition = new Vector2(0f, -210f - SafeArea.TopInset);
        var round = SealyUITheme.Current != null ? SealyUITheme.Current.ButtonFor(new Color(0.6f, 0.4f, 0.9f)) : null;
        if (round != null) { pill.sprite = round; pill.type = UnityEngine.UI.Image.Type.Sliced; pill.color = Color.white; pill.pixelsPerUnitMultiplier = round.rect.height / 120f; }
        waveLabel = SealyUI.Label(pill.transform, "", new Vector2(0f, 14f), 46f, Color.white, 420f);
        bestLabel = SealyUI.Label(pill.transform, "", new Vector2(0f, -32f), 28f, new Color(1f, 0.9f, 0.5f), 420f);
        Refresh();
        var cam = Camera.main;
        if (cam != null)
        {
            Juice.Hint(cam.transform.position + Vector3.up * 1.7f, "SURVIVAL", new Color(1f, 0.84f, 0.25f), 2.1f, 2.2f);
            Juice.Hint(cam.transform.position + Vector3.up * 0.75f, "HOW LONG CAN YOU LAST?", Color.white, 0.9f, 2.2f);
        }
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }

    private void Update()
    {
        if (over) return;
        time += Time.deltaTime;
        if (time >= wave * WaveSeconds) NextWave();
        TopUp();
        Refresh();
    }

    private void Refresh()
    {
        if (waveLabel == null) return;
        waveLabel.text = "WAVE " + wave + "   " + Clock(time);
        float best = BestSeconds;
        bestLabel.text = best > 0f ? "BEST " + Clock(best) + "  (WAVE " + PlayerPrefs.GetInt(BestWaveKey, 1) + ")" : "SURVIVE AS LONG AS YOU CAN";
    }

    private static string Clock(float seconds)
    {
        int s = Mathf.FloorToInt(seconds);
        return (s / 60) + ":" + (s % 60).ToString("00");
    }

    private void NextWave()
    {
        wave++;
        bool refill = wave % RefillWaves == 1;      // waves 6, 11, 16...
        if (refill) PowerUps.Refill();
        var cam = Camera.main;
        if (cam != null)
        {
            Juice.Hint(cam.transform.position + Vector3.up * 1.5f, "WAVE " + wave + "!", new Color(1f, 0.84f, 0.25f), 1.7f, 1.6f);
            if (refill) Juice.Hint(cam.transform.position + Vector3.up * 0.75f, "POWER-UPS ARE BACK!", new Color(0.45f, 1f, 0.55f), 0.9f, 1.6f);
            HealPickup.Drop(cam.transform.position + new Vector3(Random.Range(-1.5f, 1.5f), cam.orthographicSize - 1f, 0f));
        }
        GameAudio.Play("unlock", 0.8f, 0f);

    }

    // ---------------------------------------------------------------- penguins keep coming

    private readonly System.Collections.Generic.List<GameObject> templates = new System.Collections.Generic.List<GameObject>();
    private float nextSpawnCheck;

    /// <summary>Hidden copies of each penguin from the start of the run, used to send in new ones.</summary>
    private void KeepTemplates()
    {
        foreach (var e in Object.FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
        {
            if (e.IsBoss) continue;
            var mover = e.GetComponentInParent<EnemyMovementScript>();
            var root = mover != null ? mover.gameObject : e.gameObject;
            root.SetActive(false);
            var copy = Instantiate(root, root.transform.parent);
            root.SetActive(true);
            copy.name = root.name + " (survival copy)";
            templates.Add(copy);
        }
    }

    private int Alive()
    {
        int n = 0;
        foreach (var e in Object.FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
            if (!e.IsBoss && e.enemyHealth > 0f) n++;
        return n;
    }

    /// <summary>Every few seconds, tops the penguins up to this wave's number (start + 1 per 2 waves, up to +3).</summary>
    private void TopUp()
    {
        if (templates.Count == 0 || Time.time < nextSpawnCheck) return;
        nextSpawnCheck = Time.time + 2.5f;
        int want = templates.Count + Mathf.Min(wave / 2, 3);
        int missing = want - Alive();
        for (int i = 0; i < Mathf.Min(missing, 2); i++) SendPenguin();
    }

    private void SendPenguin()
    {
        var tpl = templates[Random.Range(0, templates.Count)];
        var go = Instantiate(tpl, tpl.transform.parent);
        go.name = "Penguin (wave " + wave + ")";
        float tough = Mathf.Min(Mathf.Pow(1.12f, wave - 1), 3f), fast = Mathf.Min(Mathf.Pow(1.06f, wave - 1), 1.6f);
        foreach (var e in go.GetComponentsInChildren<EnemyManagerScript>(true)) { e.enemyHealth = Mathf.Ceil(e.enemyHealth * tough); e.enemyArmorHP = Mathf.Ceil(e.enemyArmorHP * tough); }
        foreach (var m in go.GetComponentsInChildren<EnemyMovementScript>(true)) LevelRecipes.Scale(m, "movementSpeed", fast);
        go.SetActive(true);
        GameAudio.Play("splash", 0.7f, 0f);
    }

    /// <summary>The run goes on after an ad: the clock and waves start again from where they stopped.</summary>
    public static void Continue()
    {
        if (current != null) current.over = false;
    }

    /// <summary>Called when Sealy runs out of health: saves the best run.</summary>
    public static void Lost()
    {
        if (current == null || current.over) return;
        current.over = true;
        if (current.time > BestSeconds)
        {
            PlayerPrefs.SetFloat(BestKey, current.time);
            PlayerPrefs.SetInt(BestWaveKey, current.wave);
            PlayerPrefs.Save();
            if (current.bestLabel != null) current.bestLabel.text = "NEW BEST!  " + Clock(current.time);
        }
        if (current.waveLabel != null) current.waveLabel.text = "WAVE " + current.wave + "   " + Clock(current.time);
    }
}
