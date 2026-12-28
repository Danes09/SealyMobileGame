using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Self-test, part "tuf" (-sealyPart tuf): playing as Tuf. Body slam, heavy hit, crate throw, and what makes Tuf different.
// Getting Tuf (level 10, buying, upgrades) is tested in part "seal".
public partial class SealySelfTest
{
    private static List<EnemyManagerScript> OnScreen()
    {
        return FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Where(e =>
        {
            Vector2 v = Camera.main.WorldToViewportPoint(e.transform.position);
            return e.enemyHealth > 0f && e.GetComponentInParent<EnemyFall>() == null && v.x > 0f && v.x < 1f && v.y > 0f && v.y < 1f;
        }).ToList();
    }

    // Plenty of armour, so each one's loss can be counted.
    private static Dictionary<EnemyManagerScript, float> Armoured()
    {
        var all = OnScreen();
        foreach (var e in all) { e.respawnThisEnemy = false; e.enemyArmorHP = 50f; }
        return all.ToDictionary(e => e, e => 50f);
    }

    private static float Lost(EnemyManagerScript e) { return e == null ? 99f : 50f - e.enemyArmorHP; }

    // Presses the slam button and follows it to the end of the wave. The wave must hit exactly the enemies within reach, once.
    private static IEnumerator SlamFrom(float x, string where, string shot)
    {
        yield return Ready(Seals.Ability.BodySlam);
        yield return Settle();
        Rect area; PlayArea.TryGet(out area); float water; PlayArea.TryWaterTop(out water);
        seal.transform.position = new Vector3(x, water - 1.5f, seal.transform.position.z); yield return 0.05;
        var before = Armoured();
        int slams = SealAbilities.Instance.Slams;
        float top = -9f, tilt = -1f; double began = Now; int step = 0;
        var button = Named("AbilityButton BodySlam"); if (button != null) button.onClick.Invoke();
        while (Now < began + 3 && SealAbilities.Instance.Slams == slams)
        {
            top = Mathf.Max(top, seal.transform.position.y - water); Park();
            float above = seal.transform.position.y - water;
            if (above < top - 0.5f && seal.Dashing) tilt = Mathf.Max(tilt, Mathf.Abs(Mathf.DeltaAngle(seal.transform.eulerAngles.z, 0f)));
            if (shot != null && step == 0 && top > 1.2f) { step = 1; Shot(shot + "_up"); }
            if (shot != null && step == 1 && above < top - 0.5f) { step = 2; Shot(shot + "_down"); }
            yield return 0.0;
        }
        double took = Now - began;
        Vector2 at = new Vector2(seal.transform.position.x, water);
        yield return 0.12; float lying = Mathf.Abs(Mathf.DeltaAngle(seal.transform.eulerAngles.z, 0f));
        if (shot != null) Shot(shot + "_wave");
        yield return 0.5;
        float reach = Seals.Value(Seals.Ability.BodySlam, Seals.Track.Longer), damage = Seals.Value(Seals.Ability.BodySlam, Seals.Track.Stronger);
        int inside = 0, wrong = 0; string list = "";
        foreach (var e in before.Keys)
        {
            float d = SealAbilities.Distance(e, at);
            if (Mathf.Abs(d - reach) < 0.12f) continue;      // right on the line
            bool near = d < reach;
            if (near) inside++;
            if (!Mathf.Approximately(Lost(e), near ? damage : 0f)) wrong++;
            list += " " + d.ToString("0.0") + ":-" + Lost(e);
        }
        slamInside = inside;
        Check(SealAbilities.Instance.Slams == slams + 1 && wrong == 0 && top > 1.2f && top < 2.4f && took < 1.6 && (tilt < 0f || tilt > 50f) && lying < 115f,
            "body slam " + where + ": the wave hits the " + inside + " enemies within " + reach.ToString("0.0") + ", once, no others (distance:loss" + list + ", tilt " + tilt.ToString("0") + " then " + lying.ToString("0") + ", height " + top.ToString("0.0") + ", " + took.ToString("0.0") + " s)");
        double limit = Now + 3;
        while (Now < limit && (seal.InAir || seal.Dashing)) { Park(); yield return 0.0; }
        yield return WaitNormalTime();      // the ball may have just touched him: a freeze of a few frames
        Check(!seal.InAir && seal.CanSteer && !SealAbilities.Instance.Slamming && Time.timeScale > 0.9f, "Tuf swims on after it" + State());
    }
    private static int slamInside;

    // What is going on, for a check that did not pass.
    private static string State()
    {
        return " [time " + Time.timeScale.ToString("0.00") + ", in air " + seal.InAir + ", stunned " + seal.Stunned + ", can steer " + seal.CanSteer + ", choosing " + SealAbilities.IsChoosing + ", aiming " + KickAim.Instance.Aiming
            + ", ball " + Vector2.Distance(theBall.transform.position, seal.transform.position).ToString("0.0") + " away, blocked " + TapReceiver.gameInputBlocked + ", held crate " + (GameObject.Find("Caught Crate") != null)
            + ", wait " + SealAbilities.Instance.Wait(Seals.Ability.CrateThrow).ToString("0.0") + "]";
    }

    private static IEnumerator CrateHits(bool inAir)
    {
        if (inAir) yield return LeapUp(); else yield return Settle();
        var hero = PlayerManagerScript.Instance;
        hero.isInvulnerable = false; hero.playerHealth = hero.MaxHealth; yield return 0.05;
        CrateOver((Vector2)seal.transform.position + Vector2.up * 0.95f);
        yield return WaitChoice(1.5);
    }

    IEnumerator TufScript()
    {
        var levels = new List<(Seals.Ability a, Seals.Track t, int n)>();
        var learned = Seals.Abilities.ToDictionary(i => i.ability, i => Seals.Learned(i.ability));
        foreach (var i in Seals.Abilities) foreach (var u in i.upgrades) { levels.Add((i.ability, u.track, Seals.Level(i.ability, u.track))); Seals.SetLevel(i.ability, u.track, 0); }
        foreach (var i in Seals.Abilities) Seals.SetLearned(i.ability, false);
        atEnd = () =>
        {
            foreach (var l in levels) Seals.SetLevel(l.a, l.t, l.n);
            foreach (var l in learned) Seals.SetLearned(l.Key, l.Value);
        };

        // ---------------------------------------------------------------- what is different about Tuf
        Seals.TestPick = Seals.Kind.Sealy;
        yield return Open(9);
        float speed = seal.TopSpeed;
        yield return Peak(); float plain = peak;
        Seals.TestPick = Seals.Kind.Tuf;
        yield return Open(9);
        var hero = PlayerManagerScript.Instance;
        Rect area; PlayArea.TryGet(out area); float water; PlayArea.TryWaterTop(out water);
        var look = FindFirstObjectByType<SealLook>();
        var his = look != null ? look.GetComponentsInChildren<SpriteRenderer>() : new SpriteRenderer[0];
        var others = seal.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && !his.Contains(r) && r.name != "ChristmasHat" && r.name != "Trim").ToArray();
        Check(his.Length >= 4 && his.All(r => r.sprite != null) && others.Length == 0, "Tuf is drawn, Sealy's picture is hidden (" + others.Length + " left)");
        Check(Named("AbilityButton BodySlam") != null && Named("AbilityButton HeavyHit") != null && Named("AbilityButton CrateThrow") == null && GameObject.Find("Ability CrateThrow") != null && GameObject.Find("Ability AirLeap") == null,
            "two buttons and a crate badge, none of Secelia's");
        yield return 0.6;
        Check(SealHud.Instance.Guide.Contains("slams the water"), "the first guide teaches the body slam (" + SealHud.Instance.Guide + ")");
        Shot("tuf");
        Check(Mathf.Abs(seal.TopSpeed / speed - 0.85f) < 0.01f, "swims slower (" + speed.ToString("0.0") + " -> " + seal.TopSpeed.ToString("0.00") + ")");
        yield return Peak();
        Check(peak > 0.7f, "and can still leap out of the water (" + plain.ToString("0.00") + " -> " + peak.ToString("0.00") + ")");
        float energy = hero.playerEnergy; hero.BounceBallEnergy(); float used = energy - hero.playerEnergy;
        Check(Mathf.Approximately(used, hero.energyUsedToBounceTheBall * 1.5f), "uses more energy (" + hero.energyUsedToBounceTheBall + " -> " + used + " for a hit)");

        // In the air, a tap above the water is not an air leap for Tuf.
        yield return LeapUp(); yield return 0.1;
        Tap(new Vector2(area.center.x + 1f, water + 3f));
        Check(SealAbilities.Instance.Leaps == 0 && !seal.Dashing, "no air leap for Tuf");

        // ---------------------------------------------------------------- body slam
        yield return SlamFrom(area.center.x, "from the middle", "slam"); int middle = slamInside;
        yield return 1.0;
        Check(SealHud.Instance.Guide.Contains("ball hurts more"), "next guide: the heavy hit (" + SealHud.Instance.Guide + ")");
        Check(Seals.Learned(Seals.Ability.BodySlam) && SealAbilities.Instance.Wait(Seals.Ability.BodySlam) > 8f && !SealAbilities.Instance.Activate(Seals.Ability.BodySlam), "then it gets ready again");
        yield return SlamFrom(area.xMax - 0.45f, "from the right wall", null);
        Check(middle > 0, "a slam in the middle reaches enemies (" + middle + ")");
        Seals.SetLevel(Seals.Ability.BodySlam, Seals.Track.Longer, 4); Seals.SetLevel(Seals.Ability.BodySlam, Seals.Track.Stronger, 2);
        yield return SlamFrom(area.center.x, "with every upgrade", "slam_big");
        Seals.SetLevel(Seals.Ability.BodySlam, Seals.Track.Longer, 0); Seals.SetLevel(Seals.Ability.BodySlam, Seals.Track.Stronger, 0);
        Application.targetFrameRate = 12;
        yield return SlamFrom(area.center.x, "on a slow phone", null);
        Application.targetFrameRate = 60;

        // In the air, with a crate in the way: the slam goes on and the crate does nothing.
        yield return Ready(Seals.Ability.BodySlam); yield return LeapUp();
        hero.isInvulnerable = false; hero.playerHealth = hero.MaxHealth; yield return 0.05;
        float full = hero.playerHealth; int count = SealAbilities.Instance.Slams;
        bool started = SealAbilities.Instance.Activate(Seals.Ability.BodySlam);
        CrateOver((Vector2)seal.transform.position + Vector2.up * 0.8f);
        double end = Now + 2;
        while (Now < end && SealAbilities.Instance.Slams == count) { Park(); yield return 0.0; }
        yield return 0.2;
        Check(started && SealAbilities.Instance.Slams == count + 1 && hero.playerHealth >= full && !SealAbilities.IsChoosing, "slam from the air: a crate on the way does nothing (" + full + " -> " + hero.playerHealth + ")");

        // ---------------------------------------------------------------- heavy hit
        yield return Settle();
        hero.playerEnergy = 5f;
        Check(!SealAbilities.Instance.Activate(Seals.Ability.HeavyHit), "no heavy hit without energy");
        hero.playerEnergy = hero.MaxEnergy;
        Check(Mathf.Approximately(PowerUps.BallDamage, 1f), "normal ball damage is 1");
        Named("AbilityButton HeavyHit").onClick.Invoke();
        Check(Mathf.Approximately(PowerUps.BallDamage, 2f) && SealAbilities.Instance.Left(Seals.Ability.HeavyHit) > 5f, "heavy hit: the ball does 2 damage for 6 seconds");
        var target = OnScreen().OrderBy(e => Mathf.Abs(e.transform.position.y - water)).First();
        Armoured();
        // Next to the enemy, from the middle; a crate in the way (they throw them) means another try.
        for (int i = 0; i < 4 && Lost(target) <= 0f; i++)
        {
            Calm();
            var body = target.GetComponent<Collider2D>().bounds;
            float side = body.center.x < area.center.x ? 1f : -1f;
            ballBody.position = new Vector2(body.center.x + side * 1.3f, body.center.y); theBall.Kick(Vector2.left * side * 6f, seal);
            yield return 0.05; if (i == 0) Shot("heavy");
            double hit = Now + 0.8; while (Now < hit && Lost(target) <= 0f) yield return 0.0;
        }
        Check(Mathf.Approximately(Lost(target), 2f), "a ball that hits an enemy takes 2 (" + Lost(target) + ")");
        // Swimming now drains energy fast; empty means it stops.
        yield return Ready(Seals.Ability.HeavyHit); yield return Settle();
        hero.playerEnergy = 60f; SealAbilities.Instance.Activate(Seals.Ability.HeavyHit);
        double swim = Now + 2.0; while (Now < swim) { seal.SetMoveInput(new Vector2(Mathf.Sin((float)Now * 3f), -0.2f)); Park(); yield return 0.0; }
        float drained = 60f - hero.playerEnergy;
        Check(drained > 4f && drained < 15f, "swimming costs a lot of energy meanwhile (" + drained.ToString("0.0") + " in 2 s)");
        hero.playerEnergy = 1f;
        swim = Now + 1.5; while (Now < swim && SealAbilities.Instance.Left(Seals.Ability.HeavyHit) > 0f) { seal.SetMoveInput(new Vector2(Mathf.Sin((float)Now * 3f), -0.2f)); Park(); yield return 0.0; }
        seal.ReleaseMoveInput();
        Check(SealAbilities.Instance.Left(Seals.Ability.HeavyHit) <= 0f && Mathf.Approximately(PowerUps.BallDamage, 1f) && SealAbilities.Instance.Wait(Seals.Ability.HeavyHit) > 15f, "out of energy: it stops and gets ready again");
        hero.playerEnergy = hero.MaxEnergy;

        // ---------------------------------------------------------------- crate throw
        for (int i = 0; i < 3; i++)
        {
            bool inAir = i == 1;
            yield return Ready(Seals.Ability.CrateThrow);
            Armoured();
            yield return CrateHits(inAir);
            string where = inAir ? "in the air" : "in the water";
            bool slow = SealAbilities.IsChoosing && SealAbilities.Instance.Throwing && Time.timeScale < 0.1f;
            Check(slow && hero.playerHealth >= hero.MaxHealth, "a crate hits Tuf " + where + ": no damage, time slows");
            if (!slow) continue;
            yield return 0.35;
            if (i < 2) Shot("throw" + i);
            if (i == 0) Check(SealHud.Instance.Guide == "TAP AN ENEMY TO THROW IT!", "the guide says what to do now");
            var foes = OnScreen();
            if (i < 2)
            {
                // No enemy is under the text, and the crate is drawn as a crate.
                var plate = GameObject.Find("SealGuide").GetComponent<RectTransform>();
                var ends = new Vector3[4]; plate.GetWorldCorners(ends);
                int hidden = foes.Count(e => { var b = e.GetComponent<Collider2D>().bounds; Vector2 lo = Camera.main.WorldToScreenPoint(b.min), hi = Camera.main.WorldToScreenPoint(b.max); return lo.x < ends[2].x && hi.x > ends[0].x && lo.y < ends[2].y && hi.y > ends[0].y; });
                var crate = GameObject.Find("Caught Crate").GetComponent<SpriteRenderer>();
                Check(hidden == 0 && crate.sprite.texture.width > 64, "the text covers no enemy (" + hidden + "), the crate has its picture (" + crate.sprite.name + ")");
            }
            int thrown = SealAbilities.Instance.Throws, hits = SealAbilities.Instance.ThrowHits;
            var goal = foes.OrderByDescending(e => SealAbilities.Distance(e, seal.transform.position)).Last();
            if (i < 2) { Tap((Vector2)goal.GetComponent<Collider2D>().bounds.center + Vector2.right * 0.2f); yield return 0.08; if (i == 0) Shot("throw_fly"); }
            double wait = Now + 3.5; while (Now < wait && SealAbilities.Instance.ThrowHits == hits) { Park(); yield return 0.0; }
            float sum = foes.Sum(e => Lost(e));
            Check(SealAbilities.Instance.Throws == thrown + 1 && SealAbilities.Instance.ThrowHits == hits + 1 && Mathf.Approximately(sum, 2f) && (i == 2 || Mathf.Approximately(Lost(goal), 2f)),
                (i < 2 ? "the tapped enemy takes 2" : "no tap: it flies at the nearest enemy by itself") + " (" + sum + " in all)");
            yield return 0.2; yield return WaitNormalTime();
            Check(Time.timeScale > 0.9f && GameObject.Find("Caught Crate") == null && SealAbilities.Instance.Wait(Seals.Ability.CrateThrow) > 7f, "normal speed again, the crate is gone, and it gets ready" + State());
        }
        // Not ready yet: it hurts, but less than it hurts Sealy.
        double safe = Now + 0.8; while (Now < safe) { Park(); yield return 0.0; }
        // Several times, touching from the side too: a crate that touches two parts of him still hurts once.
        string hurts = ""; bool once = true; int tries = 0;
        for (int i = 0; i < 3 && SealAbilities.Instance.Wait(Seals.Ability.CrateThrow) > 1f; i++, tries++)
        {
            if (i > 0) yield return Settle();
            Calm(); yield return 0.05;
            hero.isInvulnerable = false; hero.playerHealth = hero.MaxHealth; yield return 0.05;
            full = hero.playerHealth;
            CrateOver((Vector2)seal.transform.position + new Vector2(i * 0.25f, 0.95f));
            double hurt = Now + 1.5; while (Now < hurt && hero.playerHealth >= full) { Park(); yield return 0.0; }
            once &= Mathf.Approximately(full - hero.playerHealth, 7f);
            hurts += " " + (full - hero.playerHealth);
            hero.isInvulnerable = true;
        }
        Check(once && tries > 0, "not ready: a crate hurts, but less, and only once (10 ->" + hurts + ")");
        Check(Seals.Find(Seals.Kind.Tuf).abilities.All(Seals.Learned), "all three guides are finished after one use each");

        // The power-up list opens while Tuf holds a crate: nothing stays behind.
        yield return Ready(Seals.Ability.CrateThrow);
        yield return CrateHits(false);
        bool holding = SealAbilities.IsChoosing;
        PowerMenu.Instance.Open(); yield return 0.3; PowerMenu.Instance.Close(); yield return 0.4;
        Check(holding && !SealAbilities.IsChoosing && GameObject.Find("Caught Crate") == null && Time.timeScale > 0.9f, "opening the power-up list puts the crate away");

        // ---------------------------------------------------------------- two rows, a boss, a tall phone, survival
        yield return Open(14); yield return 3.0;
        PlayArea.TryGet(out area);
        yield return SlamFrom(area.center.x, "with two rows", null); middle = slamInside;
        Seals.SetLevel(Seals.Ability.BodySlam, Seals.Track.Longer, 4);
        yield return SlamFrom(area.center.x, "with two rows and the longest reach", "slam_rows");
        Check(slamInside > middle, "upgrades reach more enemies (" + middle + " -> " + slamInside + ")");
        yield return Open(16);
        for (int i = 0; i < 20 && !OnScreen().Any(e => e.IsBoss); i++) { GameManagerScript.Instance.AddGameEndPoints(1); yield return 0.4; }
        yield return 2.0;
        double intro = Now + 10; while (Now < intro && (GameObject.Find("BossIntro") != null || TapReceiver.gameInputBlocked)) yield return 0.0;
        yield return 1.0; Calm();
        PlayArea.TryGet(out area);
        var boss = OnScreen().FirstOrDefault(e => e.IsBoss);
        yield return SlamFrom(boss != null ? Mathf.Clamp(boss.transform.position.x, area.xMin + 0.5f, area.xMax - 0.5f) : area.center.x, "at a boss", "slam_boss");
        Check(boss != null && Lost(boss) > 0f, "the wave hurts the boss (" + (boss != null ? Lost(boss) : -1f) + ")");
        Seals.SetLevel(Seals.Ability.BodySlam, Seals.Track.Longer, 0);
        CameraFit.TestAspect = (float)TallWidth / TallHeight;
        yield return Open(12); yield return 3.0;
        SealAbilities.Instance.Activate(Seals.Ability.HeavyHit); yield return 0.3;
        Shot("tall_tuf", TallWidth, TallHeight);
        CameraFit.TestAspect = 0f;
        SceneManager.LoadScene(SurvivalMode.SceneName); yield return 2.5;
        Check(FindFirstObjectByType<SealLook>() != null && SealHud.Instance != null, "Tuf can play survival");

        Seals.TestPick = Seals.Kind.Sealy;
    }
}
