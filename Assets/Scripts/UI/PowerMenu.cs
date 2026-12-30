using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The power-ups on screen during a level. Normally just one round POWER button in the bottom right corner.
/// Tap it: time slows down and the three power-ups taken into this level drop up out of it. Pick one (or tap anywhere else) and
/// they drop back down and time runs normally again. The list also closes by itself after a few seconds.
/// Running power-ups show as a ring with the seconds left above the button (the team's
/// "Value &amp; Timer Display UI" prefab, set in Resources/LevelArt).
/// </summary>
public class PowerMenu : MonoBehaviour
{
    public const float SlowTime = 0.12f;
    private const float OpenFor = 6f;               // real seconds before it closes by itself
    private const float Step = 148f, First = 180f;  // spacing of the list above the button

    public static PowerMenu Instance { get; private set; }
    public bool IsOpen { get; private set; }

    private class Row
    {
        public PowerUps.Info info;
        public RectTransform root;
        public CanvasGroup group;
        public Button button;
        public TextMeshProUGUI count, about;
        public Image icon;
    }

    private class Ring
    {
        public RectTransform root;
        public TimerManagerUI timer;
    }

    private readonly List<Row> rows = new List<Row>();
    private readonly Dictionary<PowerUps.Kind, Ring> rings = new Dictionary<PowerUps.Kind, Ring>();
    private Canvas canvas;
    private Image dim;
    private RectTransform main, corner;
    private TextMeshProUGUI total;
    private float shown;                            // 0 = closed, 1 = fully open
    private float closeAt, before = 1f;
    private float normalStep;                       // physics step before the slow-down
    private bool slowed;

    private void Awake() { Instance = this; }

    private void OnDestroy()
    {
        // Level changed while choosing: never leave the next level in slow motion.
        if (IsOpen && Time.timeScale > 0f) Time.timeScale = 1f;
        RestoreStep();
        if (Instance == this) Instance = null;
        if (canvas != null) Destroy(canvas.gameObject);
    }

    private void Start()
    {
        canvas = SealyUI.Screen("PowerBar", 30);

        // Dark see-through sheet behind the list; tapping it closes the list.
        dim = SealyUI.Box(canvas.transform, "Dim", Vector2.zero, Vector2.zero, new Color(0.02f, 0.06f, 0.15f, 0f));
        dim.sprite = null;
        dim.rectTransform.anchorMin = Vector2.zero;
        dim.rectTransform.anchorMax = Vector2.one;
        dim.rectTransform.sizeDelta = Vector2.zero;
        var away = dim.gameObject.AddComponent<Button>();
        away.transition = Selectable.Transition.None;
        away.onClick.AddListener(Close);
        dim.gameObject.SetActive(false);

        corner = SealyUI.Rect(canvas.transform, "Corner", Vector2.zero, Vector2.zero);
        corner.anchorMin = corner.anchorMax = new Vector2(1f, 0f);
        corner.anchoredPosition = new Vector2(-112f, 190f + SafeArea.BottomInset);   // above the energy bar

        foreach (var k in PowerUps.Taken) rows.Add(MakeRow(PowerUps.Find(k)));

        var b = SealyUI.Button(corner, "", Vector2.zero, new Vector2(156f, 156f), new Color(0.25f, 0.62f, 0.95f), Toggle, 30f, true);
        b.name = "PowerButton";
        main = (RectTransform)b.transform;
        SealyUI.Icon(main, Resources.Load<Sprite>("PowerUps/power"), new Vector2(0f, 6f), 92f);
        total = Badge(main, new Vector2(52f, -52f));
        corner.gameObject.SetActive(!Lesson.HidesPower);
        Layout();
    }

    private Row MakeRow(PowerUps.Info info)
    {
        var r = new Row { info = info };
        r.root = SealyUI.Rect(corner, "Power " + info.kind, Vector2.zero, Vector2.zero);
        r.group = r.root.gameObject.AddComponent<CanvasGroup>();

        // Name and what it does, on a dark strip left of the button (part of the tap area).
        var strip = SealyUI.Box(r.root, "Strip", new Vector2(-225f, 0f), new Vector2(400f, 112f), new Color(0.05f, 0.1f, 0.25f, 0.88f));
        strip.raycastTarget = true;
        var stripButton = strip.gameObject.AddComponent<Button>();
        stripButton.transition = Selectable.Transition.None;
        stripButton.onClick.AddListener(() => Pick(r));
        SealyUI.Label(strip.transform, info.name, new Vector2(-20f, 22f), 36f, Color.white, 340f);
        r.about = SealyUI.Label(strip.transform, info.about, new Vector2(-20f, -24f), 25f, new Color(0.75f, 0.9f, 1f), 340f);

        r.button = SealyUI.Button(r.root, "", Vector2.zero, new Vector2(132f, 132f), info.colour, () => Pick(r), 30f, true);
        r.icon = SealyUI.Icon(r.button.transform, PowerUps.Icon(info.kind), new Vector2(0f, 4f), 82f);
        r.count = Badge(r.button.transform, new Vector2(44f, -44f));
        return r;
    }

    private static TextMeshProUGUI Badge(Transform parent, Vector2 at)
    {
        var badge = SealyUI.Box(parent, "Count", at, new Vector2(58f, 48f), new Color(0.05f, 0.1f, 0.25f, 0.95f));
        return SealyUI.Label(badge.transform, "", Vector2.zero, 30f, Color.white, 64f);
    }

    // ------------------------------------------------------------------ open and close

    public void Toggle() { if (IsOpen) Close(); else Open(); }

    public void Open()
    {
        if (IsOpen || Time.timeScale <= 0f || Lesson.HidesPower) return;
        KickAim.Cancel();   // it slows time too: hand back normal speed first
        SealAbilities.Cancel();
        // A hit's short freeze (0.05) is not the game's real speed: go back to normal after it.
        before = Time.timeScale >= 0.4f ? Time.timeScale : 1f;
        normalStep = Time.fixedDeltaTime;
        slowed = true;
        SetSlow();
        IsOpen = true;
        closeAt = Time.unscaledTime + OpenFor;
        dim.gameObject.SetActive(true);
        GameAudio.Play("ui_open", 0.8f, 0f);
        SealyHaptics.Tap(0.4f);
    }

    /// <summary>The lesson: the list stays open until something is chosen.</summary>
    public void HoldOpen() { if (IsOpen) closeAt = Time.unscaledTime + OpenFor; }
    public Vector3 ButtonPlace { get { return main != null ? main.position : Vector3.zero; } }
    public Vector3 RowPlace(PowerUps.Kind k)
    {
        var r = rows.Find(x => x.info.kind == k);
        return r != null ? r.root.position : ButtonPlace;
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        dim.gameObject.SetActive(false);
        // Pause, a win or the boss intro may have stopped time meanwhile: then it is theirs to restart.
        if (Time.timeScale > 0f) Time.timeScale = before;
        RestoreStep();
    }

    // Physics takes smaller steps while time is slow, so everything still moves smoothly.
    private void SetSlow()
    {
        Time.timeScale = SlowTime;
        Time.fixedDeltaTime = normalStep * SlowTime;
    }

    private void RestoreStep()
    {
        if (!slowed) return;
        slowed = false;
        Time.fixedDeltaTime = normalStep;
    }

    private void Pick(Row r)
    {
        if (!IsOpen) return;
        if (PowerUps.Use(r.info.kind)) { Close(); return; }
        // None left, already running, or no enemy to dash at: shake it and stay open.
        r.root.anchoredPosition += new Vector2(18f, 0f);
        SealyHaptics.Tap(0.2f);
    }

    // ------------------------------------------------------------------ every frame

    private void Update()
    {
        if (canvas == null) return;
        if (Input.GetKeyDown(KeyCode.E)) Toggle();

        if (IsOpen)
        {
            if (Time.timeScale <= 0f || Time.unscaledTime > closeAt || PlayerManagerScript.Instance == null) Close();
            // A hit's freeze or an old slow-motion ended while choosing: stay slow.
            else if (!Mathf.Approximately(Time.timeScale, SlowTime)) SetSlow();
        }
        canvas.enabled = Time.timeScale > 0f;

        shown = Mathf.MoveTowards(shown, IsOpen ? 1f : 0f, Time.unscaledDeltaTime / (IsOpen ? 0.28f : 0.16f));
        Layout();
        Rings();
    }

    // Drops the list up out of the button (each one a little after the one below) and back down.
    private void Layout()
    {
        dim.color = new Color(0.02f, 0.06f, 0.15f, 0.45f * shown);
        int sum = 0;
        for (int i = 0; i < rows.Count; i++)
        {
            var r = rows[i];
            int n = PowerUps.UsesLeft(r.info.kind);
            sum += n;
            float k = Mathf.Clamp01(shown * 1.6f - 0.6f * i / rows.Count);
            float e = 1f - (1f - k) * (1f - k) * (1f - k);
            bool on = k > 0.01f;
            if (r.root.gameObject.activeSelf != on) r.root.gameObject.SetActive(on);
            if (!on) continue;
            var want = new Vector2(0f, (First + Step * i) * e);
            // x eases back after the "can't use" shake.
            r.root.anchoredPosition = new Vector2(Mathf.MoveTowards(r.root.anchoredPosition.x, 0f, 120f * Time.unscaledDeltaTime), want.y);
            r.root.localScale = Vector3.one * Mathf.Lerp(0.5f, 1f, e);
            r.group.alpha = e;
            r.group.blocksRaycasts = IsOpen && k > 0.6f;

            float left = PowerUps.Left(r.info.kind);
            bool ready = n > 0 && left <= 0f;
            r.count.text = n.ToString();
            r.about.text = left > 0f ? "ON: " + Mathf.CeilToInt(left) + "s left" : n > 0 ? r.info.about : SurvivalMode.IsRunning ? "used up: back soon" : "used up in this level";
            r.icon.color = ready ? Color.white : new Color(1f, 1f, 1f, 0.4f);
            r.group.alpha = e * (ready ? 1f : 0.7f);
        }
        if (total != null) total.text = sum.ToString();
        // The button leans over like a switch while the list is open.
        if (main != null) main.localRotation = Quaternion.Euler(0f, 0f, 20f * shown);
    }

    // One ring per running power-up, stacked above the button while the list is closed.
    private void Rings()
    {
        int slot = 0;
        foreach (var info in PowerUps.All)
        {
            float full = PowerUps.Duration(info.kind), left = PowerUps.Left(info.kind);
            Ring ring;
            rings.TryGetValue(info.kind, out ring);
            if (full <= 1f || left <= 0f)
            {
                if (ring != null) { Destroy(ring.root.gameObject); rings.Remove(info.kind); }
                continue;
            }
            if (ring == null)
            {
                ring = MakeRing(info);
                if (ring == null) return;
                rings[info.kind] = ring;
            }
            ring.root.gameObject.SetActive(shown < 0.05f);
            float pulse = left < 3f ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(left * Mathf.PI)) : 1f;   // beats in the last 3 s
            ring.root.localScale = Vector3.one * pulse;
            ring.root.anchoredPosition = new Vector2(0f, 188f + slot * 168f);
            ring.timer.SetCountdownDisplay(left, full);
            slot++;
        }
    }

    private Ring MakeRing(PowerUps.Info info)
    {
        var prefab = LevelArt.Get != null ? LevelArt.Get.timerRing : null;
        if (prefab == null) return null;
        var root = SealyUI.Rect(corner, "Timer " + info.kind, Vector2.zero, new Vector2(130f, 130f));
        var plate = SealyUI.Icon(root, SealyShapes.Circle, Vector2.zero, 104f);
        plate.color = new Color(0.05f, 0.1f, 0.25f, 0.75f);

        // The prefab is made for the game world (its parts are 0.02 in size): scale it up for the screen.
        var go = Instantiate(prefab, root);
        go.name = "Ring";
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition3D = Vector3.zero;
        rt.localRotation = Quaternion.identity;
        rt.localScale = Vector3.one * 66f;
        // Its other script (health-style values) would fight the timer over the same picture and text.
        var value = go.GetComponent<ValueDisplayUI>();
        if (value != null) value.enabled = false;
        foreach (var g in go.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;

        var text = go.GetComponentInChildren<TMP_Text>(true);
        if (text != null)
        {
            var theme = SealyUITheme.Current;
            if (theme != null && theme.font != null) text.font = theme.font;
            text.alignment = TextAlignmentOptions.Center;
            text.transform.localScale = Vector3.one * 0.0165f;
            text.transform.localPosition = new Vector3(0f, -0.92f, 0f);
            text.outlineWidth = 0.25f;
            text.outlineColor = new Color32(20, 24, 40, 255);
        }
        var icon = SealyUI.Icon(root, PowerUps.Icon(info.kind), new Vector2(0f, 4f), 62f);
        icon.transform.SetSiblingIndex(1);

        var timer = go.GetComponent<TimerManagerUI>();
        timer.ChangeUIColor(Color.Lerp(info.colour, Color.white, 0.15f));
        return new Ring { root = root, timer = timer };
    }
}
