using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// The chosen seal's abilities on screen: two round buttons and a small badge for the one that needs no button
/// (Secelia's air leap, Tuf's crate throw), in a column above the speed dial. A dark clock runs out while an ability gets ready, a bright
/// ring while an escape is on. The first time, a line of help says which button and where to tap; it comes back in every level
/// until the player has done it once.
/// </summary>
public class SealHud : MonoBehaviour
{
    private const float GuideFor = 9f;              // seconds each line of help stays
    private const float GuideLow = 610f, GuideHigh = 1260f, GuideThrow = 1062f;     // high while she chooses underwater, so it does not cover her

    public static SealHud Instance { get; private set; }
    /// <summary>The line of help on screen, or "" (for the self-test).</summary>
    public string Guide { get { return guide != null && guide.gameObject.activeSelf ? guideText.text : ""; } }

    private class Slot
    {
        public Seals.AbilityInfo info;
        public RectTransform root;
        public CanvasGroup group;
        public Image icon, clock, ring;
        public TextMeshProUGUI seconds, count;
        public GameObject badge;
        public float shake;
        public Vector2 home;
    }

    private readonly List<Slot> slots = new List<Slot>(), buttons = new List<Slot>();   // from the bottom up
    private Seals.Ability[] mine;
    private Canvas canvas;
    private RectTransform guide;
    private Image guideIcon;
    private TextMeshProUGUI guideText;
    private string said = "";
    private float hideAt, startAt;

    private void Awake() { Instance = this; }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (canvas != null) Destroy(canvas.gameObject);
    }

    private void Start()
    {
        canvas = SealyUI.Screen("SealBar", 29);     // under the power-up list
        float up = SafeArea.BottomInset;
        mine = Seals.Find(Seals.Current).abilities;
        for (int i = mine.Length - 1; i >= 0; i--)
        {
            bool press = Seals.HasButton(mine[i]);
            var s = press ? Make(mine[i], new Vector2(112f, 372f + buttons.Count * 168f + up), 136f, true) : Make(mine[i], new Vector2(112f, 686f + up), 100f, false);
            slots.Add(s);
            if (press) buttons.Add(s);
        }

        var pill = SealyUI.Box(canvas.transform, "SealGuide", Vector2.zero, new Vector2(760f, 124f), new Color(0.05f, 0.1f, 0.25f, 0.88f));
        guide = pill.rectTransform;
        guide.anchorMin = guide.anchorMax = new Vector2(0.5f, 0f);
        guide.anchoredPosition = new Vector2(80f, GuideLow + up);
        guideIcon = SealyUI.Icon(guide, null, new Vector2(-315f, 0f), 104f);
        guideText = SealyUI.Label(guide, "", new Vector2(55f, 0f), 33f, Color.white, 610f);
        guide.gameObject.SetActive(false);
        startAt = Time.time + 2.9f;                 // after the level's title
    }

    private Slot Make(Seals.Ability a, Vector2 at, float size, bool press)
    {
        var s = new Slot { info = Seals.Find(a), home = at };
        s.root = SealyUI.Rect(canvas.transform, "Ability " + a, Vector2.zero, new Vector2(size, size));
        s.root.anchorMin = s.root.anchorMax = Vector2.zero;
        s.root.anchoredPosition = at;
        s.group = s.root.gameObject.AddComponent<CanvasGroup>();
        if (press)
        {
            var b = SealyUI.Button(s.root, "", Vector2.zero, new Vector2(size, size), s.info.colour, () => Tap(s), 30f, true);
            b.name = "AbilityButton " + a;
        }
        else SealyUI.Icon(s.root, SealyShapes.Circle, Vector2.zero, size).color = new Color(s.info.colour.r, s.info.colour.g, s.info.colour.b, 0.75f);
        s.icon = SealyUI.Icon(s.root, Seals.Icon(a), new Vector2(0f, 2f), size * 0.76f);
        s.clock = Dial(s.root, SealyShapes.Circle, size * 0.97f, new Color(0.03f, 0.07f, 0.18f, 0.68f));
        s.ring = Dial(s.root, SealyShapes.Ring, size * 1.2f, new Color(1f, 0.9f, 0.35f));
        s.seconds = SealyUI.Label(s.root, "", Vector2.zero, size * 0.36f, Color.white, size);
        var badge = SealyUI.Box(s.root, "Count", new Vector2(size * 0.36f, -size * 0.36f), new Vector2(60f, 46f), new Color(0.05f, 0.1f, 0.25f, 0.95f));
        s.count = SealyUI.Label(badge.transform, "", Vector2.zero, 28f, Color.white, 64f);
        s.badge = badge.gameObject;
        return s;
    }

    // A picture that empties like a clock.
    private static Image Dial(Transform parent, Sprite sprite, float size, Color colour)
    {
        var img = SealyUI.Icon(parent, sprite, Vector2.zero, size);
        img.type = Image.Type.Filled;
        img.fillMethod = Image.FillMethod.Radial360;
        img.fillOrigin = (int)Image.Origin360.Top;
        img.fillClockwise = false;
        img.color = colour;
        return img;
    }

    private void Tap(Slot s)
    {
        if (SealAbilities.Instance != null && SealAbilities.Instance.Activate(s.info.ability)) return;
        s.shake = 0.25f;     // not ready, or already on
        SealyHaptics.Tap(0.2f);
    }

    private void Update()
    {
        var play = SealAbilities.Instance;
        if (canvas == null || play == null) return;
        canvas.enabled = Time.timeScale > 0f;
        if (Input.GetKeyDown(KeyCode.Q)) Tap(buttons[1]);
        if (Input.GetKeyDown(KeyCode.R)) Tap(buttons[0]);

        Seals.Ability? next = Lesson.Teaches ?? Next();
        var cam = Camera.main;
        bool inAir = PlayerInAir;                   // also finds the player
        Vector2 her = cam != null && player != null ? (Vector2)cam.WorldToScreenPoint(player.transform.position) : new Vector2(-9999f, 0f);
        foreach (var s in slots)
        {
            // See-through while she swims behind it.
            float apart = Vector2.Distance(her, s.root.position) / Mathf.Max(0.01f, canvas.scaleFactor);
            s.group.alpha = Mathf.MoveTowards(s.group.alpha, apart < 125f ? 0.35f : 1f, Time.unscaledDeltaTime * 5f);
            var a = s.info.ability;
            float wait = play.Wait(a), left = play.Left(a);
            float full = Seals.Recharge(a), lasts = Seals.Value(a, Seals.Track.Longer);
            s.clock.fillAmount = full > 0f ? Mathf.Clamp01(wait / full) : 0f;
            s.ring.fillAmount = lasts > 0f ? Mathf.Clamp01(left / lasts) : 0f;
            s.seconds.text = wait > 0.05f ? Mathf.CeilToInt(wait).ToString() : "";
            s.icon.color = wait > 0f ? new Color(1f, 1f, 1f, 0.55f) : Color.white;
            int n = play.EscapesLeft(a);
            bool many = n > 1;
            if (s.badge.activeSelf != many) s.badge.SetActive(many);
            if (many) s.count.text = "x" + n;

            // The one to try next beats softly; a tap that did nothing shakes.
            bool call = next == a && wait <= 0f && left <= 0f && Time.time > startAt;
            s.root.localScale = Vector3.one * (left > 0f ? 1.08f : call ? 1f + 0.08f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 4f)) : 1f);
            s.shake = Mathf.Max(0f, s.shake - Time.unscaledDeltaTime);
            s.root.anchoredPosition = s.home + Vector2.right * (Mathf.Sin(s.shake * 60f) * 40f * s.shake);
        }
        Teach(play, next, inAir);
    }

    /// <summary>Where an ability's button is on the screen.</summary>
    public Vector3 ButtonPlace(Seals.Ability a)
    {
        var s = slots.Find(x => x.info.ability == a);
        return s != null ? s.root.position : Vector3.zero;
    }

    // Learn one thing at a time, in the order of the seal's list.
    private Seals.Ability? Next()
    {
        foreach (var a in mine) if (!Seals.Learned(a)) return a;
        return null;
    }

    private void Teach(SealAbilities play, Seals.Ability? next, bool inAir)
    {
        string say = "";
        Seals.Ability about = next ?? mine[0];
        if (Lesson.Level > 0) { }                   // the lesson says it itself
        else if (play.Choosing)
        {
            // Always said: time is slow and the player has to do something now.
            about = play.Throwing ? Seals.Ability.CrateThrow : inAir ? Seals.Ability.EscapeAir : Seals.Ability.EscapeWater;
            say = play.Throwing ? "TAP AN ENEMY TO THROW IT!" : "TAP WHERE TO JUMP!";
        }
        else if (next.HasValue && Time.time > startAt && !play.SlamShowing)
        {
            if (next == Seals.Ability.AirLeap) say = "Leap, then TAP ABOVE THE WATER: Secelia shoots there!";
            else if (next == Seals.Ability.BodySlam) say = "Tap this button: Tuf slams the water. The wave hits enemies near him!";
            else if (next == Seals.Ability.HeavyHit) say = play.Left(next.Value) > 0f ? "It is on! Hit an enemy with the ball." : "Tap this button: for a few seconds the ball hurts more!";
            else if (next == Seals.Ability.CrateThrow) say = "Let a crate touch Tuf. It does no damage, and you can THROW IT!";
            else if (play.Left(next.Value) > 0f) say = "It is on! If something hits you now, TAP WHERE TO JUMP.";
            else if (play.Wait(next.Value) <= 0f)
                say = next == Seals.Ability.EscapeAir ? "Tap this button, then leap. A hit in the air does no damage!" : "Tap this button in the water. Mines, bombs and crates do no damage!";
        }

        if (say != said)
        {
            said = say;
            hideAt = Time.unscaledTime + (play.Choosing ? 99f : GuideFor);
            if (say != "") { guideText.text = say; guideIcon.sprite = Seals.Icon(about); guideIcon.enabled = true; }
        }
        bool show = say != "" && Time.unscaledTime < hideAt && !(PowerMenu.Instance != null && PowerMenu.Instance.IsOpen);
        if (guide.gameObject.activeSelf != show) guide.gameObject.SetActive(show);
        if (show) guide.anchoredPosition = new Vector2(80f, (play.Choosing && !inAir ? (play.Throwing ? GuideThrow : GuideHigh) : GuideLow) + SafeArea.BottomInset);
        if (show) guide.localScale = Vector3.one * (play.Choosing ? 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 12f) : 1f);
    }

    private PlayerMovement player;
    private bool PlayerInAir { get { if (player == null) player = PlayerMovement.FindMain(); return player != null && player.InAir; } }
}
