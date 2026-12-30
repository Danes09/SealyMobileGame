using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// The prize machine: one ticket gives one cosmetic, never a seal or a power-up. Every prize can also be bought directly.
/// Tickets are earned (first win of a level, one gift a day, one ad a day) and can be sold for real money when SellTickets is on.
/// The chances shown on screen come from Chance(), the same numbers that pick the prize.
/// </summary>
public static class PrizeMachine
{
    /// <summary>
    /// Selling tickets for real money. OFF until the team decides: paid random items raise the age rating in Europe
    /// (PEGI 16 by default since June 2026) and are not allowed everywhere. In dev mode the test packs always show.
    /// Coins never buy tickets, because coins are sold for real money too.
    /// </summary>
    public static readonly bool SellTickets = false;
    public static bool Selling { get { return TestSelling ?? (SellTickets || DevMode.On); } }
    public static bool? TestSelling;

    /// <summary>Self-test: winning a level leaves the saved tickets alone.</summary>
    public static bool Frozen;

    public enum Tier { Common, Rare, Epic, Legendary }
    public static readonly Tier[] Tiers = { Tier.Common, Tier.Rare, Tier.Epic, Tier.Legendary };
    private static readonly float[] tierChance = { 0.60f, 0.28f, 0.09f, 0.03f };
    private static readonly int[] doubleCoins = { 75, 150, 300, 600 };
    private static readonly Color[] tierColour = { Cosmetics.Hex("3C98F0"), Cosmetics.Hex("3FB457"), Cosmetics.Hex("9460EA"), Cosmetics.Hex("E9A21F") };

    /// <summary>At the latest every so many prizes there is a set piece the player does not have yet.</summary>
    public const int SureEvery = 10;
    public const int PerLevel = 1, PerBoss = 2;

    public static float TierChance(Tier t) { return tierChance[(int)t]; }
    public static int DoubleCoins(Tier t) { return doubleCoins[(int)t]; }
    public static Color ColourOf(Tier t) { return tierColour[(int)t]; }

    /// <summary>By what the item costs in the shop.</summary>
    public static Tier TierOf(Cosmetics.Item i)
    {
        if (i.unlock == Cosmetics.Unlock.Purchase) return Tier.Legendary;
        if (i.unlock == Cosmetics.Unlock.Ads) return i.price >= 3 ? Tier.Rare : Tier.Common;
        return i.price <= 500 ? Tier.Common : i.price <= 1000 ? Tier.Rare : Tier.Epic;
    }

    /// <summary>What is in the machine now: everything that is not free, event items only during their event.</summary>
    public static List<Cosmetics.Item> Pool()
    {
        return Cosmetics.All.Where(i => i.unlock != Cosmetics.Unlock.Free && (i.season == null || SeasonEvent.Active(i.season))).ToList();
    }

    /// <summary>Chance of one prize: its colour's chance, shared equally by all prizes of that colour.</summary>
    public static float Chance(Cosmetics.Item item, List<Cosmetics.Item> pool)
    {
        var t = TierOf(item);
        return TierChance(t) / pool.Count(i => TierOf(i) == t);
    }

    // ------------------------------------------------------------------ tickets

    private const string TicketKey = "sealy.prize.tickets", DryKey = "sealy.prize.dry", GiftKey = "sealy.prize.giftday", AdKey = "sealy.prize.adday", LevelKey = "sealy.prize.level.";

    public static event Action Changed;
    private static void Notify() { PlayerPrefs.Save(); if (Changed != null) Changed(); }

    public static int Tickets { get { return Mathf.Max(0, PlayerPrefs.GetInt(TicketKey, 0)); } }

    public static void AddTickets(int n)
    {
        if (n <= 0) return;
        PlayerPrefs.SetInt(TicketKey, Tickets + n);
        Notify();
    }

    /// <summary>Tickets for a level that was not won before. Returns how many.</summary>
    public static int LevelWon(int level)
    {
        if (Frozen || level <= 0 || PlayerPrefs.GetInt(LevelKey + level, 0) == 1) return 0;
        PlayerPrefs.SetInt(LevelKey + level, 1);
        int n = LevelInfo.IsBoss(level) ? PerBoss : PerLevel;
        AddTickets(n);
        return n;
    }

    private static string Today { get { return DateTime.Now.ToString("yyyyMMdd"); } }
    public static bool GiftReady { get { return PlayerPrefs.GetString(GiftKey, "") != Today; } }
    public static bool AdReady { get { return PlayerPrefs.GetString(AdKey, "") != Today; } }

    public static bool TakeGift() { return Daily(GiftKey, GiftReady); }
    public static bool AdWatched() { return Daily(AdKey, AdReady); }

    private static bool Daily(string key, bool ready)
    {
        if (!ready) return false;
        PlayerPrefs.SetString(key, Today);
        AddTickets(1);
        return true;
    }

    // ------------------------------------------------------------------ one prize

    public class Prize
    {
        public Cosmetics.Item item;
        public Tier tier;
        public bool isNew;
        public int coins;      // for one the player already has
    }

    private static List<Cosmetics.Item> MissingPieces(List<Cosmetics.Item> pool) { return pool.Where(i => i.set != null && !Cosmetics.Owned(i)).ToList(); }

    /// <summary>In how many prizes at the latest a new set piece comes; 0 when there is none left to get.</summary>
    public static int SureIn
    {
        get { return MissingPieces(Pool()).Count == 0 ? 0 : Mathf.Max(1, SureEvery - PlayerPrefs.GetInt(DryKey, 0)); }
    }

    /// <summary>Takes a ticket and gives the prize at once (the animation comes after, so closing the game loses nothing). Null without a ticket.</summary>
    public static Prize Open(System.Random random = null)
    {
        if (Tickets <= 0) return null;
        var pool = Pool();
        var from = SureIn == 1 ? MissingPieces(pool) : pool;
        var item = Pick(from, pool, (random ?? dice).NextDouble());
        var prize = new Prize { item = item, tier = TierOf(item), isNew = !Cosmetics.Owned(item) };

        PlayerPrefs.SetInt(TicketKey, Tickets - 1);
        PlayerPrefs.SetInt(DryKey, prize.isNew && item.set != null ? 0 : PlayerPrefs.GetInt(DryKey, 0) + 1);
        if (prize.isNew) Cosmetics.Give(item);
        else { prize.coins = DoubleCoins(prize.tier); PlayerSave.AddCoins(prize.coins); }
        Notify();
        return prize;
    }

    private static readonly System.Random dice = new System.Random();

    /// <summary>One of `from`, by the chances they have in the whole machine. roll: 0 to 1.</summary>
    public static Cosmetics.Item Pick(List<Cosmetics.Item> from, List<Cosmetics.Item> pool, double roll)
    {
        double left = roll * from.Sum(i => (double)Chance(i, pool));
        foreach (var i in from)
        {
            left -= Chance(i, pool);
            if (left < 0.0) return i;
        }
        return from[from.Count - 1];
    }
}
