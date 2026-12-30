using System.Collections;
using System.Linq;
using UnityEngine;

// Self-test, parts "levels", "winsa" and "winsb": the Wild Sea levels 17-27.
// "levels" checks every new idea by itself; the "wins" parts play each level to its end with strikes a player can make.
// Nothing is won for real, so the saved game stays as it is.
public partial class SealySelfTest
{
    private static float Water { get { float y; PlayArea.TryWaterTop(out y); return y; } }

    private static void Put(float x, float up, Vector2 v)
    {
        var at = new Vector2(LevelPlans.Middle + x, Water + up);
        theBall.transform.position = at;
        ballBody.position = at;
        theBall.Fling(v);
    }

    private static void SealAt(float x, float up)
    {
        seal.transform.position = new Vector3(LevelPlans.Middle + x, Water + up, seal.transform.position.z);
    }

    // The game runs faster for some seconds of its own time; `each` is done every frame.
    private static IEnumerator Run(float gameSeconds, float speed, System.Action each = null, System.Func<bool> until = null)
    {
        float end = Time.time + gameSeconds;
        double limit = Now + gameSeconds + 5;
        while (Time.time < end && Now < limit && (until == null || !until()))
        {
            Time.timeScale = speed;
            if (each != null) each();
            yield return 0.0;
        }
        Time.timeScale = 1f;
    }

    // Wind is measured without crates: one in the way changes the ball's path, and the ring expects a bounce off it.
    private static void NoCrates() { foreach (var c in All<FallingCrate>()) Destroy(c.gameObject); }

    private static void Away() { SealAt(2f, -3f); Put(-2.1f, 4.3f, Vector2.zero); }

    IEnumerator LevelsScript()
    {
        var mode = KickAim.Setting;
        atEnd = () => { KickAim.Setting = mode; RisingTide.Hurry = 1f; BabyPenguin.NoCrates = false; };
        KickAim.Setting = KickAim.Mode.Off;

        // 17: the current goes one way, rests, goes the other way.
        yield return Open(17);
        {
            float right = 0f, left = 0f, rest = 0f, drift = 0f, against = 0f; bool shot = false;
            float last = 0f;
            yield return Run(20f, 3f, () =>
            {
                Put(-2.1f, 4.3f, Vector2.zero);
                float c = Flow.Current, x = seal.transform.position.x - LevelPlans.Middle;
                if (c > 1f) right += Time.deltaTime; else if (c < -1f) left += Time.deltaTime; else if (c == 0f) rest += Time.deltaTime;
                if (Mathf.Abs(c) > 1.5f && Mathf.Abs(last) < 1.5f) SealAt(0f, -2f);
                else if (Mathf.Abs(c) > 1.5f && Mathf.Abs(x) > 1f) { drift = Mathf.Max(drift, x * Mathf.Sign(c)); }
                last = c;
                if (!shot && c > 1.6f) { shot = true; Shot("L17_current"); }
            });
            Check(right > 3f && left > 3f && rest > 3f, "current pushes right " + right.ToString("0.0") + " s, left " + left.ToString("0.0") + " s, rests " + rest.ToString("0.0") + " s");
            Check(drift > 1f, "an idle Sealy drifts with the current (" + drift.ToString("0.0") + ")");
            yield return Run(12f, 3f, () => Put(-2.1f, 4.3f, Vector2.zero), () => Mathf.Abs(Flow.Current) > 1.6f);
            SealAt(0f, -2f);
            float side = Mathf.Sign(Flow.Current), from = seal.transform.position.x;
            yield return Run(0.8f, 1f, () => { Put(-2.1f, 4.3f, Vector2.zero); seal.SetMoveInput(Vector2.left * side); });
            seal.ReleaseMoveInput();
            against = (from - seal.transform.position.x) * side;
            Check(against > 0.6f, "Sealy can swim against it (" + against.ToString("0.0") + " in 0.8 s)");
        }

        // 18: wind on the ball, and the aim counts it in.
        yield return Open(18);
        {
            SealAt(2f, -3f);
            yield return Run(12f, 3f, Away, () => Mathf.Abs(Flow.Wind) > 1.4f);
            Shot("L18_wind");
            float side = Mathf.Sign(Flow.Wind);
            float time;
            Vector2 start = new Vector2(LevelPlans.Middle - side * 0.8f, Water + 1.2f), goal = new Vector2(LevelPlans.Middle, Water + 4f);
            Vector2 v = KickAim.VelocityTo(start, goal, theBall.HitSpeed, theBall.Gravity, Time.fixedDeltaTime, Flow.Wind, out time);
            Vector2 calm = KickAim.VelocityTo(start, goal, theBall.HitSpeed, theBall.Gravity, Time.fixedDeltaTime);
            float near = 9f;
            var touched = ballBody.gameObject.AddComponent<TouchList>();
            // A crate that falls into the way: such a shot is written down and done again. Any other miss counts.
            for (int tries = 0; tries < 8; tries++)
            {
                if (tries > 0)
                {
                    yield return Run(12f, 3f, Away, () => Mathf.Abs(Flow.Wind) < 0.1f);
                    yield return Run(12f, 3f, Away, () => Mathf.Abs(Flow.Wind) > 1.4f);
                    side = Mathf.Sign(Flow.Wind);
                    start.x = LevelPlans.Middle - side * 0.8f;
                    v = KickAim.VelocityTo(start, goal, theBall.HitSpeed, theBall.Gravity, Time.fixedDeltaTime, Flow.Wind, out time);
                    calm = KickAim.VelocityTo(start, goal, theBall.HitSpeed, theBall.Gravity, Time.fixedDeltaTime);
                }
                near = 9f; touched.crate = false; touched.names = "";
                NoCrates();
                Put(-side * 0.8f, 1.2f, v);
                Vector2 before = ballBody.position;
                yield return Run(0.8f, 1f, () => { NoCrates(); near = Mathf.Min(near, SegmentDistance(goal, before, ballBody.position)); before = ballBody.position; });
                if (near < 0.15f) break;
                Note("aimed strike in wind " + near.ToString("0.00") + " off, touched" + touched.names);
                if (!touched.crate) break;
            }
            Check(near < 0.15f && (calm - v).magnitude > 0.1f, "an aimed strike in wind goes through its target (" + near.ToString("0.00") + " off)");

            // Six shots: where the ring was right after the hit, and where the ball first came down.
            // The ring cannot know a crate that falls into the way later: such a shot is written down and done again.
            string list = ""; float worst = 0f;
            int clean = 0;
            for (int n = 0, tries = 0; n < 6 && tries < 14; tries++)
            {
                if (tries % 2 == 0)
                {
                    yield return Run(12f, 3f, Away, () => Mathf.Abs(Flow.Wind) < 0.1f);
                    yield return Run(12f, 3f, Away, () => Mathf.Abs(Flow.Wind) > 1.49f);
                }
                side = Mathf.Sign(Flow.Wind);
                float hitAt = -side * (0.1f + 0.08f * n);
                NoCrates();
                yield return 0.0;
                Put(hitAt, 0.5f, new Vector2(-side * 0.1f * n, 5f + 0.4f * n));
                float windThen = Flow.Wind;
                touched.crate = false; touched.names = "";
                yield return 0.1;
                float spot = theBall.GetComponent<BallLandingMarker>().PredictedSpot.x - LevelPlans.Middle, landed = 0f, lowest = 9f;
                bool fell = false, bounced = false;
                yield return Run(3f, 1f, () =>
                {
                    NoCrates();
                    float vy = ballBody.linearVelocity.y;
                    if (vy < -1f) fell = true;
                    if (fell && vy > 0f) bounced = true;
                    if (fell && !bounced && ballBody.position.y - Water < lowest) { lowest = ballBody.position.y - Water; landed = ballBody.position.x - LevelPlans.Middle; }
                }, () => bounced);
                string shotText = " " + hitAt.ToString("0.0") + ":" + spot.ToString("0.00") + "/" + landed.ToString("0.00");
                if (Mathf.Abs(spot - landed) > 0.15f || touched.crate) Note("ring shot" + shotText + ", wind " + windThen.ToString("0.0") + " to " + Flow.Wind.ToString("0.0") + ", touched" + touched.names);
                if (touched.crate) continue;
                worst = Mathf.Max(worst, Mathf.Abs(spot - landed));
                list += shotText;
                n++; clean++;
            }
            Destroy(touched);
            Check(clean == 6 && worst < 0.15f, "the landing ring is right in wind (hit at: ring/landed" + list + ", worst " + worst.ToString("0.00") + ")");
        }

        // 19: both, always opposite.
        yield return Open(19);
        {
            bool opposite = true, both = false, shot = false;
            yield return Run(18f, 3f, () =>
            {
                Away();
                if (Flow.Wind * Flow.Current > 0f) opposite = false;
                if (Mathf.Abs(Flow.Wind) > 1.4f && Mathf.Abs(Flow.Current) > 1.6f) { both = true; if (!shot) { shot = true; Shot("L19_storm"); } }
            });
            Check(opposite && both, "storm: water and wind push opposite ways");
        }

        // 20: thin ice.
        yield return Open(20);
        {
            var ice = All<Ice>().Where(i => i.IsSheet && !i.IsThick).OrderBy(i => i.transform.position.x).ToArray();
            Check(ice.Length == 5, "the water is covered with thin ice (" + ice.Length + " pieces)");
            yield return Run(12f, 4f, Away);      // the start's ball may have broken one
            SealAt(0f, -2.4f);
            float highest = -9f;
            yield return Run(3f, 1.5f, () => { Put(-2.1f, 4.3f, Vector2.zero); seal.SetMoveInput(Vector2.up * 0.4f); highest = Mathf.Max(highest, seal.transform.position.y - Water); });
            Check(!ice[2].Broken && !seal.InAir && highest < -0.2f, "a slow Sealy stays under the ice (" + highest.ToString("0.00") + ")");
            Shot("L20_under_ice");
            SealAt(0f, -2.4f);
            seal.ReleaseMoveInput(); yield return Run(0.3f, 1f, () => { Put(-2.1f, 4.3f, Vector2.zero); SealAt(0f, -2.4f); });
            yield return Run(2f, 1f, () => { Put(-2.1f, 4.3f, Vector2.zero); seal.SetMoveInput(Vector2.up); }, () => seal.InAir);
            seal.ReleaseMoveInput();
            Check(ice[2].Broken && seal.InAir && seal.MoveVelocity.y > 3f, "a fast Sealy breaks through and leaps (" + seal.MoveVelocity.y.ToString("0.0") + ")");
            yield return 0.1; Shot("L20_break");
            yield return Run(2f, 1f, () => Put(-2f, 4.3f, Vector2.zero), () => !seal.InAir);
            SealAt(2f, -3f);
            Put(-1f, 1.2f, Vector2.down * 4f);
            yield return Run(0.8f, 1f, () => SealAt(2f, -3f));
            Check(ice[1].Broken, "the ball breaks thin ice");
            yield return Run(12f, 4f, Away);
            Check(ice.All(i => !i.Broken), "the ice freezes again");
            var ledge = All<Ice>().First(i => !i.IsSheet);
            int points = GameManagerScript.Instance.playerGameEndPoints;
            Put(ledge.transform.position.x - LevelPlans.Middle, 1.2f, Vector2.up * 6f);
            yield return Run(1f, 1f, () => SealAt(2f, -3f));
            Check(ledge.Broken && GameManagerScript.Instance.playerGameEndPoints == points + 1, "a broken ice ledge takes its penguin down");
        }

        // 21: thick ice.
        yield return Open(21);
        {
            Shot("L21_thick");
            var ledge = All<Ice>().First(i => !i.IsSheet);
            string seen = "";
            for (int n = 0; n < 3; n++)
            {
                Put(ledge.transform.position.x - LevelPlans.Middle, 1f, Vector2.up * 7f);
                yield return Run(0.25f, 1f, () => SealAt(0f, -3f));
                yield return Run(0.2f, 1f, Away);
                seen += " " + ledge.Hits + (ledge.Broken ? "x" : "");
                if (n == 1) Shot("L21_cracked");
            }
            Check(seen == " 1 2 3x", "thick ice breaks at the third hit (" + seen + " )");
            var tile = All<Ice>().First(i => i.IsSheet);
            float x = tile.transform.position.x - LevelPlans.Middle;
            Put(x, 0.4f, Vector2.zero);
            yield return Run(0.5f, 1f, () => SealAt(x, -2.4f));
            int had = tile.Hits;
            float up = 0f;
            yield return Run(1.2f, 1f, () => { seal.SetMoveInput(Vector2.up); up = Mathf.Max(up, ballBody.position.y - Water); });
            seal.ReleaseMoveInput();
            Check(tile.Hits > had && up > 1.2f, "a knock from below cracks thick ice and throws the ball up (" + up.ToString("0.0") + ")");
        }

        // 22: bumpers.
        yield return Open(22);
        {
            Shot("L22_bumpers");
            var b = All<Bumper>().OrderByDescending(p => p.transform.position.y).Last();
            Put(b.transform.position.x - LevelPlans.Middle + 0.2f, 1f, Vector2.up * 5f);
            float fastest = 0f;
            yield return Run(0.6f, 1f, () => { SealAt(2f, -3f); if (ballBody.linearVelocity.y < 0f) fastest = Mathf.Max(fastest, ballBody.linearVelocity.magnitude); });
            Check(fastest > 7.5f, "a bumper sends a slow ball off fast (" + fastest.ToString("0.0") + ")");
        }

        // 23: moving and breakable.
        yield return Open(23);
        {
            Shot("L23_glass");
            var mover = All<Slider2D>().First();
            float lowX = 9f, highX = -9f;
            yield return Run(8f, 4f, () => { Away(); lowX = Mathf.Min(lowX, mover.transform.position.x); highX = Mathf.Max(highX, mover.transform.position.x); });
            Check(highX - lowX > 2f, "a bumper moves (" + (highX - lowX).ToString("0.0") + ")");
            var glass = All<Bumper>().First(p => p.Breaks);
            mover.gameObject.SetActive(false);
            int hits = 0;
            for (; hits < 6 && glass != null; hits++)
            {
                Vector2 at = glass.transform.position;
                Put(at.x - LevelPlans.Middle, at.y - Water - 1f, Vector2.up * 6f);
                yield return Run(0.25f, 1f, () => SealAt(2f, -3f));
                yield return Run(0.2f, 1f, Away);
                if (hits == 1) Shot("L23_cracked");
            }
            Check(glass == null && hits == 3, "a glass bumper breaks at hit " + hits);
        }

        // 24: guard the baby.
        yield return Open(24);
        {
            var baby = All<BabyPenguin>().First();
            float before = 0f, after = 0f; bool shot = false;
            yield return Run(20f, 3f, () =>
            {
                Put(-2f, 4.3f, Vector2.zero); SealAt(2f, -3f);
                var c = All<FallingCrate>().FirstOrDefault();
                if (!shot && c != null && c.transform.position.y < Water + 3.5f) { shot = true; Shot("L24_baby"); }
                if (baby.HitCount == 0) before = baby.Health; else if (after == 0f) after = baby.Health;
            }, () => after > 0f);
            Check(baby.HitCount > 0 && before - after > BabyPenguin.LostPerHit - 0.6f, "a crate from the sky sets the baby back (" + before.ToString("0.0") + " to " + after.ToString("0.0") + ")");
            BabyPenguin.NoCrates = true;
            foreach (var e in All<EnemyManagerScript>()) e.gameObject.SetActive(false);      // they throw too
            foreach (var c in All<FallingCrate>()) Destroy(c.gameObject);
            SealAt(0f, -2.2f);
            yield return Run(1.5f, 1f, () => { Put(-2f, 4.3f, Vector2.zero); seal.SetMoveInput(Vector2.up); });
            seal.ReleaseMoveInput();
            Check(!seal.InAir, "Sealy cannot leap through the baby's floe");
            yield return Run(50f, 5f, () => Away(), () => baby.Well);
            yield return 0.5; Shot("L24_well");
            yield return Run(3f, 1f, Away);
            Check(baby.Well && GameManagerScript.Instance.playerGameEndPoints == 1, "the baby gets well and the level is won");
            BabyPenguin.NoCrates = false;
        }

        // 25: the boat.
        yield return Open(25);
        {
            Shot("L25_boat");
            var boat = All<Boat>().FirstOrDefault();
            if (boat == null) { Check(false, "level 25 starts with its boat (" + GameManagerScript.Instance.playerGameEndPoints + " points already)"); yield break; }
            var crew = boat.GetComponentsInChildren<EnemyManagerScript>();
            Check(crew.Length == 2 && GameManagerScript.Instance.playerGameEndPoints == 0 && crew.All(e => e.enemyHealth + e.enemyArmorHP == crew[0].enemyHealth + crew[0].enemyArmorHP), "two penguins on the boat, nobody hurt yet (" + string.Join(", ", crew.Select(e => (e.enemyHealth + e.enemyArmorHP).ToString("0")).ToArray()) + ")");
            boat.GetComponent<Slider2D>().enabled = false;
            float bx = boat.transform.position.x - LevelPlans.Middle;
            SealAt(bx, -2.4f);
            yield return Run(1.5f, 1f, () => { Put(-2f, 4.3f, Vector2.zero); seal.SetMoveInput(Vector2.up); });
            seal.ReleaseMoveInput();
            Check(!seal.InAir && seal.transform.position.y < Water - 0.3f, "Sealy cannot leap through the boat");
            float health = crew.Sum(e => e.enemyHealth);
            var victim = crew[0].GetComponent<Collider2D>().bounds.center;
            Put(victim.x - LevelPlans.Middle, 3.2f, Vector2.down * 6f);
            yield return Run(0.8f, 1f, () => SealAt(2.2f, -3f));
            Check(crew.Sum(e => e != null ? e.enemyHealth : 0f) < health, "a ball from above hits the crew");
            // Dropped on the deck, five times: it must come off by itself, between the crew too.
            // One drop may hurt one penguin once, never beat the crew. They get well before each drop, so the floor stays.
            float slowest = 0f, dearest = 0f;
            for (int n = 0; n < 5; n++)
            {
                Put(bx + new[] { 0f, 0.1f, -0.1f, 0.9f, -0.9f }[n], 1.2f, Vector2.zero);
                float start = Time.time, nextNote = 0f;
                foreach (var e in crew) e.enemyHealth = 5f;
                float full = crew.Sum(e => e.enemyHealth + e.enemyArmorHP);
                string path = "";
                yield return Run(8f, 2f, () =>
                {
                    SealAt(2.2f, -3f);
                    if (Time.time < nextNote) return;
                    nextNote = Time.time + 0.2f;
                    path += " " + (ballBody.position - (Vector2)boat.transform.position).ToString("F1");
                }, () => ballBody.position.y < Water + 0.6f && Mathf.Abs(ballBody.position.x - boat.transform.position.x) > 1.2f);
                float took = Time.time - start, lost = full - crew.Sum(e => e.enemyHealth + e.enemyArmorHP);
                if (took > 5f || lost > 1f) Note("deck drop " + n + ": " + took.ToString("0.0") + " s, crew lost " + lost.ToString("0") + ", way" + path);
                slowest = Mathf.Max(slowest, took); dearest = Mathf.Max(dearest, lost);
            }
            Check(dearest <= 1f, "one ball hurts the crew once at most (" + dearest.ToString("0") + ")");
            Check(slowest < 5f, "the ball does not stay on the deck (off after " + slowest.ToString("0.0") + " s at most)");
        }

        // 26: the raft.
        yield return Open(26);
        {
            Shot("L26_fire");
            var raft = All<Raft>().First();
            var hero = PlayerManagerScript.Instance;
            hero.isInvulnerable = false; hero.playerHealth = 80f;
            yield return Run(3f, 2f, () => { SealAt(raft.transform.position.x - LevelPlans.Middle, -1.6f); Put(-2f, 4.3f, Vector2.zero); });
            Check(raft.HurtCount == 0, "diving under the raft is safe");
            float had = hero.playerHealth;
            yield return Run(1f, 1f, () => { SealAt(raft.transform.position.x - LevelPlans.Middle, -0.4f); Put(-2f, 4.3f, Vector2.zero); }, () => raft.HurtCount > 0);
            Shot("L26_hurt");
            Check(raft.HurtCount == 1 && hero.playerHealth < had - 8f, "touching it hurts (" + had.ToString("0") + " to " + hero.playerHealth.ToString("0") + ")");
            hero.isInvulnerable = true;
            float high = 0f;
            Put(raft.transform.position.x - LevelPlans.Middle, 1f, Vector2.down * 2f);
            yield return Run(1.2f, 1f, () => { SealAt(2.2f, -3f); high = Mathf.Max(high, Time.timeSinceLevelLoad > 0f ? ballBody.position.y - Water : 0f); });
            Check(high > 1.2f, "the raft tosses the ball back up (" + high.ToString("0.0") + ")");
        }

        // 27: the tide.
        yield return Open(27);
        {
            var tide = All<RisingTide>().First();
            var hero = PlayerManagerScript.Instance;
            yield return Run(3f, 1f, Away);
            Shot("L27_tide");
            hero.isInvulnerable = false; hero.playerHealth = 90f;
            RisingTide.Hurry = 6f;
            yield return Run(12f, 1f, () => { Away(); hero.isInvulnerable = false; }, () => hero.playerHealth < 89f);
            Check(hero.playerHealth < 89f && hero.playerHealth > 60f, "a penguin that reaches the water bites (90 to " + hero.playerHealth.ToString("0") + ")");
            hero.isInvulnerable = true;
            int most = 0;
            yield return Run(60f, 2f, () => { SealAt(2f, -3f); Put(0f, 0.4f, Vector2.zero); most = Mathf.Max(most, tide.GetComponentsInChildren<EnemyManagerScript>().Length); }, () => tide.Finish != null && tide.Finish.localPosition.y < 2.7f);
            Check(tide.Finish != null && tide.Finish.localPosition.y < 2.7f, "after " + tide.Passed + " floors the finish line comes down (most penguins at once " + most + ")");
            yield return Run(0.5f, 1f, () => { SealAt(2f, -3f); Put(0f, 0.4f, Vector2.zero); });
            Check(GameManagerScript.Instance.playerGameEndPoints == 0, "not won before it is touched");
            Shot("L27_finish");
            Put(0f, 1f, Vector2.up * 9f);
            yield return Run(1f, 1f, () => SealAt(2f, -3f));
            Check(GameManagerScript.Instance.playerGameEndPoints == 1, "touching the finish line wins");
            RisingTide.Hurry = 1f;
        }
    }

    // A strike a leaping Sealy can make that reaches the target without touching a wall, ledge or bumper on the way.
    private static bool ClearShot(Vector2 target, out Vector2 from, out Vector2 v, out float time)
    {
        time = 0f;
        int walls = 1 << LayerMask.NameToLayer("Wall");
        foreach (float up in new[] { 1.2f, 1.9f, 2.5f })
            for (int i = 0; i <= 10; i++)
            {
                from = new Vector2(LevelPlans.Middle - 2f + 0.4f * i, Water + up);
                if (Physics2D.OverlapCircle(from, 0.26f, walls) != null || Vector2.Distance(from, target) < 0.7f) continue;
                bool over;
                v = KickAim.Way(from, target, theBall.HitSpeed, theBall.Gravity, Time.fixedDeltaTime, Flow.Wind, out time, out over);
                if (KickAim.IsClear(from, target, v, new Vector2(Flow.Wind, theBall.Gravity), time)) return true;
            }
        from = v = Vector2.zero;
        return false;
    }

    private static bool trace;               // -sealyPart win18: one level, with the way of the first missed strikes
    private static readonly ContactPoint2D[] touching = new ContactPoint2D[8];

    // One strike at a time at a penguin (or crate), from where a leaping Sealy can meet the ball. No clear way: any strike.
    IEnumerator PlayThrough(int first, int last)
    {
        var mode = KickAim.Setting;
        atEnd = () => { KickAim.Setting = mode; RisingTide.Hurry = 1f; };
        KickAim.Setting = KickAim.Mode.Off;
        for (int level = first; level <= last; level++)
        {
            var plan = LevelPlans.Of(level);
            int goal = plan.special == LevelPlans.Special.None ? plan.floors.Sum(f => f.Sum(p => p.penguins.Length)) : 1;
            yield return Open(level);
            if (plan.special == LevelPlans.Special.Tide) RisingTide.Hurry = 3f;
            int strikes = 0, stuck = 0, floor = 1;
            float began = Time.time, nextStrike = 0f, calmAt = 0f, stillSince = Time.time;
            float bottom = Water;
            double limit = Now + 34;
            int blind = 0;
            string way = "";
            Shot("L" + level + "_floor1");
            float shotAt = -1f;
            while (Now < limit && GameManagerScript.Instance.playerGameEndPoints < goal)
            {
                Time.timeScale = 3f;
                PlayerManagerScript.Instance.isInvulnerable = true;
                PlayerManagerScript.Instance.playerEnergy = 100f;
                yield return 0.0;
                if (TapReceiver.gameInputBlocked || !theBall.IsLoose || !theBall.enabled) { nextStrike = Time.time + 0.5f; stillSince = Time.time; continue; }
                SealAt(-2f, -3.2f);
                if (Water > bottom + 5f) { bottom = Water; floor++; shotAt = Time.time + 1.2f; }
                if (shotAt > 0f && Time.time > shotAt) { shotAt = -1f; Shot("L" + level + "_floor" + floor); }

                if (trace && strikes > 12 && strikes < 20)
                {
                    way += " " + (ballBody.position - new Vector2(LevelPlans.Middle, Water)).ToString("F2");
                    for (int i = ballBody.GetContacts(touching) - 1; i >= 0; i--) way += "<" + touching[i].collider.name + "/" + touching[i].otherCollider.name + ">";
                }

                // A ball that hangs in one place in the air for 4 seconds is stuck.
                if (ballBody.linearVelocity.magnitude > 0.8f || ballBody.position.y < Water + 0.9f) stillSince = Time.time;
                else if (Time.time - stillSince > 4f) { stuck++; stillSince = Time.time; }

                if (Time.time < nextStrike) continue;
                nextStrike = Time.time + 0.9f;
                Vector2? to = null;
                if (plan.special == LevelPlans.Special.Baby)
                {
                    var crate = All<FallingCrate>().Where(c => c.transform.position.y > Water + 1.3f).OrderBy(c => c.transform.position.y).FirstOrDefault();
                    if (crate == null) { nextStrike = Time.time + 0.05f; continue; }
                    to = (Vector2)crate.transform.position + crate.GetComponent<Rigidbody2D>().linearVelocity * 0.3f;
                }
                else if (plan.special == LevelPlans.Special.Tide)
                {
                    var tide = All<RisingTide>().First();
                    if (tide.Finish != null && tide.Finish.localPosition.y < 2.7f) to = tide.Finish.position + Vector3.up * 0.5f;
                }
                if (to == null)
                {
                    var alive = All<EnemyManagerScript>().Where(p => p.enemyHealth > 0f && p.GetComponentInParent<EnemyFall>() == null && p.transform.position.y < Water + 5f)
                        .OrderBy(p => p.transform.position.y).ToArray();
                    if (alive.Length == 0) continue;
                    var e = alive[strikes % alive.Length];
                    to = e.GetComponent<Collider2D>().bounds.center;
                }
                Vector2 from, v;
                float fly;
                if (!ClearShot(to.Value, out from, out v, out fly))
                {
                    blind++;
                    from = new Vector2(LevelPlans.Middle + new[] { -1.4f, 0.9f, -0.5f, 1.6f, 0.2f }[blind % 5], Water + 1.2f);
                    float a = (50f + blind * 37 % 80) * Mathf.Deg2Rad;
                    v = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * theBall.HitSpeed;
                }
                if (trace && way != "") { Note(way); way = ""; }
                nextStrike = Time.time + Mathf.Max(0.9f, fly + 0.5f);      // let a high one come down
                Put(from.x - LevelPlans.Middle, from.y - Water, v);
                theBall.Kick(v, seal);          // the player's own aimed strike: it also ends the ball passing through penguins
                strikes++;
                if (trace && strikes > 12 && strikes < 20) way = "strike " + strikes + " at " + (to.Value - new Vector2(LevelPlans.Middle, Water)).ToString("F2") + " speed " + v.ToString("F1") + " wind " + Flow.Wind.ToString("0.0") + ":";
            }
            Time.timeScale = 1f;
            RisingTide.Hurry = 1f;
            int points = GameManagerScript.Instance.playerGameEndPoints;
            Check(points == goal, "level " + level + " " + LevelInfo.TitleOf(level) + " can be won: " + points + " of " + goal + " points, " + strikes + " strikes (" + blind + " without a clear way), " + (Time.time - began).ToString("0") + " s, floors " + floor + ", ball stuck " + stuck + "x");
            if (points < goal) Shot("L" + level + "_lost");
            Check(stuck == 0, "level " + level + ": the ball never hangs in the air");
        }
    }
}

/// <summary>Test only: what the ball bumped into.</summary>
public class TouchList : MonoBehaviour
{
    public bool crate;
    public string names = "";

    private void OnCollisionEnter2D(Collision2D c)
    {
        names += " " + c.collider.name;
        if (c.collider.GetComponentInParent<FallingCrate>() != null) crate = true;
    }
}
