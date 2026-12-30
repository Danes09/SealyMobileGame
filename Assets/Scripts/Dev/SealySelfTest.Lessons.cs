using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Self-test, part "lessons": levels 1-4 played to their end with real presses, as a new player would.
// It changes the saved game (guides that were learned, one real win) and puts everything back, so it runs alone.
public partial class SealySelfTest
{
    private static StarCourse course;
    private static Lesson lesson;
    private static float CentreX { get { Rect r; return PlayArea.TryGet(out r) ? r.center.x : 0f; } }

    private static IEnumerator OpenLesson(int level)
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(LevelProgress.SceneNameFor(level)); yield return 1.2;
        double patience = Now + 20;
        while (Now < patience && (SceneManager.GetActiveScene().name != LevelProgress.SceneNameFor(level) || Time.timeSinceLevelLoad < 0.5f || GameManagerScript.Instance == null)) yield return 0.0;
        seal = PlayerMovement.FindMain();
        theBall = FindFirstObjectByType<BouncingBall>();
        ballBody = theBall != null ? theBall.GetComponent<Rigidbody2D>() : null;
        course = FindFirstObjectByType<StarCourse>();
        if (course != null && !course.enabled) course = null;
        lesson = Lesson.Instance;
        while (Time.timeSinceLevelLoad < 3.3f) yield return 0.0;
    }

    private static void Drop(float x, float up, Vector2 v)
    {
        var at = new Vector2(x, Water + up);
        theBall.transform.position = at;
        ballBody.position = at;
        theBall.Fling(v);
    }

    // Down in the water under this place, then straight up until out of the water.
    private static IEnumerator LeapAt(float x)
    {
        double limit = Now + 8;
        while (Now < limit && (seal.InAir || seal.Stunned)) yield return 0.0;
        seal.ReleaseMoveInput();
        seal.transform.position = new Vector3(x, Water - 2.2f, seal.transform.position.z);
        yield return 0.15;
        while (Now < limit && !seal.InAir) { seal.SetMoveInput(Vector2.up); yield return 0.0; }
        seal.ReleaseMoveInput();
    }

    private static IEnumerator Until(double seconds, System.Func<bool> done)
    {
        double limit = Now + seconds;
        while (Now < limit && !done()) yield return 0.0;
    }

    IEnumerator LessonsScript()
    {
        var saved = SealKeys.ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
        var learned = Seals.Abilities.ToDictionary(i => i.ability, i => Seals.Learned(i.ability));
        var mode = KickAim.Setting;
        atEnd = () =>
        {
            foreach (var l in learned) Seals.SetLearned(l.Key, l.Value);
            KickAim.Setting = mode;
            foreach (var k in saved) if (k.Value.HasValue) PlayerPrefs.SetInt(k.Key, k.Value.Value); else PlayerPrefs.DeleteKey(k.Key);
            PlayerPrefs.Save();
        };
        // A new player, but one who had switched the aim off and had chosen Tuf: the lessons must still work.
        Seals.TestPick = null;
        DevMode.On = false;
        PlayerPrefs.SetInt("sealy.seal.owned.Secelia", 0); PlayerPrefs.SetInt("sealy.seal.owned.Tuf", 1); PlayerPrefs.SetInt("sealy.seal", (int)Seals.Kind.Tuf);
        LevelProgress.SetHighestUnlocked(4);
        KickAim.Setting = KickAim.Mode.Off;
        foreach (var i in Seals.Abilities) Seals.SetLearned(i.ability, false);
        string saves = Picked();

        // ---------------------------------------------------------------- 1: swim and leap
        yield return OpenLesson(1);
        Check(Seals.Is(Seals.Kind.Sealy) && Seals.Chosen == Seals.Kind.Tuf && SealHud.Instance == null, "level 1 is played with Sealy, whatever seal is chosen");
        Check(theBall == null && Named("PowerButton") == null, "level 1: no ball and no POWER button yet");
        yield return 0.6;
        Check(lesson.Guide.StartsWith("Hold and drag") && lesson.Pointing == "Drag", "it says how to swim and a hand shows it (" + lesson.Guide + " / " + lesson.Pointing + ")");
        Shot("L1_swim");
        yield return Until(6, () => { Vector2 to = course.StarPosition(0) - seal.transform.position; seal.SetMoveInput(to.normalized); return course.IsTaken(0); });
        seal.ReleaseMoveInput(); yield return 0.7;
        Check(course.IsTaken(0) && lesson.Guide.Contains("LEAP"), "swimming to the first star, then the leap is next (" + lesson.Guide + ")");
        Shot("L1_leap");
        for (int i = 1; i < 4; i++)
        {
            for (int tries = 0; tries < 3 && !course.IsTaken(i); tries++) { yield return LeapAt(course.StarPosition(i).x); yield return Until(1.6, () => course.IsTaken(i) || !seal.InAir); }
            if (i < 3) yield return 0.3;
        }
        yield return 0.3;
        Check(course.Collected == 4 && Time.timeScale == 0f && LevelProgress.HighestUnlocked == 4, "all four stars: level 1 is won (" + course.Collected + ")");

        // ---------------------------------------------------------------- 2: slow-motion aim
        yield return OpenLesson(2);
        yield return Until(5, () => lesson.Bubbled && Mathf.Abs(ballBody.position.y - Water - 1.3f) < 0.2f);
        yield return 0.3;
        var skin = GameObject.Find("Ball Bubble");
        Check(lesson.Bubbled && theBall.UnstickCount == 0 && skin != null && Vector2.Distance(skin.transform.position, theBall.transform.position) < 0.1f, "level 2: the ball waits in a bubble");
        Check(lesson.Guide.Contains("BALL") && Named("PowerButton") == null, "it says that only the ball reaches the star (" + lesson.Guide + ")");
        Shot("L2_bubble");
        seal.transform.position = new Vector3(CentreX, Water - 1.5f, seal.transform.position.z);
        int kicks = KickAim.Kicks;
        for (int i = 0; i < 4; i++)
        {
            for (int tries = 0; tries < 5 && !course.IsTaken(i); tries++)
            {
                if (i < 2)
                {
                    yield return Until(5, () => lesson.Bubbled && ballBody.linearVelocity.magnitude < 0.1f && Mathf.Abs(ballBody.position.x - CentreX - (i == 0 ? 0f : -0.9f)) < 0.1f);
                    yield return LeapAt(ballBody.position.x + 0.2f);
                }
                else
                {
                    // Free now: it comes down while she leaps.
                    yield return Until(3, () => course.IsShown(i));
                    ballBody.simulated = false;      // out of play until she leaps: no lucky hits
                    yield return LeapAt(CentreX + 0.4f);
                    ballBody.simulated = true;
                    if (theBall.IsLoose && !KickAim.Instance.Aiming) Drop(CentreX + 0.2f, 1.9f, Vector2.down);
                }
                yield return Until(1.5, () => KickAim.Instance.Aiming);
                if (!KickAim.Instance.Aiming) { Note("star " + (i + 1) + ": not aiming"); continue; }
                yield return 0.35;
                if (i == 0)
                {
                    Check(lesson.Guide.Contains("TAP THE STAR") && lesson.Pointing == "Tap", "time slows and the hand is on the star (" + lesson.Guide + " / " + lesson.Pointing + ")");
                    Shot("L2_aim");
                    yield return 3.5;
                    Check(KickAim.Instance.Aiming, "the first time it waits for the tap, also after 4 seconds");
                }
                if (i == 3) Shot("L2_moving");
                Check(Tap(course.StarPosition(i)), "a tap on star " + (i + 1) + " aims");
                yield return Until(2.5, () => course.IsTaken(i));
            }
        }
        yield return 0.3;
        Check(course.Collected == 4 && KickAim.Kicks - kicks >= 4 && Time.timeScale == 0f, "four stars with " + (KickAim.Kicks - kicks) + " aimed strikes: level 2 is won, with the aim switched off in the settings");
        Check(KickAim.Setting == KickAim.Mode.Off, "the setting is still off");

        // ---------------------------------------------------------------- 3: power-ups
        yield return OpenLesson(3);
        yield return 0.6;
        Check(Named("PowerButton") != null && lesson.Pointing == "Tap" && Vector2.Distance(lesson.HandPlace, Named("PowerButton").transform.position) < 5f, "level 3: the hand is on the POWER button (" + lesson.Guide + ")");
        Check(All<FallingCrate>().Length == 0 && theBall != null, "no crates before it is pressed");
        Shot("L3_power");
        yield return Press("PowerButton"); yield return 0.8;
        var row = FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Power MultiBall");
        Check(PowerMenu.Instance.IsOpen && row != null && Vector2.Distance(lesson.HandPlace, row.position) < 5f, "then on MULTI-BALL (" + lesson.Guide + ")");
        Shot("L3_list");
        yield return 6.0;
        Check(PowerMenu.Instance.IsOpen, "the list waits, also after 6 seconds");
        if (row != null) row.GetComponentsInChildren<Button>().First(b => b.name != "Strip").onClick.Invoke();
        yield return 0.6;
        Check(PowerUps.IsOn(PowerUps.Kind.MultiBall) && All<BouncingBall>().Length == 3, "three balls");
        bool rain = false, shot = false;
        double crateLimit = Now + 45;
        bool asked = false;
        while (Now < crateLimit && GameManagerScript.Instance.playerGameEndPoints < Lesson.Crates)
        {
            // The robot plays the ball into each crate from below.
            var crate = All<FallingCrate>().Where(c => c.transform.position.y > Water + 1f && c.transform.position.y < Water + 3.2f).OrderBy(c => c.transform.position.y).FirstOrDefault();
            rain |= crate != null;
            if (!shot && crate != null) { shot = true; Note("first crate at " + ((Vector2)crate.transform.position - new Vector2(CentreX, Water)).ToString("F1") + ", falling at " + crate.GetComponent<Rigidbody2D>().linearVelocity.y.ToString("F1")); Shot("L3_crates"); }
            if (crate != null && theBall.IsLoose && Time.timeScale > 0.9f)
            {
                Vector2 at = crate.transform.position;
                Drop(at.x, at.y - Water - 0.75f, Vector2.up * 6f);
                yield return 0.25;
            }
            if (!asked && lesson.Pointing == "Tap" && !PowerMenu.Instance.IsOpen)
            {
                asked = true;
                int now = GameManagerScript.Instance.playerGameEndPoints;
                yield return 2.0;
                Check(now >= Lesson.CratesBeforeShield && GameManagerScript.Instance.playerGameEndPoints < Lesson.Crates && lesson.Guide.Contains("POWER"), "after " + now + " crates it asks for the shield and waits (" + lesson.Guide + ")");
                yield return Press("PowerButton"); yield return 0.8;
                Shot("L3_shield");
                var second = FindObjectsByType<RectTransform>(FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Power Shield");
                if (second != null) second.GetComponentsInChildren<Button>().First(b => b.name != "Strip").onClick.Invoke();
                yield return 0.5;
                Check(PowerUps.IsOn(PowerUps.Kind.Shield) && PlayerManagerScript.Instance.isInvulnerable, "the shield is on");
                Shot("L3_bubble");
            }
            yield return 0.0;
        }
        yield return 0.3;
        Check(rain && asked && GameManagerScript.Instance.playerGameEndPoints >= Lesson.Crates && Time.timeScale == 0f, "level 3 is won after " + GameManagerScript.Instance.playerGameEndPoints + " crates");

        // ---------------------------------------------------------------- 4: Secelia
        yield return OpenLesson(4);
        Check(Seals.Is(Seals.Kind.Secelia) && !Seals.IsUnlocked(Seals.Kind.Secelia) && SealHud.Instance != null, "level 4 lends Secelia, who is still locked");
        Check(theBall == null && Named("PowerButton") == null, "level 4: only her tricks, no ball and no POWER button");
        var hero = PlayerManagerScript.Instance;
        float health = hero.playerHealth;
        yield return 0.4;
        Shot("L4_start");
        for (int i = 0; i < 2; i++)
        {
            for (int tries = 0; tries < 3 && !course.IsTaken(i); tries++)
            {
                yield return LeapAt(CentreX + (i == 0 ? 0.4f : -0.4f));
                yield return 0.22;
                if (i == 0) { Check(lesson.Pointing == "Tap" || !seal.InAir, "in the air the hand is on the star"); Shot("L4_airleap"); }
                bool tapped = Tap(course.StarPosition(i));
                yield return Until(1.5, () => course.IsTaken(i));
                if (!course.IsTaken(i)) Note("air leap " + (i + 1) + " missed, tap taken: " + tapped);
            }
            Check(course.IsTaken(i), "air leap to star " + (i + 1) + ", out of reach of a normal leap");
        }
        foreach (var a in new[] { Seals.Ability.EscapeAir, Seals.Ability.EscapeWater })
        {
            int i = a == Seals.Ability.EscapeAir ? 2 : 3;
            yield return Until(4, () => !seal.InAir); yield return 0.5;
            var button = Named("AbilityButton " + a);
            Check(lesson.Pointing == "Tap" && button != null && Vector2.Distance(lesson.HandPlace, button.transform.position) < 5f && All<FallingCrate>().Length == 0, "the hand is on " + a + " (" + lesson.Guide + ")");
            Shot("L4_" + a + "_button");
            yield return Press("AbilityButton " + a);
            yield return 5.0;
            if (i == 2)
            {
                Check(SealAbilities.Instance.Left(a) > 0f, "it stays on until it is needed");
                for (int tries = 0; tries < 3 && !SealAbilities.IsChoosing; tries++) { yield return LeapAt(CentreX); yield return Until(1.5, () => SealAbilities.IsChoosing); }
            }
            else yield return Until(4, () => SealAbilities.IsChoosing);
            yield return 0.35;
            Check(SealAbilities.IsChoosing && course.IsShown(i) && lesson.Pointing == "Tap", "a crate comes, time slows, a star shows where to jump (" + lesson.Guide + ")");
            Shot("L4_" + a + "_choose");
            Tap(course.StarPosition(i));
            yield return Until(2.0, () => course.IsTaken(i));
            Check(course.IsTaken(i), "she jumps to the star");
        }
        yield return 0.4;
        Check(Mathf.Approximately(hero.playerHealth, health), "and is never hurt (" + health + " -> " + hero.playerHealth + ")");
        Check(course.Collected == 4 && Time.timeScale == 0f && LevelProgress.HighestUnlocked == 5, "level 4 is won, level 5 opens");
        Shot("L4_won");
        GameManagerScript.Instance.LoadNextLevel(); yield return 0.7;
        Check(SealScreen.IsOpen && Named("SealPlay") != null && Seals.Chosen == Seals.Kind.Tuf && Picked() == saves, "before level 5 the player chooses: their own seal and power-ups are still there (" + Picked() + ")");
        Shot("L5_choose");
        SealScreen.Close();

        // The lessons start at once from the map too.
        Time.timeScale = 1f; SceneManager.LoadScene("MainMenuScene"); yield return 1.5;
        Check(Seals.Current == Seals.Kind.Tuf, "outside the lessons the chosen seal is back");
        SealScreen.StartLevel(4); yield return 1.5;
        Check(!SealScreen.IsOpen && Lesson.Level == 4, "a lesson starts without the choosing screen");
        Seals.TestPick = Seals.Kind.Sealy;
    }
}
