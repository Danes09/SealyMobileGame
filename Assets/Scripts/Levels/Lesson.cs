using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Levels 1-4 teach the game, one new thing each:
///   1 FIRST LEAP        swim and leap (stars, no ball yet)
///   2 TAKE AIM          the slow-motion aim: stars only the ball can reach; at first the ball waits in a bubble
///   3 POWER UP          the POWER button: MULTI-BALL, then SHIELD, against falling crates
///   4 SECELIA'S TRICKS  Secelia is lent for this level: air leap, quick escape in the air and in the water
/// A short line under the counter says what to do and a hand shows where. Time waits until the player has done it, and
/// nobody loses: health and energy never run out. Seal and power-ups of a lesson are only lent; the saved choice stays.
/// The scenes hold the place and Sealy; what happens in them is put together here.
/// </summary>
public class Lesson : MonoBehaviour
{
    public const int Last = 4;
    public const int Crates = 8, CratesBeforeShield = 3;      // level 3
    private const float TitleTime = 2.8f;                     // the level's name is shown first
    private const float BubbleAgain = 1.6f;                   // seconds after a miss before the ball is back in its bubble

    public static Lesson Instance { get; private set; }

    // ------------------------------------------------------------------ what a lesson changes in other scripts

    private static int seenScene = -2, seenLevel;

    /// <summary>1-4 while a lesson is played, else 0.</summary>
    public static int Level
    {
        get
        {
            var scene = SceneManager.GetActiveScene();        // asked for every frame: the name is read once per scene
            if (scene.buildIndex != seenScene)
            {
                seenScene = scene.buildIndex;
                int n = LevelProgress.LevelNumberOf(scene.name);
                seenLevel = n <= Last ? n : 0;
            }
            return seenLevel;
        }
    }

    private static readonly PowerUps.Kind[] LentPowers = { PowerUps.Kind.Shield, PowerUps.Kind.MultiBall, PowerUps.Kind.Heal };

    /// <summary>The seal every lesson is made for, or null outside the lessons.</summary>
    public static Seals.Kind? Seal { get { return Level == 0 ? (Seals.Kind?)null : Level == 4 ? Seals.Kind.Secelia : Seals.Kind.Sealy; } }
    public static PowerUps.Kind[] Powers { get { return Level == 3 ? LentPowers : null; } }
    public static bool HidesPower { get { return Level == 1 || Level == 2 || Level == 4; } }
    /// <summary>The slow-motion aim: on in its own lesson whatever the setting is, off where it is not explained yet.</summary>
    public static KickAim.Mode? Aim { get { return Level == 2 ? KickAim.Mode.Air : Level == 1 || Level == 4 ? KickAim.Mode.Off : (KickAim.Mode?)null; } }
    public static float MoreReach { get { return Level == 2 ? 0.5f : 0f; } }
    /// <summary>The ability to try now, so its button beats.</summary>
    public static Seals.Ability? Teaches
    {
        get
        {
            if (Level != 4 || Instance == null || Instance.stars == null) return null;
            int i = Instance.stars.Next;
            return i < 2 ? Seals.Ability.AirLeap : i == 2 ? Seals.Ability.EscapeAir : Seals.Ability.EscapeWater;
        }
    }

    // ------------------------------------------------------------------ putting the level together

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Hook()
    {
        SceneManager.sceneLoaded += (scene, mode) => Begin(scene);
        Begin(SceneManager.GetActiveScene());
    }

    private static void Begin(Scene scene)
    {
        int n = LevelProgress.LevelNumberOf(scene.name);
        if (n < 1 || n > Last || Instance != null) return;
        new GameObject("Lesson").AddComponent<Lesson>().Build(n);
    }

    private static StarCourse.Star Star(float x, float y, bool byBall = false, float slide = 0f, bool waits = false)
    {
        return new StarCourse.Star { offset = new Vector2(x, y), byBall = byBall, slide = slide, waits = waits };
    }

    private int level;
    private StarCourse stars;
    private ObjectSpawner spawner;
    private BouncingBall ball;
    private Rigidbody2D ballBody;
    private PlayerMovement sealy;

    private void Awake() { Instance = this; }

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
        if (canvas != null) Destroy(canvas.gameObject);
    }

    private void Build(int n)
    {
        level = n;
        stars = FindFirstObjectByType<StarCourse>(FindObjectsInactive.Include);
        // Every penguin has a spawner of its own (they are hidden here); the one called Spawner is this pond's.
        // It only lends its crate: where and when crates fall is decided here.
        foreach (var s in FindObjectsByType<ObjectSpawner>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            s.enabled = false;                                 // crates fall when the lesson says so
            if (!s.name.StartsWith("Spawner")) continue;
            spawner = s;
            s.gameObject.SetActive(false);
        }
        ball = FindFirstObjectByType<BouncingBall>();
        if (ball != null) ballBody = ball.GetComponent<Rigidbody2D>();
        var steps = FindFirstObjectByType<CameraControlScript>();
        if (steps != null) steps.levelLayers.Clear();          // one floor only

        if (level == 1 || level == 4) { if (ball != null) ball.gameObject.SetActive(false); }
        if (level == 3)
        {
            if (stars != null) stars.enabled = false;
            stars = null;
            FindFirstObjectByType<GameManagerScript>().gameEndCondition = Crates;
            return;
        }

        if (stars == null) stars = new GameObject("StarCourse").AddComponent<StarCourse>();
        stars.oneAtATime = true;
        if (level == 1) stars.stars = new[] { Star(-1.6f, -2f), Star(-1f, 0.5f), Star(1.2f, 0.9f), Star(0f, 1.2f) };
        else if (level == 2) stars.stars = new[] { Star(-1.2f, 2.9f, true), Star(1.4f, 2.4f, true), Star(1.7f, 3.2f, true), Star(0f, 3f, true, 1.5f) };
        else stars.stars = new[] { Star(1.2f, 3f), Star(-1.3f, 3.1f), Star(0f, 0f, false, 0f, true), Star(0f, 0f, false, 0f, true) };
    }

    // ------------------------------------------------------------------ every frame

    private int points;
    private bool Open { get { return Time.timeSinceLevelLoad > TitleTime; } }
    private static float Middle { get { Rect r; return PlayArea.TryGet(out r) ? r.center.x : 0f; } }
    private static float Water { get { float y; PlayArea.TryWaterTop(out y); return y; } }

    private void Update()
    {
        if (sealy == null) sealy = PlayerMovement.FindMain();
        var player = PlayerManagerScript.Instance;
        var game = GameManagerScript.Instance;
        if (canvas == null) MakeGuide();
        bool play = sealy != null && player != null && game != null && Time.timeScale > 0f && !TapReceiver.gameInputBlocked;
        Say(null, null);
        Point(Hand.None, Vector3.zero);
        if (play)
        {
            points = game.playerGameEndPoints;
            // Nobody loses a lesson.
            if (player.MaxHealth > 0f) player.playerHealth = Mathf.Max(player.playerHealth, player.MaxHealth * 0.25f);
            if (player.MaxEnergy > 0f) player.playerEnergy = Mathf.Max(player.playerEnergy, player.MaxEnergy * 0.3f);
            switch (level)
            {
                case 1: Swim(); break;
                case 2: TakeAim(); break;
                case 3: PowerUp(); break;
                case 4: Tricks(); break;
            }
        }
        ShowGuide(play);
    }

    private static Sprite Pic(string path) { return Resources.Load<Sprite>(path); }
    private static Vector3 OnScreen(Vector3 world) { var cam = Camera.main; return cam != null ? cam.WorldToScreenPoint(world) : Vector3.zero; }

    // ------------------------------------------------------------------ 1: swim and leap

    private void Swim()
    {
        if (!Open || stars.Next >= stars.Total) return;
        Vector2 to = stars.StarPosition(stars.Next) - sealy.transform.position;
        switch (stars.Next)
        {
            case 0: Say("Hold and drag to swim. Touch the star!", Seals.Picture(Seals.Kind.Sealy)); break;
            case 1: Say("Swim UP fast and LEAP!", Seals.Picture(Seals.Kind.Sealy)); to = Vector2.up; break;
            case 2: Say("Again! Start right below the star.", Seals.Picture(Seals.Kind.Sealy)); to = new Vector2(Mathf.Abs(to.x) > 0.5f ? to.x : 0f, to.y); break;
            default: Say("One more, a little higher!", Seals.Picture(Seals.Kind.Sealy)); to = Vector2.up; break;
        }
        if (stars.Next <= 2 && !sealy.InAir) Point(Hand.Drag, to);
    }

    // ------------------------------------------------------------------ 2: slow-motion aim

    private static readonly Vector2[] BubbleSpots = { new Vector2(0f, 1.3f), new Vector2(-0.9f, 1.3f) };
    private SpriteRenderer bubble, bubbleRim;
    private bool bubbled, aimed;
    private float gravity, poppedAt = -9f;
    private int kicksBefore = -1;

    /// <summary>The ball is held still in its bubble (level 2, the first two stars).</summary>
    public bool Bubbled { get { return bubbled; } }

    private void TakeAim()
    {
        var aim = KickAim.Instance;
        if (aim == null || ball == null || stars.Next >= stars.Total) { Pop(false); return; }
        if (kicksBefore < 0) kicksBefore = KickAim.Kicks;
        aimed = KickAim.Kicks > kicksBefore;
        bool early = stars.Next < BubbleSpots.Length;
        if (aim.Aiming)
        {
            Pop(false);                                        // from here on the ball flies as always
            if (!aimed) aim.HoldTime();                        // the first time it waits for the tap
            Say(aimed ? "TAP THE STAR!" : "Time slows down. TAP THE STAR!", Pic("PowerUps/aim"));
            if (!aim.HasTarget) Point(Hand.Tap, OnScreen(stars.StarPosition(stars.Next)));
            return;
        }
        if (early && !bubbled && Time.time > poppedAt + BubbleAgain && ball.IsLoose) Blow();
        if (!Open) return;
        if (stars.Next == 0) Say("Only the BALL can reach this star. Leap at the ball!", Pic("PowerUps/aim"));
        else if (stars.Next == 1) Say("Leap at the ball, then tap the star.", Pic("PowerUps/aim"));
        else if (stars.Next == 2) Say("No bubble now. Leap when the ball comes down!", Pic("PowerUps/aim"));
        else Say("Last one moves. Leap, wait, tap!", Pic("PowerUps/aim"));
        if (early && !sealy.InAir)
        {
            float side = ball.transform.position.x - sealy.transform.position.x;
            Point(Hand.Drag, Mathf.Abs(side) > 0.7f ? new Vector2(side, 0f) : Vector2.up);
        }
    }

    private void Blow()
    {
        bubbled = ball.Held = true;
        gravity = ballBody.gravityScale;
        ballBody.gravityScale = 0f;
        ballBody.linearVelocity = Vector2.zero;
        ballBody.angularVelocity = 0f;
        if (bubble == null)
        {
            bubble = new GameObject("Ball Bubble").AddComponent<SpriteRenderer>();
            bubble.sprite = SealyShapes.Circle;
            bubble.color = new Color(0.8f, 0.97f, 1f, 0.3f);
            bubble.sortingOrder = 474;
            bubbleRim = new GameObject("Rim").AddComponent<SpriteRenderer>();
            bubbleRim.transform.SetParent(bubble.transform, false);
            bubbleRim.sprite = SealyShapes.Ring;
            bubbleRim.color = new Color(1f, 1f, 1f, 0.85f);
            bubbleRim.sortingOrder = 475;
        }
        bubble.gameObject.SetActive(true);
    }

    private void Pop(bool byHit)
    {
        if (!bubbled) return;
        bubbled = ball.Held = false;
        poppedAt = Time.time;
        ballBody.gravityScale = gravity;
        if (!byHit) ballBody.linearVelocity = Vector2.zero;
        bubble.gameObject.SetActive(false);
        Juice.Ring(ball.transform.position, 1.2f, 0.3f, new Color(0.85f, 0.97f, 1f, 0.9f));
        GameAudio.Play("bubbles", 0.8f, 0f);
    }

    private void FixedUpdate()
    {
        if (!bubbled) return;
        // Touched without the aim (Sealy swam into it, or was stunned): a normal hit.
        if (ballBody.linearVelocity.magnitude > 2.5f) { Pop(true); return; }
        Vector2 spot = BubbleSpots[Mathf.Min(stars.Next, BubbleSpots.Length - 1)];
        spot += new Vector2(Middle, Water + 0.07f * Mathf.Sin(Time.time * 2.4f));
        ballBody.linearVelocity = Vector2.zero;
        ballBody.position = Vector2.MoveTowards(ballBody.position, spot, 3.5f * Time.fixedDeltaTime);
    }

    // ------------------------------------------------------------------ 3: power-ups

    private bool multi, shield;
    private float nextCrate;

    private void PowerUp()
    {
        multi |= PowerUps.IsOn(PowerUps.Kind.MultiBall);
        shield |= PowerUps.IsOn(PowerUps.Kind.Shield);
        bool wait = !multi || (!shield && points >= CratesBeforeShield);
        if (!wait && spawner != null && Time.time > nextCrate)
        {
            nextCrate = Time.time + (shield ? 1.1f : 1.5f);
            // To and fro over the water, like a hand that lets them go.
            var c = NewCrate(new Vector2(Middle + 1.8f * Mathf.Sin(Time.time * 1.15f), Water + 4.7f));
            c.GetComponent<FallingCrate>().SetStats(new Vector2(0.6f, 0.6f), 0f, 3f, 4.5f, 6f, 7.5f, 1);      // no bombs; one point each
        }
        if (!Open) return;
        if (wait) { AskFor(multi ? PowerUps.Kind.Shield : PowerUps.Kind.MultiBall); return; }
        nextCrate = Mathf.Max(nextCrate, 0.01f);
        if (PowerUps.IsOn(PowerUps.Kind.Shield)) Say("Nothing can hurt you now! Break the crates.", PowerUps.Icon(PowerUps.Kind.Shield));
        else if (PowerUps.IsOn(PowerUps.Kind.MultiBall)) Say("3 balls! Break the falling crates.", PowerUps.Icon(PowerUps.Kind.MultiBall));
        else Say("Hit the crates with the ball!", PowerUps.Icon(PowerUps.Kind.MultiBall));
    }

    private void AskFor(PowerUps.Kind k)
    {
        var menu = PowerMenu.Instance;
        if (menu == null) return;
        bool first = k == PowerUps.Kind.MultiBall;
        if (menu.IsOpen)
        {
            menu.HoldOpen();
            Say("Time is slow now. Tap " + PowerUps.Find(k).name + "!", PowerUps.Icon(k));
            Point(Hand.Tap, menu.RowPlace(k));
        }
        else
        {
            Say(first ? "Crates are coming! Tap POWER." : "Ouch, crates hurt! Tap POWER again.", Pic("PowerUps/power"));
            Point(Hand.Tap, menu.ButtonPlace);
        }
    }

    // ------------------------------------------------------------------ 4: seal abilities

    private int escapes = -1, tricksFor = -1;
    private float choseAt;
    private GameObject crate;
    private float crateUntil;

    private void Tricks()
    {
        var play = SealAbilities.Instance;
        if (play == null || stars.Next >= stars.Total) return;
        if (!Open)
        {
            if (!Seals.Earned(Seals.Kind.Secelia)) Say("Try SECELIA! She joins you after level " + Seals.Find(Seals.Kind.Secelia).freeAfterLevel + ".", Seals.Picture(Seals.Kind.Secelia));
            return;
        }
        if (escapes < 0 || tricksFor != stars.Next) { tricksFor = stars.Next; escapes = play.Escapes; }      // each star needs its own escape
        foreach (var a in Seals.Find(Seals.Kind.Secelia).abilities) play.Refresh(a);     // no waiting in the lesson
        int i = stars.Next;
        Vector3 star = stars.StarPosition(i);
        if (i < 2)
        {
            Say(i == 0 ? "Secelia leaps twice! Leap, then TAP THE STAR in the air." : "Again: leap, then TAP THE STAR!", Seals.Icon(Seals.Ability.AirLeap));
            if (play.CanLeap) Point(Hand.Tap, OnScreen(star));
            else if (!sealy.InAir) Point(Hand.Drag, Vector2.up);
            return;
        }

        var escape = i == 2 ? Seals.Ability.EscapeAir : Seals.Ability.EscapeWater;
        var other = i == 2 ? Seals.Ability.EscapeWater : Seals.Ability.EscapeAir;
        if (play.Choosing)
        {
            play.HoldChoice();
            if (!stars.IsShown(i)) stars.Place(i, StarBeside(i == 2));
            Say("No damage! TAP THE STAR to escape.", Seals.Icon(escape));
            Point(Hand.Tap, OnScreen(stars.StarPosition(i)));
            choseAt = Time.time;
            return;
        }
        if (play.Escapes > escapes)
        {
            // She got away: the star is hers, wherever she jumped.
            if (Time.time > choseAt + 0.45f) { escapes = play.Escapes; stars.Take(i); }
            return;
        }
        if (play.Left(escape) <= 0f)
        {
            Say(i == 2 ? "QUICK ESCAPE in the air: tap here." : "QUICK ESCAPE in the water: tap here.", Seals.Icon(escape));
            if (play.Left(other) <= 0f || i == 3) Point(Hand.Tap, SealHud.Instance != null ? SealHud.Instance.ButtonPlace(escape) : Vector3.zero);
            return;
        }
        play.Keep(escape);
        bool here = sealy.InAir == (i == 2);
        if (i == 2) Say("It is on. Now leap!", Seals.Icon(escape));
        else Say("It is on. Stay in the water!", Seals.Icon(escape));
        if (i == 2 && !here) Point(Hand.Drag, Vector2.up);
        if (here) DropCrate(); else if (crate != null) Destroy(crate);
    }

    private GameObject NewCrate(Vector2 at)
    {
        var c = Instantiate(spawner.Prefab, new Vector3(at.x, at.y, 0f), Quaternion.identity);
        c.transform.localScale = new Vector3(0.6f, 0.6f, 1f);
        return c;
    }

    // Beside her, on the side with more room, where the escape can reach it.
    private Vector2 StarBeside(bool air)
    {
        Vector2 me = sealy.transform.position;
        float side = me.x > Middle ? -1f : 1f;
        return new Vector2(me.x + side * 1.7f, air ? Mathf.Max(me.y, Water + 0.6f) : Mathf.Min(me.y, Water - 0.8f));
    }

    // Straight at her from above, at her own speed and a bit: it does not miss.
    private void DropCrate()
    {
        if (crate != null && Time.time < crateUntil) return;
        if (crate != null) Destroy(crate);
        if (spawner == null || spawner.Prefab == null) return;
        Vector2 me = sealy.transform.position;
        crate = NewCrate(me + Vector2.up * 1.7f);
        var body = crate.GetComponent<Rigidbody2D>();
        if (body != null) body.linearVelocity = sealy.MoveVelocity + Vector2.down * 4f;
        crateUntil = Time.time + 1.2f;
    }

    // ------------------------------------------------------------------ the counter

    private void LateUpdate()
    {
        if (bubbled) bubble.transform.position = ball.transform.position;
        // Stars count themselves (StarCourse); crates are counted here.
        var ui = GameUIManagerScript.Instance;
        if (level != 3 || ui == null) return;
        ui.Firstscene = true;
        ui.goalWord = "CRATES";
        ui.boxleft = Mathf.Max(0, Crates - points);
    }

    // ------------------------------------------------------------------ the line of help and the hand

    private enum Hand { None, Tap, Drag }

    private Canvas canvas;
    private RectTransform pill, hand;
    private CanvasGroup pillGroup, handGroup;
    private Image pillIcon, ripple;
    private TextMeshProUGUI words;
    private string say;
    private Sprite sayIcon;
    private Hand show, shownHand;
    private Vector3 place;
    private float handClock;

    /// <summary>The line of help on screen, or "" (for the self-test).</summary>
    public string Guide { get { return pillGroup != null && pillGroup.alpha > 0.5f ? words.text : ""; } }
    /// <summary>What the hand shows: "", "Tap" or "Drag" (for the self-test).</summary>
    public string Pointing { get { return handGroup != null && handGroup.alpha > 0.5f ? shownHand.ToString() : ""; } }
    public Vector3 HandPlace { get { return place; } }

    private void Say(string text, Sprite icon) { say = text; sayIcon = icon; }
    private void Point(Hand kind, Vector3 at) { show = kind; if (kind != Hand.None) place = at; }

    private void MakeGuide()
    {
        canvas = SealyUI.Screen("LessonBar", 31);      // over the power-up list
        var box = SealyUI.Box(canvas.transform, "Line", Vector2.zero, new Vector2(860f, 128f), new Color(0.05f, 0.1f, 0.25f, 0.9f));
        pill = box.rectTransform;
        pill.anchorMin = pill.anchorMax = new Vector2(0.5f, 1f);
        pill.anchoredPosition = new Vector2(0f, -286f - SafeArea.TopInset);     // under the counter
        pillGroup = pill.gameObject.AddComponent<CanvasGroup>();
        pillGroup.alpha = 0f;
        pillGroup.blocksRaycasts = false;
        pillIcon = SealyUI.Icon(pill, null, new Vector2(-362f, 0f), 104f);
        words = SealyUI.Label(pill, "", new Vector2(52f, 0f), 37f, Color.white, 700f);

        hand = SealyUI.Rect(canvas.transform, "Hand", Vector2.zero, Vector2.zero);
        handGroup = hand.gameObject.AddComponent<CanvasGroup>();
        handGroup.alpha = 0f;
        handGroup.blocksRaycasts = false;
        ripple = SealyUI.Icon(hand, SealyShapes.Ring, Vector2.zero, 150f);
        var pic = SealyUI.Icon(hand, Pic("Lessons/hand"), Vector2.zero, 150f);
        pic.name = "Finger";
        pic.rectTransform.pivot = new Vector2(0.2f, 0.84f);       // the finger's tip
        pic.rectTransform.anchoredPosition = Vector2.zero;
    }

    private void ShowGuide(bool play)
    {
        canvas.enabled = Time.timeScale > 0f && !TapReceiver.gameInputBlocked;
        float dt = Time.unscaledDeltaTime;
        if (say != null && words.text != say)
        {
            words.text = say;
            pillIcon.sprite = sayIcon;
            pillIcon.enabled = sayIcon != null;
            pill.localScale = Vector3.one * 1.12f;             // a small pop when there is something new to read
        }
        pill.localScale = Vector3.MoveTowards(pill.localScale, Vector3.one, dt * 0.6f);
        pillGroup.alpha = Mathf.MoveTowards(pillGroup.alpha, say != null ? 1f : 0f, dt * 6f);

        // The hand steps aside while the player is doing it.
        bool doing = show == Hand.Drag && ((DragStick.Instance != null && DragStick.Instance.Held) || (sealy != null && sealy.SwimVelocity.magnitude > 0.8f));
        bool on = play && show != Hand.None && !doing;
        if (on && show != shownHand) { shownHand = show; handClock = 0f; }
        handGroup.alpha = Mathf.MoveTowards(handGroup.alpha, on ? 1f : 0f, dt * (on ? 5f : 8f));
        if (!on) { handClock = 0f; return; }

        handClock += dt;
        var finger = (RectTransform)hand.GetChild(1);
        float scale = canvas.scaleFactor;
        if (show == Hand.Tap)
        {
            hand.position = place;
            hand.localScale = new Vector3(place.x > Screen.width * 0.72f ? -1f : 1f, 1f, 1f);      // never off the screen
            float press = Mathf.Pow(Mathf.Abs(Mathf.Sin(handClock * 3.2f)), 3f);      // down and up again
            finger.localScale = Vector3.one * (1.12f - 0.2f * press);
            finger.anchoredPosition = new Vector2(14f, -14f) * (1f - press);
            float wave = Mathf.Repeat(handClock * 3.2f / Mathf.PI - 0.5f, 1f);
            ripple.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1.3f, wave);
            ripple.color = new Color(1f, 0.86f, 0.3f, 1f - wave);
        }
        else
        {
            hand.localScale = Vector3.one;
            var stick = DragStick.Instance != null ? DragStick.Instance.stickBase : null;
            Vector3 from = stick != null ? stick.position : new Vector3(Screen.width * 0.5f, Screen.height * 0.12f, 0f);
            float k = Mathf.Repeat(handClock / 1.5f, 1f), go = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((k - 0.15f) / 0.45f));
            hand.position = from + ((Vector3)(Vector2)place).normalized * (125f * go * scale);
            finger.localScale = Vector3.one * (k < 0.12f || k > 0.88f ? 1.1f : 0.95f);
            finger.anchoredPosition = Vector2.zero;
            ripple.rectTransform.localScale = Vector3.one * 0.55f;
            ripple.color = new Color(1f, 0.86f, 0.3f, 0.8f);
        }
    }
}
