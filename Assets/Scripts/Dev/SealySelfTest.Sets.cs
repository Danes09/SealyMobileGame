using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Self-test, part "sets" (-sealyPart sets): hats, underwater trails, sets and their bonuses, and the shop pages for them.
// It buys things (and puts the saved game back), so it runs alone.
public partial class SealySelfTest
{
    private static string[] PiecesOf(string set, int n) { var s = CosmeticSets.Find(set); return CosmeticSets.Kinds.Take(n).Select(k => CosmeticSets.Piece(s, k).id).ToArray(); }
    private static bool Near(float a, float b) { return Mathf.Abs(a - b) < 0.011f; }

    IEnumerator SetsScript()
    {
        // ---------------------------------------------------------------- put back at the end
        var numbers = SealKeys.Concat(Cosmetics.All.SelectMany(i => new[] { "sealy.own." + i.id, "sealy.ads." + i.id })).Concat(new[] { "sealy.hat.tilt", "sealy.hats.moved", "sealy.iap.golden" }).ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
        var texts = CosmeticSets.Kinds.Select(k => "sealy.equip." + k).ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null);
        atEnd = () =>
        {
            foreach (var s in numbers) if (s.Value.HasValue) PlayerPrefs.SetInt(s.Key, s.Value.Value); else PlayerPrefs.DeleteKey(s.Key);
            foreach (var s in texts) if (s.Value != null) PlayerPrefs.SetString(s.Key, s.Value); else PlayerPrefs.DeleteKey(s.Key);
            PlayerPrefs.Save();
        };

        // ---------------------------------------------------------------- the rules of every set
        foreach (var s in CosmeticSets.All)
        {
            bool five = CosmeticSets.Kinds.All(k => Cosmetics.All.Count(i => i.set == s.id && i.kind == k) == 1);
            var b = new[] { s.two, s.four, s.five };
            bool small = b.All(x => x.buff == CosmeticSets.Buff.Power ? x.amount == 1f : x.amount > 0f && x.amount <= CosmeticSets.MostOne + 0.0001f);
            bool together = b.GroupBy(x => x.buff).All(g => g.Sum(x => x.amount) <= (g.Key == CosmeticSets.Buff.Power ? 1f : CosmeticSets.MostTogether + 0.0001f));
            bool pack = s.productId == null || CosmeticSets.Kinds.All(k => CosmeticSets.Piece(s, k).productId == s.productId);
            Check(five && small && together && pack, s.name + ": 5 pieces, no bonus over 10%, no kind over 15%" + (s.productId != null ? ", sold as one pack" : ""));
        }
        int sets = CosmeticSets.All.Count, mixes = 0; float most = 0f; bool one = true;
        for (int m = 0; m < Mathf.RoundToInt(Mathf.Pow(sets, 5)); m++)
        {
            var n = new int[sets];
            for (int i = 0, x = m; i < 5; i++, x /= sets) n[x % sets]++;
            var t = CosmeticSets.Totals(s => n[CosmeticSets.All.IndexOf(s)]);
            for (int i = 0; i < t.Length; i++) if (i == (int)CosmeticSets.Buff.Power) one &= t[i] <= 1f; else most = Mathf.Max(most, t[i]);
            mixes++;
        }
        Check(one && most <= CosmeticSets.MostTogether + 0.0001f, "all " + mixes + " mixes of set pieces stay within 15% (most " + (most * 100f).ToString("0.0") + "%)");
        var missing = Cosmetics.All.Where(i => i.kind == Cosmetics.Kind.Hat && i.picture != null && Hats.Picture(i) == null || i.kind == Cosmetics.Kind.Swim && SwimTrail.Picture(i.picture) == null).Select(i => i.id).ToArray();
        Check(missing.Length == 0, "every hat and underwater trail has its picture " + string.Join(",", missing));

        // ---------------------------------------------------------------- the shop, with a made-up saved game
        Cosmetics.TestLook = null;
        foreach (var i in Cosmetics.All) { PlayerPrefs.DeleteKey("sealy.own." + i.id); PlayerPrefs.DeleteKey("sealy.ads." + i.id); }
        foreach (var k in texts.Keys) PlayerPrefs.DeleteKey(k);
        PlayerPrefs.DeleteKey("sealy.hat.tilt"); PlayerPrefs.DeleteKey("sealy.iap.golden");
        PlayerPrefs.SetInt("sealy.coins", 1000);
        CosmeticSets.Refresh();
        SceneManager.LoadScene("MainMenuScene"); yield return 2.0;
        SealyShop.Open(); yield return 0.5;
        Check(new[] { "Prizes", "Sets", "Sealy", "Hat", "Ball", "Trail", "Swim", "Coins", "Boost" }.All(t => Named("Tab " + t) != null), "the shop has its 9 pages");
        yield return Press("Tab Sets");
        Check(CosmeticSets.All.Where(CosmeticSets.Listed).All(s => GameObject.Find("Set " + s.id) != null), "SETS lists every set");
        Shot("shop_sets_new");
        yield return Press("Tab Hat");
        Shot("shop_hats");
        var cap = GameObject.Find("Item hat_cap").GetComponentInChildren<Button>(); cap.onClick.Invoke(); yield return 0.3;
        Check(PlayerSave.Coins == 600 && Cosmetics.Equipped(Cosmetics.Kind.Hat).id == "hat_cap", "CAP costs 400 coins and is put on (" + PlayerSave.Coins + ")");
        GameObject.Find("Item hat_tophat").GetComponentInChildren<Button>().onClick.Invoke(); yield return 0.3;
        Check(PlayerSave.Coins == 600 && Cosmetics.Equipped(Cosmetics.Kind.Hat).id == "hat_cap", "not enough coins: no TOP HAT");
        yield return Press("Tilt -1");
        var shown = GameObject.Find("Item hat_cap").GetComponentsInChildren<Image>().FirstOrDefault(i => i.name == Hats.Name);
        float left = shown != null ? Mathf.DeltaAngle(0f, shown.transform.localEulerAngles.z) : 0f;
        yield return Press("Tilt 1");
        shown = GameObject.Find("Item hat_cap").GetComponentsInChildren<Image>().FirstOrDefault(i => i.name == Hats.Name);
        float right = shown != null ? Mathf.DeltaAngle(0f, shown.transform.localEulerAngles.z) : 0f;
        Check(left > 10f && right < -10f && Cosmetics.HatTilt == 1, "LEFT and RIGHT tilt the hat (" + left.ToString("0") + ", " + right.ToString("0") + ")");
        Shot("shop_hats_right");
        yield return Press("Tab Swim"); Shot("shop_swim");
        yield return Press("Tab Ball"); Shot("shop_ball");

        // Wear a whole set.
        foreach (var id in PiecesOf("ocean", 5)) Cosmetics.Give(Cosmetics.Find(id));
        foreach (var id in PiecesOf("magic", 3)) Cosmetics.Give(Cosmetics.Find(id));
        yield return Press("Tab Sets");
        yield return Press("Wear magic");
        Check(CosmeticSets.WornPieces(CosmeticSets.Find("magic")) == 3 && Near(CosmeticSets.EnergyUse, 0.95f), "WEAR puts on the 3 MAGIC pieces that are owned: " + CosmeticSets.ActiveText());
        yield return Press("Wear ocean");
        Check(CosmeticSets.WornPieces(CosmeticSets.Find("ocean")) == 5 && Near(CosmeticSets.EnergyUse, 0.85f) && Near(CosmeticSets.SwimSpeed, 1.05f), "all 5 OCEAN pieces: " + CosmeticSets.ActiveText());
        Shot("shop_sets_ocean");
        Shot("shop_sets_tall", TallWidth, TallHeight);
        DevMode.On = true;      // purchases are test purchases here
        int coins = PlayerSave.Coins;
        yield return Press("Wear pirate");
        Check(CosmeticSets.OwnedPieces(CosmeticSets.Find("pirate")) == 5 && PlayerSave.Coins == coins && SealyIAP.Owns(SealyIAP.Packs.Find(p => p.id == SealyIAP.PiratePack)), "the PIRATE pack gives its 5 pieces and takes no coins");
        PlayerPrefs.SetInt("sealy.iap.golden", 1);
        Check(CosmeticSets.OwnedPieces(CosmeticSets.Find("gold")) == 5, "who bought the GOLDEN pack before has the crown and the gold stars too");
        yield return Press("Wear pirate");
        var view = GameObject.Find("View").GetComponent<ScrollRect>(); view.verticalNormalizedPosition = 0f; yield return 0.3;
        Shot("shop_sets_bottom");
        yield return Press("Tab Coins"); Shot("shop_coins");
        SealyShop.Close(); yield return 0.4;
        var menuSealy = GameObject.Find("Sealy");
        Check(menuSealy != null && menuSealy.transform.Find(Hats.Name) != null, "Sealy in the menu wears the new hat at once");
        Shot("menu_pirate");
        SealScreen.Open(LevelProgress.SceneNameFor(9), "LEVEL 9: " + LevelInfo.TitleOf(9)); yield return 0.5;
        Shot("choose_pirate");
        SealScreen.Close();

        // Christmas: who had the elf colour (with its hat) keeps the hat.
        PlayerPrefs.DeleteKey("sealy.hats.moved"); Cosmetics.Give(Cosmetics.Find("sealy_elf")); Cosmetics.Equip(Cosmetics.Find("sealy_elf"));
        typeof(SeasonEvent).GetMethod("HatsMoved", BindingFlags.NonPublic | BindingFlags.Static).Invoke(null, null);
        Check(Cosmetics.Equipped(Cosmetics.Kind.Hat).id == "hat_elf", "an elf from before keeps the elf hat");

        // ---------------------------------------------------------------- what the bonuses do in a level
        Cosmetics.TestLook = new string[0];
        Seals.TestPick = Seals.Kind.Sealy;
        string level = LevelProgress.SceneNameFor(9);
        Time.timeScale = 1f; SceneManager.LoadScene(level); yield return 1.5;
        float health = PlayerManagerScript.Instance.playerHealth, leap = Seals.LeapBoost, speed = PlayerMovement.FindMain().TopSpeed, wait = Seals.Recharge(Seals.Ability.BodySlam);
        float energy = EnergyFor(), hurt = HurtFor(20f);
        int plain = PowerUps.LevelUses(0);

        Cosmetics.TestLook = PiecesOf("candy", 5); SceneManager.LoadScene(level); yield return 1.5;
        float more = PlayerManagerScript.Instance.playerHealth;
        Check(Near(more / health, 1.15f), "CANDY: 15% more health (" + health + " -> " + more + ")");
        PlayerManagerScript.Instance.playerTotalPoints = 200; coins = PlayerSave.Coins;
        int paid = GameManagerScript.Instance.BankCoins();
        Check(paid == 210 && PlayerSave.Coins - coins == 210, "CANDY: 200 points pay 210 coins (" + paid + ")");
        Cosmetics.TestLook = PiecesOf("ocean", 5);
        Check(Near(EnergyFor() / energy, 0.85f) && Near(PlayerMovement.FindMain().TopSpeed / speed, 1.05f), "OCEAN: 15% less energy, 5% faster");
        Cosmetics.TestLook = PiecesOf("pirate", 5);
        float less = HurtFor(20f);
        Check(Near(less / hurt, 0.85f), "PIRATE: a hit of " + hurt + " takes " + less);
        Cosmetics.TestLook = PiecesOf("rainbow", 5);
        Check(Near(Seals.LeapBoost * Seals.LeapBoost / (leap * leap), 1.15f), "RAINBOW: leaps 15% higher");
        Cosmetics.TestLook = PiecesOf("magic", 5); PowerUps.Refill();
        Check(Near(Seals.Recharge(Seals.Ability.BodySlam) / wait, 0.9f) && PowerUps.LevelUses(0) == plain + 1 && PowerUps.UsesLeft(PowerUps.Slot(0)) == plain + 1 && PowerUps.UsesLeft(PowerUps.Slot(1)) == PowerUps.Uses(PowerUps.Slot(1)), "MAGIC: abilities ready sooner, one more use of the first power-up only");
        Cosmetics.TestLook = PiecesOf("magic", 1);
        Check(CosmeticSets.ActiveText() == "", "one piece gives nothing yet");

        // ---------------------------------------------------------------- hats and trails on each seal
        var kinds = new[] { Seals.Kind.Sealy, Seals.Kind.Secelia, Seals.Kind.Tuf };
        for (int i = 0; i < sets; i++)
        {
            var set = CosmeticSets.All[i];
            Seals.TestPick = kinds[i % 3];
            Cosmetics.TestLook = PiecesOf(set.id, 5);
            PlayerPrefs.SetInt("sealy.hat.tilt", i % 3 - 1);
            Time.timeScale = 1f; SceneManager.LoadScene(level); yield return 2.2;
            Calm();
            var seal = PlayerMovement.FindMain();
            var hats = seal.GetComponentsInChildren<SpriteRenderer>().Where(r => r.name == Hats.Name).ToArray();
            var body = hats.Length > 0 ? hats[0].transform.parent.GetComponent<SpriteRenderer>() : null;
            bool onTop = body != null && hats[0].bounds.max.y > body.bounds.max.y && hats[0].bounds.min.y < body.bounds.max.y && Mathf.Abs(hats[0].bounds.center.x - body.bounds.center.x) < body.bounds.size.x * 0.5f;
            Shot("wear_" + set.id);
            Rect room; PlayArea.TryGet(out room);
            float line; PlayArea.TryWaterTop(out line);
            var trail = FindFirstObjectByType<SwimTrail>();
            seal.transform.position = new Vector3(room.center.x - 1.3f, line - 3.2f, seal.transform.position.z);
            seal.ReleaseMoveInput(); yield return 1.4;
            int still = trail.Showing, bits = 0, old = 0, ribbon = 0; bool taken = false;
            double end = Now + 1.5;
            while (Now < end)
            {
                seal.SetMoveInput(Now < end - 0.75 ? new Vector2(1f, -0.1f) : new Vector2(-0.9f, 0.3f));
                yield return 0.0;
                bits = Mathf.Max(bits, trail.Showing); ribbon = Mathf.Max(ribbon, trail.RibbonPoints); old = Mathf.Max(old, TailBubbles().Length);
                if (!taken && Now > end - 0.4) { taken = true; Shot("swim_" + set.id); }
            }
            seal.ReleaseMoveInput();
            Check(hats.Length == 1 && onTop && bits > 5 && still == 0 && (ribbon > 4) == CosmeticSets.Piece(set, Cosmetics.Kind.Swim).ribbon && old == 0,
                set.name + " on " + Seals.Current + ": hat on the head (" + hats.Length + ", " + onTop + "), underwater trail while swimming (resting " + still + ", most " + bits + ", ribbon points " + ribbon + ", team bubbles " + old + ")");
        }
        Cosmetics.TestLook = new string[0]; yield return 0.3;
        Check(!PlayerMovement.FindMain().GetComponentsInChildren<SpriteRenderer>().Any(r => r.name == Hats.Name), "NO HAT takes it off");
        Seals.TestPick = Seals.Kind.Sealy;
    }

    private static float EnergyFor()
    {
        var p = PlayerManagerScript.Instance;
        p.playerEnergy = 50f; p.SwitchDirectionEnergy();
        float used = 50f - p.playerEnergy; p.playerEnergy = 50f;
        return used;
    }

    private static float HurtFor(float hit)
    {
        var p = PlayerManagerScript.Instance;
        float before = p.playerHealth; p.EditPlayerHealth(false, hit);
        float took = before - p.playerHealth; p.playerHealth = before;
        return took;
    }
}
