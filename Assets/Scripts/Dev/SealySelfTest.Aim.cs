using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Self-test, part "aim" (-sealyPart aim): slow-motion aiming and the stars that follow a dizzy Sealy.
public partial class SealySelfTest
{
    private static PlayerMovement seal;
    private static BouncingBall theBall;
    private static Rigidbody2D ballBody;

    // Sealy swims up from below and leaps the normal way (stick held up), then the ball falls towards Sealy.
    private static IEnumerator LeapUnderBall()
    {
        yield return Settle();
        Rect area; PlayArea.TryGet(out area);
        float water; PlayArea.TryWaterTop(out water);
        double began = Now;
        string swim = "";
        seal.transform.position = new Vector3(area.center.x, water - 2.2f, seal.transform.position.z);
        double limit = Now + 6, tryAgain = Now + 1.5;
        while (Now < limit && !seal.InAir)
        {
            swim += " " + (Now - began).ToString("0.00") + ":" + (seal.transform.position.y - water).ToString("0.0") + "/" + seal.SwimVelocity.y.ToString("0.0");
            if (Now > tryAgain) { swim += " PUT DOWN"; seal.transform.position = new Vector3(area.center.x, water - 2.2f, seal.transform.position.z); tryAgain = Now + 1.5; }
            seal.SetMoveInput(Vector2.up); Park(); yield return 0.0;
        }
        seal.ReleaseMoveInput();
        if (seal.InAir && seal.MoveVelocity.y < 5f) Note("a small leap of " + seal.MoveVelocity.y.ToString("0.0") + ", the swim up (time:depth/speed)" + swim);
        if (!seal.InAir) Note("Sealy did not leap: y " + (seal.transform.position.y - water).ToString("0.00") + " from the water, stunned " + seal.Stunned);
        yield return 0.12;
        Calm();   // nothing thrown may get in the way of the shot
        DropBall();
    }

    // Wait until the level is not moving up, Sealy is back in the water, time is normal and the rest between two aims is over.
    private static IEnumerator Settle()
    {
        Calm();
        double limit = Now + 15, calmSince = Now;
        while (Now < limit && Now < calmSince + 1.4)
        {
            if (seal.InAir || seal.Stunned || Time.timeScale < 0.9f || TapReceiver.gameInputBlocked || !theBall.IsLoose || KickAim.Instance.Aiming) calmSince = Now;
            KickAim.Cancel();
            Park();
            yield return 0.0;
        }
    }

    // Keep the ball out of the way in the middle gap, high up, touching nothing.
    private static void Park()
    {
        if (!theBall.IsLoose) return;
        Rect area; PlayArea.TryGet(out area);
        ballBody.position = new Vector2(area.center.x, seal.transform.position.y + 4.2f);
        ballBody.linearVelocity = Vector2.zero;
    }

    private static IEnumerator WaitNormalTime()
    {
        double limit = Now + 1.5;
        while (Now < limit && Time.timeScale < 0.9f) yield return 0.0;
    }

    // Sealy floating at the top of the water. Deep down, a ball dropped over Sealy would start under water and pop out.
    private static IEnumerator FloatAtTop()
    {
        yield return Settle();
        Rect area; PlayArea.TryGet(out area);
        float water; PlayArea.TryWaterTop(out water);
        seal.transform.position = new Vector3(area.center.x, water - 0.3f, seal.transform.position.z);
        double until = Now + 0.6;
        while (Now < until) { Park(); yield return 0.0; }
        Calm();
        Note("floating: Sealy " + (seal.transform.position.y - water).ToString("0.00") + " from the water line");
    }

    private static void DropBall()
    {
        Vector2 at = (Vector2)seal.transform.position + new Vector2(0.25f, 1.6f);
        theBall.transform.position = at;
        ballBody.position = at;
        ballBody.linearVelocity = Vector2.down * 3f + Vector2.up * seal.MoveVelocity.y;
    }

    private static IEnumerator WaitAim(double seconds)
    {
        double limit = Now + seconds;
        double from = Now;
        float nearest = 99f, longest = 0f;
        string then = "", steps = "";
        int frames = 0;
        while (Now < limit && !KickAim.Instance.Aiming)
        {
            float d = Vector2.Distance(theBall.transform.position, seal.transform.position);
            if (d < nearest)
            {
                nearest = d;
                then = (Now - from).ToString("0.00") + " s, in air " + seal.InAir + ", stunned " + seal.Stunned + ", busy " + SealAbilities.IsBusy + ", time " + Time.timeScale + ", loose " + theBall.IsLoose;
            }
            longest = Mathf.Max(longest, Time.unscaledDeltaTime);
            if (frames++ < 14) steps += " " + d.ToString("0.00") + (seal.InAir ? "a" : "w") + seal.MoveVelocity.y.ToString("0.0") + "/" + theBall.Velocity.y.ToString("0.0");
            yield return 0.0;
        }
        if (!KickAim.Instance.Aiming)
        {
            Note("nearest ball " + nearest.ToString("0.00") + " at " + then + ", longest frame " + longest.ToString("0.000") + ", frames " + frames + ", distance and speeds:" + steps);
            Note("not aiming: setting " + KickAim.Setting + ", in air " + seal.InAir + ", stunned " + seal.Stunned + ", blocked " + TapReceiver.gameInputBlocked + ", time " + Time.timeScale
                + ", ball loose " + theBall.IsLoose + ", ball from Sealy " + (theBall.transform.position - seal.transform.position).ToString("F1") + ", ball speed " + theBall.Velocity.ToString("F1"));
        }
    }

    private static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b)
    {
        Vector2 ab = b - a;
        float t = ab.sqrMagnitude < 0.0001f ? 0f : Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
        return Vector2.Distance(p, a + ab * t);
    }

    IEnumerator AimScript()
    {
        KickAim.Setting = KickAim.Mode.Air;
        int ownedAim = PlayerSave.AimUpgrade;
        PlayerSave.SetAimUpgrade(0);
        SceneManager.LoadScene("MainMenuScene"); yield return 3.0;
        var toggle = FindObjectsByType<AudioToggle>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.kind == AudioToggle.Kind.SlowAim);
        Check(toggle != null, "settings has a SLOW AIM switch");
        if (toggle != null)
        {
            var popup = toggle.transform.parent; while (popup.parent != null && popup.parent.name != "SealyMenu") popup = popup.parent;
            popup.gameObject.SetActive(true); yield return 0.5;
            Shot("settings");
            var button = toggle.GetComponent<UnityEngine.UI.Button>();
            string words = toggle.label.text;
            for (int i = 0; i < 3; i++) { button.onClick.Invoke(); words += " " + toggle.label.text; }
            Check(words == "AIR ALWAYS OFF AIR", "the switch goes round AIR, ALWAYS, OFF (" + words + ")");
        }
        KickAim.Setting = KickAim.Mode.Air;
        PlayerPrefs.DeleteKey("sealy.kickaim.seen");

        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(9)); yield return 2.5;
        Calm();
        GameManagerScript.Instance.gameEndCondition = 999;
        seal = PlayerMovement.FindMain();
        theBall = FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).First();
        ballBody = theBall.GetComponent<Rigidbody2D>();
        float step = Time.fixedDeltaTime;
        var pictures = seal.transform.Cast<Transform>().Where(c => c.GetComponentInChildren<SpriteRenderer>(true) != null && c.GetComponent<Collider2D>() == null).ToArray();
        var posesBefore = pictures.Select(c => c.localPosition).ToArray();
        var turnsBefore = pictures.Select(c => c.localRotation).ToArray();
        float water; PlayArea.TryWaterTop(out water);
        Check(KickAim.Instance != null, "slow aim is in the level");

        // AIR: nothing while Sealy swims.
        bool ever = false;
        yield return FloatAtTop();
        DropBall();
        for (int i = 0; i < 40; i++) { ever |= KickAim.Instance.Aiming; yield return 0.0; }
        Check(!ever && !seal.InAir, "AIR: no slow motion while Sealy is in the water");

        // Aim at an open spot: does the ball really go there?
        // Up left, up right, and down to each side, measured from the middle of the water line.
        Rect area = default(Rect);
        var spots = new[] { new Vector2(-0.4f, 3f), new Vector2(0.5f, 2.6f), new Vector2(-0.9f, 0.5f), new Vector2(0.9f, 0.5f) };
        for (int i = 0; i < spots.Length; i++)
        {
            yield return LeapUnderBall();
            yield return WaitAim(1.5);
            PlayArea.TryGet(out area); PlayArea.TryWaterTop(out water);
            bool aiming = KickAim.Instance.Aiming;
            Check(aiming && Mathf.Approximately(Time.timeScale, KickAim.SlowTime), "slow motion when the ball comes near a leaping Sealy (" + (i + 1) + ")");
            if (!aiming) continue;
            float gapNow = Vector2.Distance(theBall.transform.position, seal.transform.position);
            Check(gapNow < KickAim.FirstReach + 0.02f, "no upgrade: only when the ball is close (" + gapNow.ToString("0.00") + ")");
            if (i == 0)
            {
                Check(!KickAim.Instance.PressAt(1, new Vector2(area.center.x, water - 2f)) && !KickAim.Instance.HasTarget, "a press under the water still steers");
                yield return 0.3;
                Shot("aim_wait");
            }
            int kicksBefore = KickAim.Kicks;
            KickAim.Instance.PressAt(1, new Vector2(area.center.x, water) + spots[i]);
            Vector2 target = KickAim.Instance.Target;
            yield return 0.0;
            if (i == 0) Shot("aim_target");
            KickAim.Instance.LiftUp(1);
            Check(KickAim.Kicks == kicksBefore + 1 && !KickAim.Instance.Aiming, "letting go strikes the ball");
            Vector2 last = ballBody.position, from = last;
            float nearest = 99f, back = 0f;
            double until = Now + 1.4;
            bool shot = false;
            while (Now < until)
            {
                yield return 0.0;
                nearest = Mathf.Min(nearest, SegmentDistance(target, last, ballBody.position));
                last = ballBody.position;
                if (!shot && i != 0 && Now > until - 1.25) { shot = true; Shot("aim_strike" + i); }
                back = Time.timeScale;
            }
            Check(nearest < 0.3f, "the ball goes to the chosen spot (missed by " + nearest.ToString("0.00") + ", from " + (from - new Vector2(area.center.x, water)).ToString("F1") + " to " + spots[i].ToString("F1") + ")");
            yield return WaitNormalTime(); back = Time.timeScale;
            Check(back > 0.9f && Mathf.Approximately(Time.fixedDeltaTime, step), "normal speed after the strike (" + back.ToString("0.00") + ")");
        }
        float off = 0f, turned = 0f;
        for (int i = 0; i < pictures.Length; i++)
        {
            off = Mathf.Max(off, Vector3.Distance(pictures[i].localPosition, posesBefore[i]));
            turned = Mathf.Max(turned, Quaternion.Angle(pictures[i].localRotation, turnsBefore[i]));
        }
        Check(pictures.Length > 0 && off < 0.02f && turned < 1f, "Sealy's " + pictures.Length + " pictures are back in place after the strikes (off by " + off.ToString("0.000") + ", turned " + turned.ToString("0.0") + ")");

        // Aim near an enemy: it is hit.
        yield return LeapUnderBall();
        yield return WaitAim(1.5);
        var enemy = PowerUps.Runner.NearestEnemy(theBall.transform.position);
        if (KickAim.Instance.Aiming && enemy != null)
        {
            float health = enemy.enemyHealth + enemy.enemyArmorHP;
            Vector2 middle = enemy.GetComponent<Collider2D>().bounds.center;
            KickAim.Instance.PressAt(1, middle + new Vector2(0.3f, -0.4f));
            Check(Vector2.Distance(KickAim.Instance.Target, middle) < 0.35f, "a tap near an enemy aims at it");
            yield return 0.0;
            Shot("aim_enemy");
            KickAim.Instance.LiftUp(1);
            yield return 1.5;
            Check(enemy == null || enemy.enemyHealth + enemy.enemyArmorHP < health, "the aimed ball hits the enemy (health and shield " + health + " -> " + (enemy != null ? (enemy.enemyHealth + enemy.enemyArmorHP).ToString() : "gone") + ")");
        }
        else Check(false, "aiming at an enemy could be tried (aiming " + KickAim.Instance.Aiming + ", enemy " + (enemy != null) + ")");

        // No tap: time comes back by itself.
        yield return LeapUnderBall();
        yield return WaitAim(1.5);
        double began = Now;
        while (Now < began + 4 && KickAim.Instance.Aiming) yield return 0.0;
        double took = Now - began;
        yield return 0.4; yield return WaitNormalTime();
        Check(took > KickAim.AimSeconds - 0.4f && took < KickAim.AimSeconds + 0.6f && Time.timeScale > 0.9f && Mathf.Approximately(Time.fixedDeltaTime, step), "no tap: time runs on after " + took.ToString("0.0") + " s");

        // All upgrades: it starts sooner.
        PlayerSave.SetAimUpgrade(KickAim.UpgradePrices.Length);
        yield return LeapUnderBall();
        yield return WaitAim(1.5);
        float farGap = Vector2.Distance(theBall.transform.position, seal.transform.position);
        Check(KickAim.Instance.Aiming && farGap > KickAim.FirstReach + 0.15f && farGap < KickAim.Reach + 0.02f, "all upgrades: it starts sooner (" + farGap.ToString("0.00") + " of " + KickAim.Reach.ToString("0.00") + ")");
        Shot("aim_far");
        KickAim.Cancel();
        PlayerSave.SetAimUpgrade(0);

        // The ball touches a leaping Sealy without having been seen coming: slow motion, not a bounce. No tap: then it bounces.
        yield return LeapUnderBall();
        {
            Vector2 at = (Vector2)seal.transform.position + new Vector2(0.1f, 0.55f), slow = seal.MoveVelocity + Vector2.up * 0.6f;
            theBall.transform.position = at; ballBody.position = at; ballBody.linearVelocity = slow;
            yield return WaitAim(0.3);
            float speed = (theBall.Velocity - slow).magnitude;
            Check(KickAim.Instance.Aiming && speed < 2f, "touching a leaping Sealy starts the aim instead of a bounce (speed changed by " + speed.ToString("0.0") + ")");
            double freed = Now + 3;
            while (Now < freed && KickAim.Instance.Aiming) yield return 0.0;
            Vector2 leaves = theBall.Velocity;
            Check(leaves.magnitude > theBall.HitSpeed * 0.6f && leaves.y > 0f, "no tap after a touch: the ball bounces off Sealy (" + leaves.ToString("F1") + ")");
        }

        // Pause and the power-up list while aiming.
        yield return LeapUnderBall();
        yield return WaitAim(1.5);
        bool was = KickAim.Instance.Aiming;
        GameManagerScript.Instance.PauseToggle(); yield return 0.3;
        Check(was && !KickAim.Instance.Aiming && Time.timeScale == 0f, "pausing while aiming stays paused");
        GameManagerScript.Instance.PauseToggle(); yield return 0.3; yield return WaitNormalTime();
        Check(Time.timeScale > 0.9f && Mathf.Approximately(Time.fixedDeltaTime, step), "normal speed after that pause");
        yield return LeapUnderBall();
        yield return WaitAim(1.5);
        was = KickAim.Instance.Aiming;
        PowerMenu.Instance.Open(); yield return 0.3;
        Check(was && !KickAim.Instance.Aiming && Mathf.Approximately(Time.timeScale, PowerMenu.SlowTime), "the power-up list takes over from aiming");
        PowerMenu.Instance.Close(); yield return 0.3; yield return WaitNormalTime();
        Check(Time.timeScale > 0.9f && Mathf.Approximately(Time.fixedDeltaTime, step), "normal speed after the list (" + Time.timeScale.ToString("0.00") + ")");

        // ALWAYS and OFF.
        yield return FloatAtTop();
        KickAim.Setting = KickAim.Mode.Always;
        DropBall();
        yield return WaitAim(1.0);
        Check(KickAim.Instance.Aiming && !seal.InAir, "ALWAYS: slow motion in the water too");
        KickAim.Cancel();
        KickAim.Setting = KickAim.Mode.Off;
        yield return LeapUnderBall();
        ever = false;
        for (int i = 0; i < 40; i++) { ever |= KickAim.Instance.Aiming; yield return 0.0; }
        Check(!ever, "OFF: no slow motion");
        KickAim.Setting = KickAim.Mode.Air;

        // Dizzy stars follow Sealy.
        yield return Settle();
        PlayArea.TryGet(out area); PlayArea.TryWaterTop(out water);
        seal.transform.position = new Vector3(area.center.x - 1.5f, water - 2f, seal.transform.position.z);
        yield return 0.2;
        seal.ApplyStun(4f);
        yield return 0.6;
        var stars = FindObjectsByType<StunStars>(FindObjectsSortMode.None).FirstOrDefault();
        Check(stars != null, "dizzy stars appear");
        Shot("stars_before");
        for (int i = 0; i < 30; i++) { seal.transform.position += Vector3.right * 0.1f; yield return 0.0; }
        yield return 0.1;
        Vector2 gap = stars != null ? (Vector2)(stars.transform.position - seal.transform.position) : Vector2.one * 99f;
        Check(Vector2.Distance(gap, Vector2.up * 0.6f) < 0.1f, "the stars stay over Sealy's head after moving 3 units (" + gap.ToString("F2") + ")");
        Shot("stars_after");
        yield return 4.0;
        Check(FindObjectsByType<StunStars>(FindObjectsSortMode.None).Length == 0, "the stars go away");

        // A crate on Sealy: a burst (no words) and damage without the shield, neither with it.
        var crate = Resources.FindObjectsOfTypeAll<FallingCrate>().FirstOrDefault(c => !c.gameObject.scene.IsValid());
        Check(crate != null, "a crate to throw was found");
        for (int shield = 0; crate != null && shield < 2; shield++)
        {
            yield return FloatAtTop();
            var hero = PlayerManagerScript.Instance;
            hero.isInvulnerable = false; hero.playerHealth = 100f;
            if (shield == 1) StartCoroutine(PowerUps.Runner.Instance.Shield(6f));
            yield return 0.1;
            float before = hero.playerHealth;
            var thrown = Instantiate(crate.gameObject, seal.transform.position + Vector3.up * 1.6f, Quaternion.identity);
            bool ouch = false, dizzy = false, hit = false, words = false;
            double until = Now + 2;
            while (Now < until)
            {
                Park();
                if (thrown != null && Vector2.Distance(thrown.transform.position, seal.transform.position) < 1.15f) hit = true;
                bool now = FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Any(p => p.transform.root.name.Contains("Ouch"));
                if ((now && !ouch) || (shield == 1 && hit && !dizzy && Now > until - 1.4 && Now < until - 1.35)) Shot(shield == 1 ? "crate_shield" : "crate_ouch");
                ouch |= now;
                words |= FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Any(p => p.name.StartsWith("Text Random"));
                dizzy |= seal.Stunned;
                yield return 0.0;
            }
            float lost = before - hero.playerHealth;
            string saw = " (touched " + hit + ", ouch " + ouch + ", dizzy " + dizzy + ", health lost " + lost.ToString("0") + ")";
            if (shield == 0) Check(ouch && !words && dizzy && lost > 0f, "no shield: a crate hurts, with a burst but no words" + saw);
            else Check(hit && !ouch && !dizzy && lost <= 0f, "shield: a crate does nothing, no burst" + saw);
            if (thrown != null) Destroy(thrown);
            yield return 1.2;
        }
        PlayerSave.SetAimUpgrade(ownedAim);
    }
}
