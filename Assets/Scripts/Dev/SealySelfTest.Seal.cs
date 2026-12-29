using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Self-test, part "seal" (-sealyPart seal): choosing a seal, and Secelia's look, leap, abilities, upgrades and guides.
// It changes the saved game (coins, progress, upgrades) and puts everything back, so it runs alone.
public partial class SealySelfTest
{
    private static readonly string[] SealKeys = { "sealy.seal", "sealy.seal.owned.Secelia", "sealy.seal.seen.Secelia", "sealy.seal.owned.Tuf", "sealy.seal.seen.Tuf", "sealy.highestUnlockedLevel", "sealy.devModeOn", "sealy.coins", "sealy.kickaim.seen" };

    private static Button Named(string name)
    {
        return FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => b.name == name);
    }

    // A real press on the level's touch zone, the way a finger does it. True if it did not grab the stick.
    private static bool Tap(Vector2 world, int id = 3)
    {
        var zone = FindFirstObjectByType<DragStickZone>();
        var data = new PointerEventData(EventSystem.current) { pointerId = id, position = Camera.main.WorldToScreenPoint(world) };
        zone.OnPointerDown(data);
        bool steered = DragStick.Instance.Held;
        zone.OnPointerUp(data);
        return !steered;
    }

    private static IEnumerator LeapUp()
    {
        yield return Settle();
        Rect area; PlayArea.TryGet(out area);
        float water; PlayArea.TryWaterTop(out water);
        double limit = Now + 6, again = 0;
        while (Now < limit && !seal.InAir)
        {
            if (Now > again) { seal.transform.position = new Vector3(area.center.x, water - 2.2f, seal.transform.position.z); again = Now + 1.5; }
            seal.SetMoveInput(Vector2.up); Park(); yield return 0.0;
        }
        seal.ReleaseMoveInput();
        if (!seal.InAir) Note("did not leap");
    }

    private static IEnumerator Peak()
    {
        yield return LeapUp();
        float water; PlayArea.TryWaterTop(out water);
        peak = 0f;
        double limit = Now + 4;
        while (Now < limit && seal.InAir) { peak = Mathf.Max(peak, seal.transform.position.y - water); Park(); yield return 0.0; }
    }
    private static float peak;

    private static GameObject CrateOver(Vector2 at)
    {
        var kind = Resources.FindObjectsOfTypeAll<FallingCrate>().FirstOrDefault(c => !c.gameObject.scene.IsValid() && c.name == "Crate");
        return Instantiate(kind.gameObject, at, Quaternion.identity);
    }

    private static IEnumerator WaitChoice(double seconds)
    {
        double limit = Now + seconds;
        while (Now < limit && !SealAbilities.IsChoosing) { Park(); yield return 0.0; }
    }

    private static IEnumerator Ready(Seals.Ability a)
    {
        double limit = Now + 25;
        while (Now < limit && (SealAbilities.Instance.Wait(a) > 0f || SealAbilities.Instance.Left(a) > 0f)) { Time.timeScale = 4f; Park(); yield return 0.0; }
        Time.timeScale = 1f;
    }

    IEnumerator SealScript()
    {
        var saved = SealKeys.ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
        var levels = new List<(Seals.Ability a, Seals.Track t, int n)>();
        var learned = Seals.Abilities.ToDictionary(i => i.ability, i => Seals.Learned(i.ability));
        foreach (var i in Seals.Abilities) foreach (var u in i.upgrades) { levels.Add((i.ability, u.track, Seals.Level(i.ability, u.track))); Seals.SetLevel(i.ability, u.track, 0); }
        foreach (var i in Seals.Abilities) Seals.SetLearned(i.ability, false);

        atEnd = () =>
        {
            // Put the saved game back.
            foreach (var l in levels) Seals.SetLevel(l.a, l.t, l.n);
            foreach (var l in learned) Seals.SetLearned(l.Key, l.Value);
            foreach (var k in saved) if (k.Value.HasValue) PlayerPrefs.SetInt(k.Key, k.Value.Value); else PlayerPrefs.DeleteKey(k.Key);
            PlayerPrefs.Save();
        };

        // ---------------------------------------------------------------- the choosing screen
        Seals.TestPick = null;
        PlayerPrefs.SetInt("sealy.seal", 0); PlayerPrefs.SetInt("sealy.seal.owned.Secelia", 0); PlayerPrefs.SetInt("sealy.seal.seen.Secelia", 0);
        PlayerPrefs.SetInt("sealy.seal.owned.Tuf", 0); PlayerPrefs.SetInt("sealy.seal.seen.Tuf", 0);
        DevMode.On = false; LevelProgress.SetHighestUnlocked(4);
        Time.timeScale = 1f; SceneManager.LoadScene("MainMenuScene"); yield return 2.0;
        Check(!Seals.IsUnlocked(Seals.Kind.Secelia) && Seals.NewlyEarned() == null, "before level 6 is done Secelia is locked");
        WorldMap.Open(); yield return 0.6;
        var node = FindObjectsByType<Button>(FindObjectsSortMode.None).FirstOrDefault(b => { var l = b.GetComponentInChildren<TextMeshProUGUI>(); return l != null && l.text == "4"; });
        if (node != null) node.onClick.Invoke();
        yield return 0.5;
        Check(SealScreen.IsOpen && SceneManager.GetActiveScene().name == "MainMenuScene", "tapping level 4 on the map asks which seal first");
        Shot("seal_sealy");
        var card = Named("Card Secelia"); if (card != null) card.onClick.Invoke();
        yield return 0.4;
        Check(Named("SealBuy") != null && Named("SealPlay") == null && Seals.Is(Seals.Kind.Sealy), "locked: she can be looked at and bought, not played");
        Check(FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.name.StartsWith("Upgrade ")).All(b => !b.interactable), "no upgrades for a locked seal");
        Shot("seal_locked");
        DevMode.On = true;      // purchases are test purchases here
        bool? bought = null;
        SealyIAP.Buy(SealyIAP.Packs.Find(p => p.id == SealyIAP.Secelia), (ok, m) => bought = ok);
        DevMode.On = false;
        Check(bought == true && Seals.IsUnlocked(Seals.Kind.Secelia), "buying opens her before level 6");
        SealScreen.Close(); yield return 0.2;

        PlayerPrefs.SetInt("sealy.seal.owned.Secelia", 0); PlayerPrefs.SetInt("sealy.seal.seen.Secelia", 0);
        LevelProgress.SetHighestUnlocked(7);
        Check(Seals.NewlyEarned() != null, "finishing level 6 opens her for free");
        PlayerPrefs.SetInt("sealy.coins", 250);
        SealScreen.Open(LevelProgress.SceneNameFor(7), "LEVEL 7: " + LevelInfo.TitleOf(7)); yield return 0.5;
        Shot("seal_new");
        var up = Named("Upgrade EscapeAir Longer"); if (up != null) up.onClick.Invoke();
        yield return 0.3;
        up = Named("Upgrade EscapeAir Longer"); if (up != null) up.onClick.Invoke();     // 200 more: not enough
        yield return 0.3;
        Check(Seals.Level(Seals.Ability.EscapeAir, Seals.Track.Longer) == 1 && PlayerSave.Coins == 150 && Mathf.Approximately(Seals.Value(Seals.Ability.EscapeAir, Seals.Track.Longer), 5f),
            "an upgrade costs coins once: escape lasts " + Seals.Value(Seals.Ability.EscapeAir, Seals.Track.Longer) + " s, coins 250 -> " + PlayerSave.Coins);
        Shot("seal_upgraded");
        foreach (var i in Seals.Abilities) foreach (var u in i.upgrades) Seals.SetLevel(i.ability, u.track, 9);
        Check(Seals.Value(Seals.Ability.AirLeap, Seals.Track.Faster) > 0.9f && Seals.Value(Seals.Ability.EscapeWater, Seals.Track.Faster) > 9.9f && Seals.Value(Seals.Ability.EscapeAir, Seals.Track.Stronger) < 3.1f
            && Seals.Price(Seals.Ability.AirLeap, Seals.Track.Stronger) == 0, "upgrades stop at their maximum");
        foreach (var i in Seals.Abilities) foreach (var u in i.upgrades) Seals.SetLevel(i.ability, u.track, 0);
        var go = Named("SealPlay"); if (go != null) go.onClick.Invoke();
        yield return 2.0;
        Check(SceneManager.GetActiveScene().name == LevelProgress.SceneNameFor(7) && Seals.Is(Seals.Kind.Secelia) && FindFirstObjectByType<SealLook>() != null, "PLAY starts level 7 with Secelia");
        Check(Seals.NewlyEarned() == null, "the NEW screen comes only once");

        // Tuf: free after level 10, or bought.
        SceneManager.LoadScene("MainMenuScene"); yield return 1.5;
        LevelProgress.SetHighestUnlocked(10);
        Check(!Seals.IsUnlocked(Seals.Kind.Tuf) && Seals.NewlyEarned() == null, "before level 10 is done Tuf is locked");
        SealScreen.Open(LevelProgress.SceneNameFor(10), "LEVEL 10: " + LevelInfo.TitleOf(10)); yield return 0.4;
        card = Named("Card Tuf"); if (card != null) card.onClick.Invoke();
        yield return 0.4;
        Check(Named("SealBuy") != null && Named("SealPlay") == null && Named("Upgrade BodySlam Longer") != null && !Named("Upgrade BodySlam Longer").interactable, "locked Tuf can be looked at and bought");
        Shot("tuf_locked");
        DevMode.On = true; bought = null;
        SealyIAP.Buy(SealyIAP.Packs.Find(p => p.id == SealyIAP.Tuf), (ok, m) => bought = ok);
        DevMode.On = false;
        Check(bought == true && Seals.IsUnlocked(Seals.Kind.Tuf) && !Seals.Bought(Seals.Kind.Secelia) && SealyIAP.Owns(SealyIAP.Packs.Find(p => p.id == SealyIAP.Tuf)), "buying opens Tuf, and only Tuf");
        SealScreen.Close(); yield return 0.2;
        PlayerPrefs.SetInt("sealy.seal.owned.Tuf", 0); PlayerPrefs.SetInt("sealy.seal.seen.Tuf", 0); PlayerPrefs.SetInt("sealy.coins", 700);
        LevelProgress.SetHighestUnlocked(11);
        Check(Seals.NewlyEarned() != null && Seals.NewlyEarned().kind == Seals.Kind.Tuf, "finishing level 10 opens Tuf for free");
        SealScreen.Open(LevelProgress.SceneNameFor(11), "LEVEL 11: " + LevelInfo.TitleOf(11)); yield return 0.5;
        Shot("tuf_new");
        foreach (var n in new[] { "Upgrade BodySlam Longer", "Upgrade HeavyHit Stronger", "Upgrade CrateThrow Faster" }) { var b = Named(n); if (b != null) b.onClick.Invoke(); yield return 0.2; }
        Check(PlayerSave.Coins == 200 && Seals.Value(Seals.Ability.BodySlam, Seals.Track.Longer) > 3.5f && Seals.Value(Seals.Ability.HeavyHit, Seals.Track.Stronger) > 1.9f && Seals.Value(Seals.Ability.CrateThrow, Seals.Track.Faster) < 8.6f,
            "Tuf's upgrades cost coins: 700 -> " + PlayerSave.Coins);
        foreach (var i in Seals.Abilities) foreach (var u in i.upgrades) Seals.SetLevel(i.ability, u.track, 9);
        Check(Seals.Value(Seals.Ability.BodySlam, Seals.Track.Longer) < 4.9f && Seals.Value(Seals.Ability.BodySlam, Seals.Track.Faster) > 5.9f && Seals.Value(Seals.Ability.HeavyHit, Seals.Track.Stronger) < 3.1f && Seals.Value(Seals.Ability.CrateThrow, Seals.Track.Faster) > 3.9f,
            "Tuf's upgrades stop at their maximum");
        foreach (var i in Seals.Abilities) foreach (var u in i.upgrades) Seals.SetLevel(i.ability, u.track, 0);
        go = Named("SealPlay"); if (go != null) go.onClick.Invoke();
        yield return 2.0;
        Check(Seals.Is(Seals.Kind.Tuf) && SealAbilities.Instance != null && FindFirstObjectByType<SealLook>() != null, "PLAY starts level 11 with Tuf");

        // ---------------------------------------------------------------- look and leap
        Seals.TestPick = Seals.Kind.Sealy;
        yield return Open(9);
        yield return Peak(); float plain = peak;
        Check(FindFirstObjectByType<SealLook>() == null && SealAbilities.Instance == null && SealHud.Instance == null, "Sealy has no ability buttons");
        Seals.TestPick = Seals.Kind.Secelia;
        yield return Open(9);
        float step = Time.fixedDeltaTime;
        var look = FindFirstObjectByType<SealLook>();
        var hers = look != null ? look.GetComponentsInChildren<SpriteRenderer>() : new SpriteRenderer[0];
        var others = seal.GetComponentsInChildren<SpriteRenderer>().Where(r => r.enabled && !hers.Contains(r) && r.name != Hats.Name).ToArray();
        Check(hers.Length >= 4 && hers.All(r => r.sprite != null) && others.Length == 0, "Secelia is drawn, Sealy's picture is hidden (" + others.Length + " left)");
        yield return 0.6;
        Check(SealHud.Instance.Guide.Contains("ABOVE THE WATER"), "the first guide teaches the air leap (" + SealHud.Instance.Guide + ")");
        Shot("secelia");
        yield return Peak();
        Check(peak > plain * 1.08f && peak < plain * 1.5f, "she leaps a little higher (" + plain.ToString("0.00") + " -> " + peak.ToString("0.00") + ")");

        // ---------------------------------------------------------------- air leap
        Rect area; PlayArea.TryGet(out area); float water; PlayArea.TryWaterTop(out water);
        for (int i = 0; i < 2; i++)
        {
            yield return Ready(Seals.Ability.AirLeap);
            yield return LeapUp();
            yield return 0.15;
            if (i == 0) Check(!Tap(new Vector2(area.center.x, water - 2f)) && SealAbilities.Instance.Leaps == 0, "in the air, a press under the water still steers");
            Vector2 from = seal.transform.position, to = from + (i == 0 ? new Vector2(-1.3f, 1.6f) : new Vector2(1.5f, 1.2f));
            int before = SealAbilities.Instance.Leaps;
            bool took = Tap(to);
            float normal = Time.timeScale;
            bool shot = false; float near = 9f;
            double limit = Now + 0.6;
            while (Now < limit) { Park(); near = Mathf.Min(near, Vector2.Distance(seal.transform.position, to)); yield return 0.0; if (!shot && Now > limit - 0.5) { shot = true; Shot("air_leap" + i); } }
            Check(took && SealAbilities.Instance.Leaps == before + 1 && near < 0.3f && normal > 0.9f, "air leap: she shoots to the tap, no time stop (missed by " + near.ToString("0.00") + ")");
            if (i == 0) Check(SealHud.Instance.Guide.Contains("Tap this button, then leap"), "next guide: the escape in the air (" + SealHud.Instance.Guide + ")");
            Check(seal.InAir ? Tap(from) == false || SealAbilities.Instance.Leaps == before + 1 : true, "only once per leap");
        }
        Check(Seals.Learned(Seals.Ability.AirLeap) && SealAbilities.Instance.Wait(Seals.Ability.AirLeap) > 2f, "then it gets ready again (" + SealAbilities.Instance.Wait(Seals.Ability.AirLeap).ToString("0.0") + " s)");
        yield return Settle();
        Check(!seal.InAir && !seal.Dashing && seal.transform.position.y < water + 0.2f, "she lands in the water again");

        // A slow phone (12 pictures a second): a plain leap goes straight up and down, nothing pushes her aside.
        Application.targetFrameRate = 12;
        float aside = 0f;
        for (int i = 0; i < 3; i++)
        {
            yield return LeapUp();
            float x = seal.transform.position.x;
            double enough = Now + 4;
            while (Now < enough && seal.InAir) { aside = Mathf.Max(aside, Mathf.Abs(seal.transform.position.x - x)); Park(); yield return 0.0; }
        }
        Application.targetFrameRate = 60;
        Check(aside < 0.25f, "on a slow phone a plain leap stays straight (" + aside.ToString("0.00") + " aside)");

        // Every leap starts with a fresh "is she lying on something" clock. With an old one a leap could turn into a small hop to the side.
        float oldest = 0f, slowest = 99f;
        for (int i = 0; i < 3; i++)
        {
            yield return LeapUp();
            oldest = Mathf.Max(oldest, seal.RestingFor);
            yield return 0.1;
            slowest = Mathf.Min(slowest, seal.MoveVelocity.y);
        }
        Check(oldest < 0.05f && slowest > 3f, "three leaps in a row keep their speed (clock " + oldest.ToString("0.00") + " s, slowest " + slowest.ToString("0.0") + " after 0.1 s)");

        // Coming down on a penguin by the wall: she must not stay there.
        foreach (var e in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None).Where(e => !e.IsBoss && e.transform.position.y < Camera.main.transform.position.y + 5f).Take(2).ToArray())
        {
            yield return LeapUp();
            var box = e.GetComponent<Collider2D>().bounds;
            var on = new Vector3(box.center.x, box.max.y + 0.6f, seal.transform.position.z);
            seal.transform.position = on; seal.GetComponent<Rigidbody2D>().position = on;
            double from = Now, until = Now + 6;
            while (Now < until && seal.InAir) { Park(); yield return 0.0; }
            Check(!seal.InAir, "landing on a penguin's head: back in the water after " + (Now - from).ToString("0.0") + " s");
        }

        // The ball in slow motion comes first: the same tap aims it.
        yield return Ready(Seals.Ability.AirLeap);
        KickAim.Setting = KickAim.Mode.Air;
        yield return LeapUnderBall(); yield return WaitAim(1.5);
        if (KickAim.Instance.Aiming)
        {
            int leaps = SealAbilities.Instance.Leaps, kicks = KickAim.Kicks;
            Tap(new Vector2(area.center.x - 0.5f, water + 3f)); yield return 0.1;
            Check(KickAim.Kicks == kicks + 1 && SealAbilities.Instance.Leaps == leaps, "with the ball in slow motion the tap aims the ball, not her");
        }
        else Check(false, "slow aim as Secelia could be tried");

        // Swimming behind the buttons: they fade so she can be seen.
        yield return Settle();
        var button = GameObject.Find("Ability EscapeWater").transform;
        Vector2 behind = Camera.main.ScreenToWorldPoint(button.position);
        double stay = Now + 0.6;
        while (Now < stay) { seal.transform.position = new Vector3(Mathf.Max(behind.x, area.xMin + 0.4f), behind.y, seal.transform.position.z); Park(); yield return 0.0; }
        Shot("behind_buttons");
        Check(button.GetComponent<CanvasGroup>().alpha < 0.5f && GameObject.Find("Ability AirLeap").GetComponent<CanvasGroup>().alpha > 0.5f, "a button fades while she is behind it");

        // ---------------------------------------------------------------- quick escape in the air
        var hero = PlayerManagerScript.Instance;
        yield return Settle();
        yield return 0.3;
        hero.isInvulnerable = false;
        Named("AbilityButton EscapeAir").onClick.Invoke();
        Check(SealAbilities.Instance.Left(Seals.Ability.EscapeAir) > 3.5f && !SealAbilities.Instance.Activate(Seals.Ability.EscapeAir), "the button switches it on, a second tap changes nothing");
        SealAbilities.Instance.Activate(Seals.Ability.EscapeWater);
        for (int i = 0; i < 2; i++)
        {
            // First time a tap picks the way, second time no tap.
            if (i == 1) { yield return Ready(Seals.Ability.EscapeAir); }
            yield return LeapUp();
            if (i == 1 || SealAbilities.Instance.Left(Seals.Ability.EscapeAir) < 1f) { yield return Ready(Seals.Ability.EscapeAir); if (!seal.InAir) yield return LeapUp(); SealAbilities.Instance.Activate(Seals.Ability.EscapeAir); }
            hero.isInvulnerable = false; hero.playerHealth = hero.MaxHealth; yield return 0.05;
            float health = hero.playerHealth;
            var crate = CrateOver((Vector2)seal.transform.position + Vector2.up * 0.75f);
            yield return WaitChoice(1.2);
            bool slow = SealAbilities.IsChoosing && Time.timeScale < 0.1f;
            Check(slow && hero.playerHealth >= health && !seal.Stunned, "a crate hits her in the air: no damage, time slows (" + health + " -> " + hero.playerHealth + ")");
            if (!slow) continue;
            double began = Now; int escapes = SealAbilities.Instance.Escapes;
            yield return 0.25;
            if (i == 0)
            {
                Shot("escape_air");
                Check(SealHud.Instance.Guide == "TAP WHERE TO JUMP!", "the guide says what to do now");
                Vector2 from = seal.transform.position, to = from + new Vector2(from.x > area.center.x ? -1.6f : 1.6f, 1f);
                Tap(to);
                float near = 9f; double limit = Now + 0.5;
                while (Now < limit) { Park(); near = Mathf.Min(near, Vector2.Distance(seal.transform.position, to)); yield return 0.0; }
                Check(near < 0.35f, "the tap picks where she jumps (missed by " + near.ToString("0.00") + ")");
            }
            else
            {
                while (Now < began + 4 && SealAbilities.IsChoosing) yield return 0.0;
                Check(Now - began > 1.2 && Now - began < 2.1, "no tap: she jumps away by herself after " + (Now - began).ToString("0.0") + " s");
            }
            yield return 0.3;
            Check(SealAbilities.Instance.Escapes == escapes + 1 && hero.playerHealth >= health && Time.timeScale > 0.9f && Mathf.Approximately(Time.fixedDeltaTime, step), "normal speed and full health afterwards");
            Check(SealAbilities.Instance.Left(Seals.Ability.EscapeAir) <= 0f && SealAbilities.Instance.Wait(Seals.Ability.EscapeAir) > 15f, "one escape, then it gets ready again");
            if (i == 0) Shot("recharge");
        }

        // Without it she is hurt like Sealy.
        yield return LeapUp();
        hero.isInvulnerable = false; hero.playerHealth = hero.MaxHealth; yield return 0.05;
        float full = hero.playerHealth;
        CrateOver((Vector2)seal.transform.position + Vector2.up * 0.75f);
        yield return 0.8;
        Check(hero.playerHealth < full && !SealAbilities.IsChoosing, "without the ability a crate hurts her (" + full + " -> " + hero.playerHealth + ")");

        // ---------------------------------------------------------------- quick escape underwater
        Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(7)); yield return 2.5;
        GameManagerScript.Instance.gameEndCondition = 999;
        seal = PlayerMovement.FindMain(); theBall = FindObjectsByType<BouncingBall>(FindObjectsSortMode.None).First(); ballBody = theBall.GetComponent<Rigidbody2D>(); hero = PlayerManagerScript.Instance;
        foreach (var s in All<ObjectSpawner>()) s.enabled = false;
        hero.isInvulnerable = false; hero.playerHealth = hero.MaxHealth;
        SeaMine mine = null; double giveUp = Now + 25;
        while (Now < giveUp && mine == null) { Park(); hero.playerHealth = hero.MaxHealth; mine = All<SeaMine>().FirstOrDefault(m => m.Armed && Vector2.Distance(m.transform.position, seal.transform.position) > 1f); yield return 0.0; }
        if (mine != null)
        {
            SealAbilities.Instance.Activate(Seals.Ability.EscapeWater); yield return 0.1;
            float health = hero.playerHealth; int hits = mine.HitCount;
            // A mine fizzles out after a few seconds: then take the next one.
            double tries = Now + 20;
            while (Now < tries && !SealAbilities.IsChoosing)
            {
                if (!mine.Armed) { var other = All<SeaMine>().FirstOrDefault(m => m.Armed); if (other != null) { mine = other; hits = mine.HitCount; } }
                foreach (var c in All<FallingCrate>()) Destroy(c.gameObject);     // a crate in the water would use up the escape first
                SealAbilities.Instance.Activate(Seals.Ability.EscapeWater);
                if (mine.Armed && SealAbilities.Instance.Left(Seals.Ability.EscapeWater) > 0.2f) seal.transform.position = mine.transform.position + Vector3.right * 0.2f;
                Park(); yield return 0.0;
            }
            Check(SealAbilities.IsChoosing && mine.HitCount == hits + 1 && hero.playerHealth >= health, "a mine hits her in the water: no damage (" + health + " -> " + hero.playerHealth + ")");
            yield return 0.2; Shot("escape_water");
            // Out of the water and into the air.
            PlayArea.TryWaterTop(out water);
            Tap(new Vector2(seal.transform.position.x, water + 1.4f));
            bool flew = false; double limit = Now + 0.8;
            while (Now < limit) { flew |= seal.InAir; yield return 0.0; }
            Check(flew && hero.playerHealth >= health, "she can jump out of the water with it");
            // Something new may hit her on the way down: that stun is part of the game, so let it end. Hanging in the air is not.
            float highest = -99f; int stuns = 0; bool was = false; double calm = Now + 2.0, latest = Now + 8;
            while (Now < calm && Now < latest)
            {
                if (seal.Stunned && !was) stuns++;
                was = seal.Stunned;
                if (seal.Stunned) calm = System.Math.Max(calm, Now + 0.5);
                highest = Mathf.Max(highest, seal.transform.position.y - water);
                yield return 0.0;
            }
            Note("after the jump: in air " + seal.InAir + ", stunned " + seal.Stunned + ", hit again " + stuns + " times, highest " + highest.ToString("0.0") + ", now " + (seal.transform.position.y - water).ToString("0.0") + " above the water, x " + seal.transform.position.x.ToString("0.0"));
            Check(!seal.InAir && seal.CanSteer, "and swims on normally");
        }
        else Check(false, "a mine could be tried");
        Check(Seals.Find(Seals.Kind.Secelia).abilities.All(Seals.Learned), "all three guides are finished after one use each");
        yield return 0.5;
        Check(SealHud.Instance.Guide == "", "and no guide shows any more");

        // ---------------------------------------------------------------- other places: tall phone, boss, survival, map
        CameraFit.TestAspect = (float)TallWidth / TallHeight;
        yield return Open(12); yield return 3.0;
        SealAbilities.Instance.Activate(Seals.Ability.EscapeWater); yield return 0.3;
        Shot("tall_secelia", TallWidth, TallHeight);
        CameraFit.TestAspect = 0f;
        SceneManager.LoadScene(SurvivalMode.SceneName); yield return 2.5;
        Check(FindFirstObjectByType<SealLook>() != null && SealHud.Instance != null, "she can play survival");
        PowerMenu.Instance.Open(); yield return 0.5; Shot("survival_power_list"); PowerMenu.Instance.Close();
        SceneManager.LoadScene("MainMenuScene"); yield return 1.5;
        WorldMap.Open(); yield return 0.8; Shot("map_secelia"); WorldMap.Close();

        Seals.TestPick = Seals.Kind.Sealy;
    }
}
