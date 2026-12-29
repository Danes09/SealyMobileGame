using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// Sets of five cosmetics (seal colour, hat, ball, ball trail, underwater trail) and the small bonuses for wearing 2, 4 or all 5
/// pieces of one. A new set is one line here plus five items in Cosmetics with its id: no other code.
/// Limits: one bonus is at most 10%, and everything of one kind together at most 15%, so no set is needed to win a level.
/// </summary>
public static class CosmeticSets
{
    public enum Buff { Jump, Energy, Swim, Damage, Health, Coins, Recharge, Power }

    public struct Bonus
    {
        public Buff buff;
        public float amount;       // 0.05 = 5%. Power: number of extra uses.
        public Bonus(Buff buff, float amount) { this.buff = buff; this.amount = amount; }
    }

    public class Set
    {
        public string id, name;
        public Color colour;
        public Bonus two, four, five;
        public string season;      // listed only during that event, or once a piece is owned
        public string productId;   // sold as a whole for real money
    }

    public const float MostOne = 0.10f, MostTogether = 0.15f;
    public static readonly int[] Steps = { 2, 4, 5 };

    public static readonly List<Set> All = new List<Set>
    {
        new Set { id = "xmas",    name = "CHRISTMAS", colour = Cosmetics.Hex("D64550"), two = new Bonus(Buff.Coins, 0.05f),    four = new Bonus(Buff.Jump, 0.05f),     five = new Bonus(Buff.Power, 1f), season = "xmas" },
        new Set { id = "ocean",   name = "OCEAN",     colour = Cosmetics.Hex("2E7FD0"), two = new Bonus(Buff.Energy, 0.05f),   four = new Bonus(Buff.Swim, 0.05f),     five = new Bonus(Buff.Energy, 0.10f) },
        new Set { id = "candy",   name = "CANDY",     colour = Cosmetics.Hex("E0609F"), two = new Bonus(Buff.Health, 0.05f),   four = new Bonus(Buff.Coins, 0.05f),    five = new Bonus(Buff.Health, 0.10f) },
        new Set { id = "magic",   name = "MAGIC",     colour = Cosmetics.Hex("7A4FD0"), two = new Bonus(Buff.Energy, 0.05f),   four = new Bonus(Buff.Recharge, 0.10f), five = new Bonus(Buff.Power, 1f) },
        new Set { id = "rainbow", name = "RAINBOW",   colour = Cosmetics.Hex("2FA88A"), two = new Bonus(Buff.Jump, 0.05f),     four = new Bonus(Buff.Damage, 0.05f),   five = new Bonus(Buff.Jump, 0.10f) },
        new Set { id = "gold",    name = "GOLDEN",    colour = Cosmetics.Hex("C98A1B"), two = new Bonus(Buff.Coins, 0.05f),    four = new Bonus(Buff.Energy, 0.05f),   five = new Bonus(Buff.Coins, 0.10f), productId = SealyIAP.GoldenPack },
        new Set { id = "pirate",  name = "PIRATE",    colour = Cosmetics.Hex("4A5068"), two = new Bonus(Buff.Damage, 0.05f),   four = new Bonus(Buff.Coins, 0.05f),    five = new Bonus(Buff.Damage, 0.10f), productId = SealyIAP.PiratePack },
    };

    /// <summary>The order the pieces are shown in.</summary>
    public static readonly Cosmetics.Kind[] Kinds = { Cosmetics.Kind.Sealy, Cosmetics.Kind.Hat, Cosmetics.Kind.Ball, Cosmetics.Kind.Trail, Cosmetics.Kind.Swim };

    public static Set Find(string id) { return id == null ? null : All.Find(s => s.id == id); }
    public static Cosmetics.Item Piece(Set set, Cosmetics.Kind kind) { return Cosmetics.All.Find(i => i.set == set.id && i.kind == kind); }
    public static int OwnedPieces(Set set) { return Kinds.Count(k => Cosmetics.Owned(Piece(set, k))); }
    public static int WornPieces(Set set) { return Kinds.Count(k => Cosmetics.Equipped(k).set == set.id); }
    public static bool Listed(Set set) { return set.season == null || SeasonEvent.Active(set.season) || OwnedPieces(set) > 0; }
    public static Bonus At(Set set, int step) { return step == 0 ? set.two : step == 1 ? set.four : set.five; }

    /// <summary>Puts on every piece of the set that is owned.</summary>
    public static void Wear(Set set)
    {
        foreach (var k in Kinds) { var item = Piece(set, k); if (Cosmetics.Owned(item) && Cosmetics.Equipped(k) != item) Cosmetics.Equip(item); }
    }

    // ------------------------------------------------------------------ what the worn pieces give

    private static float[] totals;     // worked out once, and again after a change: asked for every frame

    /// <summary>Called by Cosmetics after every change.</summary>
    public static void Refresh() { totals = null; }

    /// <summary>What a list of worn pieces gives in total for each kind of bonus.</summary>
    public static float[] Totals(System.Func<Set, int> worn)
    {
        var sum = new float[System.Enum.GetValues(typeof(Buff)).Length];
        foreach (var s in All)
        {
            int n = worn(s);
            for (int i = 0; i < Steps.Length; i++) if (n >= Steps[i]) { var b = At(s, i); sum[(int)b.buff] += b.amount; }
        }
        for (int i = 0; i < sum.Length; i++) sum[i] = Mathf.Min(sum[i], i == (int)Buff.Power ? 1f : MostTogether);
        return sum;
    }

    public static float Total(Buff b)
    {
        if (totals == null) totals = Totals(WornPieces);
        return totals[(int)b];
    }

    /// <summary>Leap speed, times this: the height goes with the square of the speed.</summary>
    public static float Leap { get { return Mathf.Sqrt(1f + Total(Buff.Jump)); } }
    public static float EnergyUse { get { return 1f - Total(Buff.Energy); } }
    public static float SwimSpeed { get { return 1f + Total(Buff.Swim); } }
    public static float DamageTaken { get { return 1f - Total(Buff.Damage); } }
    public static float Health { get { return 1f + Total(Buff.Health); } }
    public static float Coins { get { return 1f + Total(Buff.Coins); } }
    public static float RechargeTime { get { return 1f - Total(Buff.Recharge); } }
    /// <summary>Extra uses per level of the first power-up.</summary>
    public static int PowerUses { get { return Mathf.RoundToInt(Total(Buff.Power)); } }

    public static string Text(Buff b, float amount)
    {
        string p = Mathf.RoundToInt(amount * 100f) + "%";
        switch (b)
        {
            case Buff.Jump: return "JUMPS " + p + " HIGHER";
            case Buff.Energy: return "USES " + p + " LESS ENERGY";
            case Buff.Swim: return "SWIMS " + p + " FASTER";
            case Buff.Damage: return "HITS HURT " + p + " LESS";
            case Buff.Health: return "+" + p + " HEALTH";
            case Buff.Coins: return "+" + p + " COINS";
            case Buff.Recharge: return "ABILITIES " + p + " SOONER";
            default: return "POWER-UP 1: +1 USE";
        }
    }

    /// <summary>Everything the worn pieces give, in one line; empty when nothing.</summary>
    public static string ActiveText()
    {
        var parts = new List<string>();
        foreach (Buff b in System.Enum.GetValues(typeof(Buff))) if (Total(b) > 0f) parts.Add(Text(b, Total(b)));
        return string.Join("   ", parts);
    }
}
