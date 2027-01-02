using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The steps the self-test plays. Rewritten for each check. Waits are in real seconds.
public partial class SealySelfTest
{
    private static void ClaimAd()
    {
        var claim = FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
            .FirstOrDefault(b => { var t = b.GetComponentInChildren<TMPro.TextMeshProUGUI>(); return t != null && t.text == "CLAIM REWARD"; });
        if (claim != null) claim.onClick.Invoke();
    }

    private static ParticleSystem[] TailBubbles()
    {
        return FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Where(p => p.transform.parent == null && p.name.Contains("Bubbles Whirl")).ToArray();
    }

    private static UnityEngine.UI.Button ShopButton(string text)
    {
        return FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
            .FirstOrDefault(b => b.GetComponentInChildren<TMPro.TextMeshProUGUI>() != null && b.GetComponentInChildren<TMPro.TextMeshProUGUI>().text == text);
    }

    private static UnityEngine.UI.Button AimBuyButton()
    {
        return FindObjectsByType<UnityEngine.UI.Button>(FindObjectsSortMode.None)
            .FirstOrDefault(b => b.transform.parent.name == "Card" && b.transform.parent.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Any(t => t.text == "LONGER\nAIM"));
    }

    // Parts that do not depend on each other: run one with -sealyPart, or several copies of the game at once.
    // Only "menu" may earn coins and only "power" may use power-ups: copies share the saved game.
    IEnumerator Script(string part)
    {
        bool all = part == null || part == "all";
        yield return 3.0;
        if (all || part == "menu") yield return MenuAndAds();
        if (all || part == "boss") yield return BossFloor();
        if (all || part == "power") yield return PowerMenuAndPowers();
        if (all || part == "look") yield return Looks();
        if (all || part == "bosses") yield return SeveralBosses();
        if (all || part == "aim") yield return AimScript();
        if (all || part == "phone") yield return PhoneFeedback();
        if (all || part == "seal") yield return SealScript();
        if (all || part == "tuf") yield return TufScript();
        if (all || part == "picks") yield return PicksScript();
        if (all || part == "sets") yield return SetsScript();
        if (all || part == "prizes") yield return PrizesScript();
        if (all || part == "lessons") yield return LessonsScript();
        if (all || part == "puppets") yield return PuppetPart();
        if (all || part == "levels") yield return LevelsScript();
        int one;
        if (part != null && part.StartsWith("win") && int.TryParse(part.Substring(3), out one)) { trace = true; yield return PlayThrough(one, one); }
        if (all || part == "winsa") yield return PlayThrough(17, 22);
        if (all || part == "winsb") yield return PlayThrough(23, 27);
    }

    IEnumerator MenuAndAds()
    {
        SceneManager.LoadScene("MainMenuScene"); yield return 3.0;
        Shot("menu");
        var homeButtons = new[] { "Survival", "Shop", "Armoury" }.Select(n => GameObject.Find(n)).ToArray();
        Check(homeButtons.All(g => g != null) && homeButtons[0].transform.position.y > homeButtons[1].transform.position.y
              && homeButtons[1].transform.position.y > homeButtons[2].transform.position.y, "menu order: SURVIVAL, SHOP, ARMOURY under PLAY");
        var version = GameObject.Find("Version") != null ? GameObject.Find("Version").GetComponent<TMPro.TMP_Text>() : null;
        bool inside = false; string place = "";
        if (version != null)
        {
            version.ForceMeshUpdate();
            var canvas = version.canvas.rootCanvas;
            var eye = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;     // an overlay canvas can still have a camera set: it does not use it
            Vector2 low = RectTransformUtility.WorldToScreenPoint(eye, version.transform.TransformPoint(version.textBounds.min));
            Vector2 high = RectTransformUtility.WorldToScreenPoint(eye, version.transform.TransformPoint(version.textBounds.max));
            inside = low.x > Screen.width * 0.7f && high.x < Screen.width && low.y > 0f && high.y < Screen.height * 0.1f;
            place = ", " + low.ToString("0") + " to " + high.ToString("0") + " of " + Screen.width + " x " + Screen.height + ", " + canvas.renderMode + (canvas.worldCamera != null ? " with a camera" : "");
        }
        Check(version != null && version.text == "v" + Application.version && inside, "the menu shows the version in the corner (" + (version != null ? version.text : "none") + place + ")");
        var xmas = FindObjectsByType<AudioToggle>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault(t => t.kind == AudioToggle.Kind.Christmas);
        Check(xmas != null, "settings has a CHRISTMAS switch");
        if (xmas != null)
        {
            var card = xmas.transform.parent;
            var popup = card; while (popup.parent != null && popup.parent.name != "SealyMenu") popup = popup.parent;
            popup.gameObject.SetActive(true); yield return 0.5;
            Shot("settings");
            popup.gameObject.SetActive(false);
        }
        ArmouryScreen.Open(); yield return 0.6;
        Shot("armoury");
        ArmouryScreen.Close();

        // Shop, BOOST: buy the longer aim range. The saved coins and upgrades are put back afterwards.
        {
            int before = PlayerSave.Coins;     // the wins below pay real coins into the saved game: put it back at the end
            atEnd = () => { PlayerPrefs.SetInt("sealy.coins", before); PlayerPrefs.Save(); };
            int coins = PlayerSave.Coins, aim = PlayerSave.AimUpgrade, prices = KickAim.UpgradePrices.Sum();
            PlayerSave.SetAimUpgrade(0);
            PlayerSave.AddCoins(prices);
            SealyShop.Open(); yield return 0.4;
            ShopButton("BOOST").onClick.Invoke(); yield return 0.4;
            Shot("shop_boost");
            float reach = KickAim.Reach;
            int taps = 0;
            string steps = reach.ToString("0.00");
            while (taps < 10)
            {
                var buy = AimBuyButton();
                if (buy == null || !buy.interactable) break;
                buy.onClick.Invoke(); taps++;
                steps += " " + KickAim.Reach.ToString("0.00");
                yield return 0.2;
            }
            Check(taps == KickAim.UpgradePrices.Length && PlayerSave.Coins == coins, "the shop sells " + taps + " aim upgrades for " + prices + " coins (coins " + coins + " -> " + PlayerSave.Coins + ")");
            Check(Mathf.Abs(reach - KickAim.FirstReach) < 0.01f && KickAim.Reach > reach && KickAim.Reach < 1.9f, "aim range grows to a maximum (" + steps + ")");
            Shot("shop_boost_max");
            SealyShop.Close();
            PlayerSave.SetAimUpgrade(aim);
        }
        WorldMap.Open(); yield return 1.0;
        var sr = FindFirstObjectByType<UnityEngine.UI.ScrollRect>();
        if (sr != null) { sr.verticalNormalizedPosition = 0.3f; yield return 0.4; Shot("map_mid"); }
        WorldMap.Close();

        // Ads: CONTINUE after losing, 2X COINS after winning.
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(9)); yield return 2.5;
        {
            var hero = PlayerManagerScript.Instance; var game = GameManagerScript.Instance;
            game.gameEndCondition = 999;
            float full = hero.playerHealth;
            hero.playerTotalPoints = 40; int coins0 = PlayerSave.Coins;
            hero.EditPlayerHealth(false, 99999f); yield return 1.8;
            Check(game != null && GameObject.Find("AdContinue") != null && Time.timeScale == 0f, "game over offers WATCH AD: CONTINUE");
            Check(PlayerSave.Coins == coins0 + 40, "losing pays the 40 coins once");
            Shot("ad_lose");
            GameObject.Find("AdContinue").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return 1.0;
            Check(SealyAds.Showing && hero.playerHealth <= 0f, "no revive before the ad ends");
            Shot("ad_playing");
            yield return 5.0; ClaimAd(); yield return 0.5;
            Check(!GameUIManagerScript.Instance.gameOverPanel.activeSelf && Time.timeScale > 0.9f && hero.playerHealth >= full - 0.5f, "ad continues the level with full health (" + hero.playerHealth + "/" + full + ")");
            Check(hero.isInvulnerable, "short shield after continuing");
            Shot("ad_continued");
            yield return 6.5;
            Check(!hero.isInvulnerable, "that shield ends");
            hero.playerTotalPoints = 55;
            hero.EditPlayerHealth(false, 99999f); yield return 1.8;
            Check(GameUIManagerScript.Instance.gameOverPanel.activeSelf && GameObject.Find("AdContinue") == null, "only one continue per try");
            Check(PlayerSave.Coins == coins0 + 55, "coins after a continue are not paid twice (" + (PlayerSave.Coins - coins0) + ")");
            Shot("ad_lose_again");

            Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(9)); yield return 2.5;
            PlayerManagerScript.Instance.playerTotalPoints = 70; coins0 = PlayerSave.Coins;
            GameManagerScript.Instance.WinLevel(); yield return 1.8;
            Check(GameObject.Find("AdDouble") != null && PlayerSave.Coins == coins0 + 70, "win offers WATCH AD: 2X COINS");
            System.Func<float> trophyGap = () => ((RectTransform)GameObject.Find("Trophy").transform).anchoredPosition.y - ((RectTransform)GameObject.Find("PointsLabel").transform).anchoredPosition.y;
            Check(trophyGap() > 150f, "trophy sits above POINTS (" + trophyGap().ToString("0") + ")");
            Shot("ad_win");
            GameObject.Find("AdDouble").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return 6.0;
            ClaimAd(); yield return 1.8;
            Check(PlayerSave.Coins == coins0 + 140 && GameObject.Find("AdDouble") == null, "ad doubles the win coins once (+" + (PlayerSave.Coins - coins0) + ")");
            Check(trophyGap() > 150f && trophyGap() < 190f, "trophy still in place after doubling (" + trophyGap().ToString("0") + ")");
            Shot("ad_win_doubled");

            Time.timeScale = 1f; SceneManager.LoadScene(SurvivalMode.SceneName); yield return 2.5;
            PlayerManagerScript.Instance.EditPlayerHealth(false, 99999f); yield return 1.0;
            Check(GameObject.Find("AdContinue") != null, "survival offers CONTINUE");
            if (GameObject.Find("AdContinue") != null)
            {
                GameObject.Find("AdContinue").GetComponent<UnityEngine.UI.Button>().onClick.Invoke(); yield return 6.0;
                ClaimAd(); yield return 0.3;
                var pill = GameObject.Find("WavePill").GetComponentInChildren<TMPro.TextMeshProUGUI>();
                string clock = pill.text; yield return 2.2;
                Check(pill.text != clock, "survival clock runs on after CONTINUE (" + clock + " then " + pill.text + ")");
            }
        }

    }

    IEnumerator BossFloor()
    {
        // Boss level: bear art, idle life, warning, pause hides boss bar.
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(16)); yield return 2.5;
        if (PlayerManagerScript.Instance != null) { PlayerManagerScript.Instance.isInvulnerable = true; PlayerManagerScript.Instance.playerHealth = 9999; }
        var pb = FindObjectsByType<PolarBearScript>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        // Play up to the real boss floor: earn points the way the game does until the boss shows up.
        GameManagerScript.Instance.gameEndCondition = 999;   // test only: stay on the level for the shots
        // Earn points the way the game does until the boss floor's boss is out (max 20 points).
        for (int lastFloor = 0; lastFloor < 20 && !FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Any(e => e.IsBoss); lastFloor++)
        {
            GameManagerScript.Instance.AddGameEndPoints(1);
            yield return 0.4;
        }
        pb = FindObjectsByType<PolarBearScript>(FindObjectsSortMode.None).FirstOrDefault() ?? pb;
        Note("boss floor reached: " + (pb != null && pb.gameObject.activeInHierarchy) + ", end points " + GameManagerScript.Instance.playerGameEndPoints);
        yield return 2.0;
        Check(pb != null && pb.GetComponent<BossLife>() != null, "boss has idle/angry life");
        double introWait = Now + 8;
        while (Now < introWait && GameObject.Find("BossIntro") == null) yield return 0.0;
        Check(GameObject.Find("BossIntro") != null, "boss intro plays (black bars)");
        yield return 1.0;
        Note("intro close-up camera size " + Camera.main.orthographicSize.ToString("0.00") + ", timeScale " + Time.timeScale);
        Shot("boss_intro");
        introWait = Now + 6;
        while (Now < introWait && GameObject.Find("BossIntro") != null) yield return 0.0;
        Check(GameObject.Find("BossIntro") == null && Time.timeScale > 0.5f, "intro ends and the game goes on");
        yield return 1.0;
        Check(Camera.main.orthographicSize > 5.5f, "camera zooms out on the boss floor (size " + Camera.main.orthographicSize.ToString("0.00") + ")");
        yield return 1.0;
        if (pb != null)
        {
            var feetSr = pb.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.name == "EnemySprite");
            float feet = feetSr != null ? feetSr.bounds.min.y : 999f;
            bool onLedge = Physics2D.RaycastAll(new Vector2(feetSr != null ? feetSr.bounds.center.x : 0f, feet + 0.15f), Vector2.down, 0.4f)
                .Any(h => h.collider != null && h.collider.name.StartsWith("Platform"));
            Check(onLedge, "bear stands on a platform (feet y " + feet.ToString("0.00") + ")");
            float headVp = Camera.main.WorldToViewportPoint(new Vector3(0f, feetSr.bounds.max.y, 0f)).y;
            Check(headVp <= 0.91f, "whole bear visible under the HUD (head at " + headVp.ToString("0.00") + " of screen)");
        }
        var bossSprite = pb != null ? pb.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.name == "EnemySprite") : null;
        Check(bossSprite != null && bossSprite.sprite != null && bossSprite.sprite.texture.name.Contains("polar"), "Polar King uses the bear picture (" + (bossSprite != null && bossSprite.sprite != null ? bossSprite.sprite.texture.name : "none") + ")");
        yield return 1.0;
        float x0 = pb != null ? pb.transform.position.x : 0f;
        // The furthest it gets from the start: it may turn round and be back near it at the end.
        float walked = 0f;
        double walkEnd = Now + 2.5;
        while (Now < walkEnd) { if (pb != null) walked = Mathf.Max(walked, Mathf.Abs(pb.transform.position.x - x0)); yield return 0.0; }
        Check(walked > 0.2f, "bear walks on its ledge (moved " + walked.ToString("0.00") + ")");
        Check(GameObject.Find("Platform (bear walk)") != null, "long snowy ledge for the bear");
        if (pb != null)
        {
            var bsr = pb.GetComponentsInChildren<SpriteRenderer>().FirstOrDefault(r => r.name == "EnemySprite");
            float bfeet = bsr != null ? bsr.bounds.min.y : 0f;
            int below = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Count(e => !e.IsBoss && e.enemyHealth > 0f && e.transform.position.y < bfeet - 0.8f
                && Camera.main.WorldToViewportPoint(e.transform.position).y > 0f);
            Note("L16 penguins under the boss: " + below);
        }
        Shot("boss_bear");
        double until = Now + 8;
        while (Now < until && GameObject.Find("ThrowWarning") == null) yield return 0.0;
        yield return 0.5;
        Shot("boss_windup");
        Note("frame rate on the boss floor: " + (1f / Mathf.Max(0.0001f, Time.smoothDeltaTime)).ToString("0"));
        GameManagerScript.Instance.PauseToggle(); yield return 0.4;
        var bar = FindFirstObjectByType<BossBar>();
        Check(bar == null || !bar.GetComponent<Canvas>().enabled, "boss bar hidden while paused");
        var toggles = FindObjectsByType<AudioToggle>(FindObjectsSortMode.None);
        if (toggles.Length >= 2)
        {
            float mid = toggles.Average(t => t.transform.position.x);
            Note("pause toggles middle x=" + mid.ToString("0.0") + " screen middle=" + (Screen.width / 2f).ToString("0.0"));
        }
        Shot("pause");
        GameManagerScript.Instance.PauseToggle(); yield return 0.3;

    }

    IEnumerator PowerMenuAndPowers()
    {
        // Power-ups. A set choice, so the saved one is not touched.
        PowerUps.TestPick = new[] { PowerUps.Kind.Shield, PowerUps.Kind.MultiBall, PowerUps.Kind.Friend };
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(9)); yield return 2.5;
        if (PlayerManagerScript.Instance != null) { PlayerManagerScript.Instance.isInvulnerable = true; PlayerManagerScript.Instance.playerHealth = 9999; }
        foreach (var info in PowerUps.All) PowerUps.Give(info.kind, 2);
        GameManagerScript.Instance.gameEndCondition = 999;   // test only: the level must not end during these checks
        Shot("power_closed");
        float stepBefore = Time.fixedDeltaTime;
        var menu = PowerMenu.Instance;
        Check(menu != null && GameObject.Find("PowerButton") != null, "one POWER button on screen");
        double normal = Now + 4;
        while (Now < normal && !Mathf.Approximately(Time.timeScale, 1f)) yield return 0.0;
        if (menu != null)
        {
            var powerButton = GameObject.Find("PowerButton").GetComponent<UnityEngine.UI.Button>();
            powerButton.onClick.Invoke(); yield return 0.7;
            Check(menu.IsOpen && Mathf.Approximately(Time.timeScale, PowerMenu.SlowTime), "POWER button opens the list and slows time (" + Time.timeScale.ToString("0.00") + ")");
            Check(PowerUps.All.Count(i => GameObject.Find("Power " + i.kind) != null) == 3, "only the 3 chosen power-ups are listed");
            Shot("power_open");
            GameObject.Find("Power Shield").GetComponentsInChildren<UnityEngine.UI.Button>().Last().onClick.Invoke(); yield return 0.5;
            Check(!menu.IsOpen && PowerUps.IsOn(PowerUps.Kind.Shield), "picking SHIELD uses it and closes the list");
            Check(Time.timeScale > 0.9f && Mathf.Approximately(Time.fixedDeltaTime, stepBefore), "time is normal again (" + Time.timeScale.ToString("0.00") + ", step " + Time.fixedDeltaTime.ToString("0.000") + ")");
            Check(GameObject.Find("PowerBar").GetComponentsInChildren<TimerManagerUI>().Length == 1, "a timer ring shows the shield");
            Shot("power_ring");
            yield return 1.0;
            menu.Open(); yield return 0.3;
            GameManagerScript.Instance.PauseToggle(); yield return 0.3;
            Check(!menu.IsOpen && Time.timeScale == 0f, "pausing closes the list and stays paused");
            GameManagerScript.Instance.PauseToggle(); yield return 0.3;
            Check(Mathf.Approximately(Time.timeScale, 1f) && Mathf.Approximately(Time.fixedDeltaTime, stepBefore), "normal speed after the pause");
            menu.Open();
            double opened = Now;
            while (Now < opened + 9 && menu.IsOpen) yield return 0.0;
            double openFor = Now - opened;
            float scaleThen = Time.timeScale;
            yield return 0.3; yield return WaitNormalTime();
            Check(!menu.IsOpen && openFor > 5 && openFor < 7 && Time.timeScale > 0.9f, "the list closes by itself after 6 s (" + openFor.ToString("0.0") + " s, time " + scaleThen.ToString("0.00") + " then " + Time.timeScale.ToString("0.00") + ")");
            double shieldEnd = Now + 8;
            while (Now < shieldEnd && PowerUps.IsOn(PowerUps.Kind.Shield)) yield return 0.0;
            yield return 0.2;
            Check(GameObject.Find("Timer Shield") == null, "the ring goes away when the shield ends");
        }
        if (PlayerManagerScript.Instance != null) PlayerManagerScript.Instance.playerHealth = 50;
        foreach (var k in new[] { PowerUps.Kind.Shield, PowerUps.Kind.MultiBall, PowerUps.Kind.Friend, PowerUps.Kind.PowerBall, PowerUps.Kind.AimBall, PowerUps.Kind.Heal })
        {
            if (PowerUps.UsesLeft(k) <= 0) PowerUps.Give(k, 1);
            Check(PowerUps.Use(k), "power-up " + k + " works");
            yield return 0.3;
        }
        Check(FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).Length == 3, "multi-ball gives 3 balls");
        Check(GameObject.Find("FriendSeal") != null, "friend seal appears");
        Check(GameObject.Find("PowerBar") != null, "power-up buttons on screen");
        yield return 1.5;
        Check(FindObjectsByType<TimerManagerUI>(FindObjectsSortMode.None).Length == 5, "5 running power-ups show 5 rings (" + FindObjectsByType<TimerManagerUI>(FindObjectsSortMode.None).Length + ")");
        Shot("powerups");
        bool anyEnemy = PowerUps.Runner.NearestEnemy(Vector3.zero) != null;
        bool dashed = PowerUps.Use(PowerUps.Kind.Dash);
        Check(dashed || !anyEnemy, "dash hits an enemy (enemy on screen: " + anyEnemy + ")");
        yield return 0.25;
        Shot("dash");
        yield return 11.0;
        Check(FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).Length == 1, "extra balls gone after 10 s (" + FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).Length + " balls, time " + Time.timeScale.ToString("0.00") + ")");
        PowerUps.TestPick = null;

    }

    IEnumerator Looks()
    {
        // "STARS LEFT" stays under the top row on a phone with a camera hole (here: the top 6% of the screen is not safe).
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(1)); yield return 2.0;
        {
            var goal = GameUIManagerScript.Instance.playerboxleftui;
            var safe = (RectTransform)GameHud.Instance.GetComponentInChildren<SafeArea>(true).transform;
            safe.anchorMax = new Vector2(1f, 0.94f); yield return 0.3;
            var bar = new Vector3[4]; GameHud.Instance.pointsPill.GetWorldCorners(bar);
            goal.ForceMeshUpdate();
            float top = goal.transform.TransformPoint(goal.textBounds.max).y;
            Check(goal.isActiveAndEnabled && top < bar[0].y, "\"" + goal.text + "\" is under the points with a camera hole (" + (bar[0].y - top).ToString("0") + " px)");
            Shot("goal_line");
        }

        // The team's effects: bubbles from Sealy's tail while swimming, and a trail behind falling crates.
        foreach (int lv in new[] { 1, 9 })
        {
            Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(lv)); yield return 2.5;
            Calm();
            var swimmer = PlayerMovement.FindMain();
            Rect room; PlayArea.TryGet(out room);
            float line; PlayArea.TryWaterTop(out line);
            swimmer.ReleaseMoveInput();
            swimmer.transform.position = new Vector3(room.center.x - 1.2f, line - 2.5f, swimmer.transform.position.z);
            yield return 1.0;
            int still = TailBubbles().Length, most = 0, dots = 0; float farthest = 0f;
            double swim = Now + 1.6;
            bool pictured = false;
            while (Now < swim)
            {
                swimmer.SetMoveInput(Now < swim - 0.8 ? new Vector2(1f, -0.2f) : new Vector2(-1f, -0.2f));
                yield return 0.0;
                var now = TailBubbles();
                most = Mathf.Max(most, now.Length);
                dots = Mathf.Max(dots, now.Sum(p => p.GetComponentsInChildren<ParticleSystem>().Sum(q => q.particleCount)));
                if (now.Length > 0) farthest = Mathf.Max(farthest, now.Min(p => Vector2.Distance(p.transform.position, swimmer.transform.position)));
                if (!pictured && Now > swim - 0.95) { pictured = true; Shot("tail_L" + lv.ToString("00")); }
            }
            swimmer.ReleaseMoveInput();
            Check(most > 0 && farthest < 1.2f, "level " + lv + ": bubbles from Sealy's tail while swimming (resting " + still + ", most at once " + most + " effects, " + dots + " particles)");
        }
        {
            Rect room; PlayArea.TryGet(out room);
            float line; PlayArea.TryWaterTop(out line);
            foreach (var kind in Resources.FindObjectsOfTypeAll<FallingCrate>().Where(c => !c.gameObject.scene.IsValid()).ToArray())
            {
                var falling = Instantiate(kind.gameObject, new Vector3(room.center.x + 0.9f, line + 4.2f, 0f), Quaternion.identity);
                yield return 0.5;
                var tail = falling != null ? falling.GetComponentInChildren<TrailRenderer>() : null;
                if (kind.name == "Crate") Check(tail != null && tail.positionCount > 2, "a falling crate leaves a trail (" + (tail != null ? tail.positionCount : 0) + " points)");
                else Note(kind.name + " trail: " + (tail != null));
                Shot("trail_" + kind.name);
                if (falling != null) Destroy(falling);
                yield return 0.1;
            }
        }

        // Layouts.
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(8)); yield return 2.0;
        Shot("L08_middle");
        // Living water: there, no physics of its own, and it ripples.
        var living = GameObject.Find("Water (living)");
        Check(living != null && !living.GetComponent<Collider2D>().enabled, "living water is in the level, looks only");
        Check(!FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Any(w => (w.name.StartsWith("WaterBody") || w.name == "WaterSurface") && !w.forceRenderingOff), "old flat water is hidden");
        Check(FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).Where(w => w.name.StartsWith("Water 2D")).All(w => w.forceRenderingOff), "old water mesh is hidden");
        // A crate broken early makes the level move up, and the water with it: measure once it stands still.
        float ballLine = 0f, lineOff = 99f, firstOff = -1f; bool hasLine = false;
        double lineWait = Now + 5;
        while (Now < lineWait && lineOff >= 0.05f)
        {
            hasLine = PlayArea.TryWaterTop(out ballLine);
            if (living != null && hasLine) lineOff = Mathf.Abs(living.GetComponent<Cainos.InteractivePixelWater.PixelWater>().TopPos - ballLine);
            if (firstOff < 0f) firstOff = lineOff;
            yield return 0.0;
        }
        Check(living != null && hasLine && lineOff < 0.05f, "water line is where the ball bounces (off by " + lineOff.ToString("0.000") + ", at first " + firstOff.ToString("0.000") + ")");
        double rippleWait = Now + 12;
        while (Now < rippleWait && LevelWater.Ripples == 0) yield return 0.0;
        yield return 0.12;
        Check(LevelWater.Ripples > 0, "water ripples when something lands in it (" + LevelWater.Ripples + ")");
        Shot("water_ripple");
        for (int area = 0; area < 3; area++)
        {
            int lv = new[] { 2, 21, 33 }[area];
            Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(lv)); yield return 5.0;
            Shot("water_L" + lv.ToString("00"));
        }
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(45)); yield return 2.0;
        int crowd = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Count(e => !e.IsBoss);
        Check(crowd >= 8, "level 45 has a crowd of penguins (" + crowd + ")");
        Note("crowd copies incl. inactive: " + FindObjectsByType<EnemyManagerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(e => e.transform.root.name.Contains("(crowd)")) + ", timeScale " + Time.timeScale);
        Check(GameObject.Find("SnowLedge") != null, "ice level platforms have snowy ledges");
        LevelArt.CrateBreak(Vector3.zero, 1f); yield return 0.1;
        Check(GameObject.Find("CrateBreak") != null, "crate break animation plays");
        Shot("L45_crowd");

        // The ordinary polar bear: calm pose, and the roar pose in its intro.
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(32)); yield return 2.5;
        if (PlayerManagerScript.Instance != null) { PlayerManagerScript.Instance.isInvulnerable = true; PlayerManagerScript.Instance.playerHealth = 9999; }
        GameManagerScript.Instance.gameEndCondition = 999;
        for (int fb = 0; fb < 20 && !FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Any(e => e.IsBoss); fb++)
        {
            GameManagerScript.Instance.AddGameEndPoints(1);
            yield return 0.4;
        }
        double bearIntro = Now + 10;
        while (Now < bearIntro && GameObject.Find("BossIntro") == null) yield return 0.0;
        yield return 1.0;
        var bearPic = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Where(e => e.isPolarBear).SelectMany(e => e.GetComponentsInChildren<SpriteRenderer>()).FirstOrDefault(r => r.name == "EnemySprite");
        Check(bearPic != null && bearPic.sprite.texture.name == "polar_bear_roar", "bear roars with its arms up (" + (bearPic != null ? bearPic.sprite.texture.name : "no bear") + ")");
        Shot("bear_roar");
        bearIntro = Now + 8;
        while (Now < bearIntro && (GameObject.Find("BossIntro") != null || Time.timeScale < 0.5f)) yield return 0.0;
        yield return 1.5;
        Shot("bear_calm");

    }

    IEnumerator SeveralBosses()
    {
        // Several bosses.
        // Level 14: the penguins under the boss stay after the intro (they used to vanish).
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(14)); yield return 2.5;
        if (PlayerManagerScript.Instance != null) { PlayerManagerScript.Instance.isInvulnerable = true; PlayerManagerScript.Instance.playerHealth = 9999; }
        GameManagerScript.Instance.gameEndCondition = 999;
        int penguinsBefore = 0;
        for (int f14 = 0; f14 < 20 && !FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Any(e => e.IsBoss); f14++)
        {
            GameManagerScript.Instance.AddGameEndPoints(1);
            yield return 0.4;
        }
        yield return 1.0;
        var boss14 = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).FirstOrDefault(e => e.IsBoss);
        System.Func<int> under14 = () => boss14 == null ? 0 : FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None)
            .Count(e => !e.IsBoss && e.enemyHealth > 0f && e.transform.position.y < boss14.transform.position.y - 0.5f
                        && e.transform.position.y > Camera.main.transform.position.y - 7f);
        penguinsBefore = under14();
        double intro14 = Now + 10;
        while (Now < intro14 && GameObject.Find("BossIntro") == null) yield return 0.0;   // a hit's short freeze is not the intro
        intro14 = Now + 6;
        while (Now < intro14 && (GameObject.Find("BossIntro") != null || Time.timeScale < 0.5f)) yield return 0.0;
        yield return 0.8;
        boss14 = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).FirstOrDefault(e => e.IsBoss) ?? boss14;
        int penguinsAfter = under14();
        Check(boss14 != null && penguinsAfter > 0,
              "L14 penguins under the boss stay after the intro (" + penguinsBefore + " -> " + penguinsAfter + ")");
        var finish14 = FindObjectsByType<ButtonControllerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        Check(finish14 != null && boss14 != null && boss14.enemyHealth > 0f && !(finish14.button != null && finish14.button.activeInHierarchy),
              "green finish button hidden while the boss is alive");
        Shot("L14_boss");
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(50)); yield return 2.5;
        if (PlayerManagerScript.Instance != null) { PlayerManagerScript.Instance.isInvulnerable = true; PlayerManagerScript.Instance.playerHealth = 9999; }
        var pb = FindObjectsByType<PolarBearScript>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
        // Play up to the real boss floor: earn points the way the game does until the boss shows up.
        GameManagerScript.Instance.gameEndCondition = 999;
        // Earn points the way the game does until the boss floor's boss is out (max 20 points).
        for (int lastFloor2 = 0; lastFloor2 < 20 && !FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Any(e => e.IsBoss); lastFloor2++)
        {
            GameManagerScript.Instance.AddGameEndPoints(1);
            yield return 0.4;
        }
        pb = FindObjectsByType<PolarBearScript>(FindObjectsSortMode.None).FirstOrDefault() ?? pb;
        Note("boss floor reached: " + (pb != null && pb.gameObject.activeInHierarchy) + ", end points " + GameManagerScript.Instance.playerGameEndPoints);
        yield return 2.0;
        yield return 1.5;
        int bosses = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Count(e => e.IsBoss);
        Check(bosses >= 3, "level 50 has 3 bosses (" + bosses + ")");
        // Ball trapped up between the bosses: it must come back down, and not hit endlessly.
        double introGone = Now + 8;
        while (Now < introGone && (GameObject.Find("BossIntro") != null || Time.timeScale < 0.5f)) yield return 0.0;
        yield return 0.5;
        Shot("L50_bosses");
        Note("before trapped-ball test: intro " + (GameObject.Find("BossIntro") != null) + ", timeScale " + Time.timeScale);
        var bossList = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Where(e => e.IsBoss && e.enemyHealth > 0f).ToList();
        var mainBall = FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).FirstOrDefault(b => !b.name.Contains("(extra)"));
        if (bossList.Count >= 2 && mainBall != null)
        {
            float healthBefore = bossList.Sum(e => e.enemyHealth);
            float bossFeet = bossList.Min(e => e.GetComponent<Collider2D>() != null ? e.GetComponent<Collider2D>().bounds.min.y : e.transform.position.y);
            var brb = mainBall.GetComponent<Rigidbody2D>();
            brb.position = (Vector2)(bossList[0].transform.position + bossList[1].transform.position) * 0.5f;
            brb.linearVelocity = Vector2.up * 9f;
            Note("ball state: " + brb.bodyType + ", simulated " + brb.simulated + ", script on " + mainBall.enabled + ", active " + mainBall.gameObject.activeInHierarchy + ", name " + mainBall.name);
            yield return 0.3;
            Note("ball after 0.3 s: pos " + brb.position.ToString("F1") + ", vel " + brb.linearVelocity.ToString("F1") + ", " + brb.bodyType);
            float lowest = brb.position.y;
            double until2 = Now + 2.5;
            while (Now < until2) { lowest = Mathf.Min(lowest, brb.position.y); yield return 0.0; }
            float lost = healthBefore - bossList.Where(e => e != null).Sum(e => e.enemyHealth);
            Check(lowest < bossFeet - 1f, "ball trapped between bosses comes back down (lowest " + lowest.ToString("0.0") + ", boss feet " + bossFeet.ToString("0.0") + ")");
            Check(lost <= 6f, "no endless hits on the bosses (" + lost + " damage in 2.5 s)");
        }
    }
}
