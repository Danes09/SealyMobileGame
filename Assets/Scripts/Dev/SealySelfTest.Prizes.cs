using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Self-test, part "prizes" (-sealyPart prizes): the prize machine, its chances, tickets and the shop page.
// It opens prizes (and puts the saved game back), so it runs alone.
public partial class SealySelfTest
{
    private static bool Shows(string text) { return All<TextMeshProUGUI>().Any(t => t.text != null && t.text.Contains(text)); }

    IEnumerator PrizesScript()
    {
        // ---------------------------------------------------------------- put back at the end
        var levelKeys = Enumerable.Range(1, 60).Select(i => "sealy.prize.level." + i);
        var numbers = SealKeys.Concat(Cosmetics.All.SelectMany(i => new[] { "sealy.own." + i.id, "sealy.ads." + i.id })).Concat(levelKeys)
            .Concat(new[] { "sealy.iap.golden", "sealy.prize.tickets", "sealy.prize.dry" }).Distinct().ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
        var texts = CosmeticSets.Kinds.Select(k => "sealy.equip." + k).Concat(new[] { "sealy.prize.giftday", "sealy.prize.adday" }).ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? PlayerPrefs.GetString(k) : null);
        atEnd = () =>
        {
            foreach (var s in numbers) if (s.Value.HasValue) PlayerPrefs.SetInt(s.Key, s.Value.Value); else PlayerPrefs.DeleteKey(s.Key);
            foreach (var s in texts) if (s.Value != null) PlayerPrefs.SetString(s.Key, s.Value); else PlayerPrefs.DeleteKey(s.Key);
            PlayerPrefs.Save();
        };
        System.Action wipe = () =>
        {
            foreach (var k in numbers.Keys.Where(k => k.StartsWith("sealy.own.") || k.StartsWith("sealy.ads.") || k.StartsWith("sealy.prize.") || k == "sealy.iap.golden")) PlayerPrefs.DeleteKey(k);
            foreach (var k in texts.Keys) PlayerPrefs.DeleteKey(k);
            PlayerPrefs.SetInt("sealy.coins", 1000);
            CosmeticSets.Refresh();
        };
        Cosmetics.TestLook = null;
        wipe();

        // ---------------------------------------------------------------- the chances
        var pool = PrizeMachine.Pool();
        Check(PrizeMachine.Tiers.All(t => pool.Any(i => PrizeMachine.TierOf(i) == t)) && Mathf.Abs(PrizeMachine.Tiers.Sum(t => PrizeMachine.TierChance(t)) - 1f) < 0.0001f && Mathf.Abs(pool.Sum(i => PrizeMachine.Chance(i, pool)) - 1f) < 0.0001f,
            "the chances of the 4 colours, and of all " + pool.Count + " prizes, add up to 100%");
        Check(pool.All(i => i.unlock != Cosmetics.Unlock.Free && i.price + (i.productId ?? "").Length > 0), "every prize can also be bought or unlocked directly");
        var random = new System.Random(12345);
        const int rolls = 200000;
        var count = pool.ToDictionary(i => i, i => 0);
        for (int i = 0; i < rolls; i++) count[PrizeMachine.Pick(pool, pool, random.NextDouble())]++;
        float worst = 0f; string tiers = "";
        foreach (var i in pool) { float p = PrizeMachine.Chance(i, pool); worst = Mathf.Max(worst, Mathf.Abs(count[i] / (float)rolls - p) / Mathf.Sqrt(p * (1f - p) / rolls)); }
        foreach (var t in PrizeMachine.Tiers) tiers += " " + t + " " + (100f * pool.Where(i => PrizeMachine.TierOf(i) == t).Sum(i => count[i]) / rolls).ToString("0.00") + "%";
        Check(worst < 4.5f, rolls + " prizes match the chances on screen:" + tiers + " (worst prize " + worst.ToString("0.0") + " sigma)");

        // ---------------------------------------------------------------- opening: ticket, new or coins, the sure set piece
        Check(PrizeMachine.Open() == null && PlayerSave.Coins == 1000, "no ticket, no prize");
        PrizeMachine.AddTickets(400);
        int dry = 0, longest = 0, news = 0, doubles = 0, opened = 0, coins = PlayerSave.Coins; bool right = true, promised = true;
        while (PrizeMachine.SureIn > 0 && PrizeMachine.Tickets > 0)
        {
            int sure = PrizeMachine.SureIn, had = PrizeMachine.Tickets;
            var before = pool.Where(Cosmetics.Owned).ToList();
            var p = PrizeMachine.Open(random);
            opened++;
            bool piece = p.isNew && p.item.set != null;
            dry = piece ? 0 : dry + 1; longest = Mathf.Max(longest, dry);
            if (sure == 1) promised &= piece;
            if (p.isNew) news++; else { doubles++; coins += PrizeMachine.DoubleCoins(p.tier); }
            right &= p.isNew == !before.Contains(p.item) && Cosmetics.Owned(p.item) && PlayerSave.Coins == coins && PrizeMachine.Tickets == had - 1;
        }
        Check(right, opened + " prizes opened: " + news + " new, " + doubles + " doubles paid " + (coins - 1000) + " coins, one ticket each");
        Check(promised && longest < PrizeMachine.SureEvery && PrizeMachine.SureIn == 0, "never more than " + longest + " prizes without a new set piece (" + PrizeMachine.SureEvery + " is the promise), until all pieces are there");

        // ---------------------------------------------------------------- free tickets, once a day
        wipe();
        Check(PrizeMachine.TakeGift() && !PrizeMachine.TakeGift() && PrizeMachine.AdWatched() && !PrizeMachine.AdWatched() && PrizeMachine.Tickets == 2, "one gift and one ad ticket a day");
        PlayerPrefs.SetString("sealy.prize.giftday", "20200101");
        Check(PrizeMachine.GiftReady, "the next day there is a gift again");

        // ---------------------------------------------------------------- the shop page
        wipe();
        PrizeMachine.TestSelling = false;
        SceneManager.LoadScene("MainMenuScene"); yield return 2.0;
        SealyShop.Open(); yield return 0.5;
        Check(GameObject.Find("Machine") != null && Named("OpenPrize") != null && !Named("OpenPrize").interactable, "the shop opens on PRIZES; without tickets nothing can be opened");
        Check(PrizeMachine.Tiers.All(t => GameObject.Find("Chance " + t) != null) && Shows("60%") && Shows("28%") && Shows("9%") && Shows("3%"), "the chances are on the page before anything is opened");
        Check(Named("Buy 5") == null && Named("Buy 12") == null, "ticket sale off: no ticket packs");
        string said = null;
        SealyIAP.Buy(SealyIAP.Packs.Find(p => p.id == SealyIAP.TicketsSmall), (ok, m) => said = ok + " " + m);
        Check(PrizeMachine.Tickets == 0 && said == "False NOT FOR SALE", "ticket sale off: buying is refused (" + said + ")");
        Shot("prizes_empty");
        yield return Press("TakeGift");
        Check(PrizeMachine.Tickets == 1 && Named("OpenPrize").interactable && !Named("TakeGift").interactable && GameObject.Find("Badge") != null, "DAILY GIFT gives a ticket and the tab shows a 1");
        yield return Press("AllChances"); yield return 0.2;
        Check(pool.All(i => GameObject.Find("Prize " + i.id) != null), "ALL PRIZES shows every prize with its chance");
        Shot("prizes_chances");
        GameObject.Find("ChanceView").GetComponent<ScrollRect>().verticalNormalizedPosition = 0f; yield return 0.3;
        Shot("prizes_chances_end");
        yield return Press("CloseChances");
        Check(GameObject.Find("Chances") == null, "X goes back to the shop");

        PrizeMachine.TestSelling = true;
        PrizeMachine.AddTickets(4); yield return 0.3;
        Shot("prizes"); Shot("prizes_tall", TallWidth, TallHeight);
        GameObject.Find("View").GetComponent<ScrollRect>().verticalNormalizedPosition = 0f; yield return 0.3;
        Shot("prizes_sale");
        DevMode.On = true;      // purchases are test purchases here
        int tickets = PrizeMachine.Tickets;
        yield return Press("Buy 5"); yield return Press("Buy 12");
        Check(PrizeMachine.Tickets == tickets + 17, "ticket sale on: the packs give 5 and 12 tickets");

        // The animation: the prize is there from the first moment.
        tickets = PrizeMachine.Tickets;
        int things = pool.Count(Cosmetics.Owned), money = PlayerSave.Coins;
        Named("OpenPrize").onClick.Invoke();
        Check(PrizeMachine.Tickets == tickets - 1 && (pool.Count(Cosmetics.Owned) == things + 1 || PlayerSave.Coins > money), "the prize is saved before the animation");
        yield return 0.4; Shot("open_1_shake");
        yield return 0.75; Shot("open_2_capsule");
        yield return 1.9;
        Check(GameObject.Find("PrizeCard") != null && Named("PrizeOk") != null && Named("OpenAnother") != null, "the prize comes out");
        Shot("open_3_prize");
        if (Named("WearPrize") != null)
        {
            var won = Cosmetics.All.Where(i => pool.Contains(i) && Cosmetics.Owned(i)).ToList();
            yield return Press("WearPrize");
            Check(won.Any(i => Cosmetics.Equipped(i.kind) == i) && GameObject.Find("PrizeShow") == null, "WEAR IT puts it on");
        }

        // A tap skips the animation; the best prize and a double, for the pictures.
        PlayerPrefs.SetInt("sealy.prize.dry", 0);
        foreach (var i in pool) if (i.productId != SealyIAP.GoldenPack) PlayerPrefs.SetInt("sealy.own." + i.id, 1); else PlayerPrefs.DeleteKey("sealy.own." + i.id);
        PlayerPrefs.SetInt("sealy.prize.dry", PrizeMachine.SureEvery - 1);
        PrizeMachine.AddTickets(1); yield return 0.3;
        Check(Shows("THE NEXT PRIZE IS A NEW SET PIECE!"), "the page says when the next one is sure");
        yield return Press("OpenPrize");
        GameObject.Find("PrizeShow").GetComponent<Button>().onClick.Invoke(); yield return 0.5;
        Check(GameObject.Find("PrizeCard") != null && Shows("LEGENDARY") && Shows("GOLDEN SET: 1 OF 5"), "a tap skips to the prize; the sure piece is one that was missing");
        Shot("open_legendary");
        foreach (var i in pool) PlayerPrefs.SetInt("sealy.own." + i.id, 1);
        CosmeticSets.Refresh();
        yield return Press("OpenAnother");
        GameObject.Find("PrizeShow").GetComponent<Button>().onClick.Invoke(); yield return 0.5;
        Check(Shows("YOU HAVE IT: +") && Named("WearPrize") == null, "one you have pays coins");
        Shot("open_double");
        yield return Press("PrizeOk");
        Check(Shows("YOU HAVE EVERY SET PIECE!") && SealyIAP.Owns(SealyIAP.Packs.Find(p => p.id == SealyIAP.GoldenPack)), "with every piece the packs are not sold again");
        yield return Press("Tab Hat"); yield return Press("Tab Coins"); Shot("shop_coins");
        SealyShop.Close(); yield return 0.3;
        Check(!SealyShop.IsOpen, "the shop closes");

        // ---------------------------------------------------------------- winning gives tickets, once a level
        PrizeMachine.Frozen = false;
        Cosmetics.TestLook = new string[0];
        int boss = Enumerable.Range(1, 27).First(LevelInfo.IsBoss);
        foreach (var level in new[] { 9, boss, 9 })
        {
            bool first = PlayerPrefs.GetInt("sealy.prize.level." + level, 0) == 0;
            Time.timeScale = 1f; SceneManager.LoadScene(LevelProgress.SceneNameFor(level)); yield return 2.5;
            int had = PrizeMachine.Tickets, want = !first ? 0 : level == boss ? 2 : 1;
            PlayerManagerScript.Instance.playerTotalPoints = 70;
            GameManagerScript.Instance.WinLevel(); yield return 1.8;
            var row = GameObject.Find("TicketRow");
            Check(PrizeMachine.Tickets - had == want && (row != null) == (want > 0), "level " + level + (first ? "" : " again") + ": +" + (PrizeMachine.Tickets - had) + " tickets" + (want > 0 ? ", shown on the win screen" : ""));
            Shot(first ? "win_level_" + level : "win_again");
            if (row != null)
            {
                var ad = GameObject.Find("AdDouble");
                Vector3[] a = new Vector3[4], b = new Vector3[4], c = new Vector3[4];
                ((RectTransform)row.transform).GetWorldCorners(a); ((RectTransform)ad.transform).GetWorldCorners(b);
                ((RectTransform)FindFirstObjectByType<ResultPanel>().coinsText.transform.parent).GetWorldCorners(c);
                Check(a[0].y >= b[1].y - 1f && a[1].y <= c[0].y + 1f, "the tickets stand between the coins and the ad button");
            }
        }
        PrizeMachine.Frozen = true;
        PrizeMachine.TestSelling = null;
        Time.timeScale = 1f;
    }
}
