using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The steps the self-test plays. Rewritten for each check. Waits are in real seconds.
public partial class SealySelfTest
{
    IEnumerator Script()
    {
        yield return 3.0;
        SceneManager.LoadScene("MainMenuScene"); yield return 3.0;
        Shot("menu");
        var homeButtons = new[] { "Survival", "Shop", "Armoury" }.Select(n => GameObject.Find(n)).ToArray();
        Check(homeButtons.All(g => g != null) && homeButtons[0].transform.position.y > homeButtons[1].transform.position.y
              && homeButtons[1].transform.position.y > homeButtons[2].transform.position.y, "menu order: SURVIVAL, SHOP, ARMOURY under PLAY");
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
        WorldMap.Open(); yield return 1.0;
        var sr = FindFirstObjectByType<UnityEngine.UI.ScrollRect>();
        if (sr != null) { sr.verticalNormalizedPosition = 0.3f; yield return 0.4; Shot("map_mid"); }
        WorldMap.Close();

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
        yield return 2.5;
        Check(pb != null && Mathf.Abs(pb.transform.position.x - x0) > 0.2f, "bear walks on its ledge (moved " + (pb != null ? Mathf.Abs(pb.transform.position.x - x0).ToString("0.00") : "-") + ")");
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

        // Power-ups.
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(9)); yield return 2.5;
        if (PlayerManagerScript.Instance != null) PlayerManagerScript.Instance.playerHealth = 50;
        foreach (var k in new[] { PowerUps.Kind.Shield, PowerUps.Kind.MultiBall, PowerUps.Kind.Friend, PowerUps.Kind.PowerBall, PowerUps.Kind.AimBall, PowerUps.Kind.Heal })
        {
            if (PowerUps.Charges(k) <= 0) PowerUps.AddCharges(k, 1);
            Check(PowerUps.Use(k), "power-up " + k + " works");
            yield return 0.3;
        }
        Check(FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).Length == 3, "multi-ball gives 3 balls");
        Check(GameObject.Find("FriendSeal") != null, "friend seal appears");
        Check(GameObject.Find("PowerBar") != null, "power-up buttons on screen");
        yield return 1.5;
        Shot("powerups");
        if (PowerUps.Charges(PowerUps.Kind.Dash) <= 0) PowerUps.AddCharges(PowerUps.Kind.Dash, 1);
        bool anyEnemy = PowerUps.Runner.NearestEnemy(Vector3.zero) != null;
        bool dashed = PowerUps.Use(PowerUps.Kind.Dash);
        Check(dashed || !anyEnemy, "dash hits an enemy (enemy on screen: " + anyEnemy + ")");
        yield return 0.25;
        Shot("dash");
        yield return 11.0;
        Check(FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).Length == 1, "extra balls gone after 10 s");

        // Layouts.
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(8)); yield return 2.0;
        Shot("L08_middle");
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(45)); yield return 2.0;
        int crowd = FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Count(e => !e.IsBoss);
        Check(crowd >= 8, "level 45 has a crowd of penguins (" + crowd + ")");
        Note("crowd copies incl. inactive: " + FindObjectsByType<EnemyManagerScript>(FindObjectsInactive.Include, FindObjectsSortMode.None).Count(e => e.transform.root.name.Contains("(crowd)")) + ", timeScale " + Time.timeScale);
        Check(GameObject.Find("SnowLedge") != null, "ice level platforms have snowy ledges");
        LevelArt.CrateBreak(Vector3.zero, 1f); yield return 0.1;
        Check(GameObject.Find("CrateBreak") != null, "crate break animation plays");
        Shot("L45_crowd");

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
        while (Now < intro14 && (GameObject.Find("BossIntro") == null && Time.timeScale > 0.5f)) yield return 0.0;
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
        pb = FindObjectsByType<PolarBearScript>(FindObjectsInactive.Include, FindObjectsSortMode.None).FirstOrDefault();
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
