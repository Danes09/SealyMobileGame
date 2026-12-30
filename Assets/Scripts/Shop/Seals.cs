using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The seals the player can swim as, and the abilities of each. The choice and the upgrades are saved.
///   SEALY    all-rounder: slow-motion aim lasts longer
///   SECELIA  leaps a little higher; air leap, quick escape in the air, quick escape underwater.
///            Free after level 6, or bought earlier (one purchase).
///   TUF      takes less damage, swims slower and uses more energy; body slam, heavy hit, crate throw.
///            Free after level 10 (where Tuf is fed), or bought earlier.
/// What the abilities do in a level is in SealAbilities; the choosing screen is SealScreen.
/// </summary>
public static class Seals
{
    public enum Kind { Sealy, Secelia, Tuf }

    public class Info
    {
        public Kind kind;
        public string name, style, passive, picture, productId;
        public int freeAfterLevel;      // 0 = open from the start
        public Color colour;
        public Ability[] abilities;
    }

    public enum Ability { AirLeap, EscapeAir, EscapeWater, BodySlam, HeavyHit, CrateThrow }
    /// <summary>What an upgrade improves: how long it lasts, how strong it is, how fast it is ready again.</summary>
    public enum Track { Longer, Stronger, Faster }

    public class Upgrade
    {
        public Track track;
        public int[] prices;
        public float first, step;       // value without upgrades, and how much each one adds
        public string now, more;        // "LASTS {0}s", "+1s"
    }

    public class AbilityInfo
    {
        public Ability ability;
        public string name, about, icon;
        public Color colour;
        public Upgrade[] upgrades;
    }

    public static readonly List<Info> All = new List<Info>
    {
        new Info { kind = Kind.Sealy, name = "SEALY", style = "ALL-ROUNDER", passive = "SLOW-MOTION AIM LASTS LONGER", picture = "sealy",
            colour = new Color(0.3f, 0.7f, 0.95f), abilities = new Ability[0] },
        new Info { kind = Kind.Secelia, name = "SECELIA", style = "QUICK LEAPER", passive = "LEAPS A LITTLE HIGHER", picture = "secelia",
            colour = new Color(1f, 0.55f, 0.7f), freeAfterLevel = 6, productId = SealyIAP.Secelia,
            abilities = new[] { Ability.AirLeap, Ability.EscapeAir, Ability.EscapeWater } },
        new Info { kind = Kind.Tuf, name = "TUF", style = "HEAVY HITTER", passive = "TAKES LESS DAMAGE, SWIMS SLOWER", picture = "tuf",
            colour = new Color(0.85f, 0.6f, 0.38f), freeAfterLevel = 10, productId = SealyIAP.Tuf,
            abilities = new[] { Ability.BodySlam, Ability.HeavyHit, Ability.CrateThrow } },
    };

    public static readonly List<AbilityInfo> Abilities = new List<AbilityInfo>
    {
        new AbilityInfo { ability = Ability.AirLeap, name = "AIR LEAP", icon = "air_leap", colour = new Color(0.25f, 0.62f, 0.95f),
            about = "In the air, tap above the water: she shoots there.",
            upgrades = new[] {
                new Upgrade { track = Track.Stronger, prices = new[] { 100, 200, 300, 400 }, first = 2.4f, step = 0.3f, now = "REACH {0:0.0}", more = "+0.3" },
                new Upgrade { track = Track.Faster, prices = new[] { 100, 200, 300, 400 }, first = 5f, step = -1f, now = "READY IN {0:0}s", more = "-1s" } } },
        new AbilityInfo { ability = Ability.EscapeAir, name = "QUICK ESCAPE: AIR", icon = "escape_air", colour = new Color(1f, 0.6f, 0.2f),
            about = "Hit in the air? No damage: tap where to jump.", upgrades = Escape() },
        new AbilityInfo { ability = Ability.EscapeWater, name = "QUICK ESCAPE: WATER", icon = "escape_water", colour = new Color(0.3f, 0.8f, 0.8f),
            about = "The same against mines, bombs and crates in the water.", upgrades = Escape() },
        new AbilityInfo { ability = Ability.BodySlam, name = "BODY SLAM", icon = "body_slam", colour = new Color(1f, 0.6f, 0.2f),
            about = "Jump and crash down: the wave hits enemies near Tuf.",
            upgrades = new[] {
                new Upgrade { track = Track.Longer, prices = new[] { 100, 200, 300, 400 }, first = 3.2f, step = 0.4f, now = "REACH {0:0.0}", more = "+0.4" },
                new Upgrade { track = Track.Stronger, prices = new[] { 300, 600 }, first = 1f, step = 1f, now = "DAMAGE {0:0}", more = "+1" },
                new Upgrade { track = Track.Faster, prices = new[] { 100, 200, 300, 400 }, first = 12f, step = -1.5f, now = "READY IN {0:0.#}s", more = "-1.5s" } } },
        new AbilityInfo { ability = Ability.HeavyHit, name = "HEAVY HIT", icon = "heavy_hit", colour = new Color(0.6f, 0.4f, 0.9f),
            about = "The ball hurts more. Swimming uses more energy.",
            upgrades = new[] {
                new Upgrade { track = Track.Longer, prices = new[] { 100, 200, 300, 400 }, first = 6f, step = 1f, now = "LASTS {0:0}s", more = "+1s" },
                new Upgrade { track = Track.Stronger, prices = new[] { 300, 600 }, first = 1f, step = 1f, now = "DAMAGE +{0:0}", more = "+1" },
                new Upgrade { track = Track.Faster, prices = new[] { 100, 200, 300, 400 }, first = 20f, step = -2.5f, now = "READY IN {0:0.#}s", more = "-2.5s" } } },
        new AbilityInfo { ability = Ability.CrateThrow, name = "CRATE THROW", icon = "crate_throw", colour = new Color(0.25f, 0.62f, 0.95f),
            about = "A crate hits Tuf? No damage: tap to throw it back.",
            upgrades = new[] {
                new Upgrade { track = Track.Stronger, prices = new[] { 300, 600 }, first = 2f, step = 1f, now = "DAMAGE {0:0}", more = "+1" },
                new Upgrade { track = Track.Faster, prices = new[] { 100, 200, 300, 400 }, first = 10f, step = -1.5f, now = "READY IN {0:0.#}s", more = "-1.5s" } } },
    };

    private static Upgrade[] Escape()
    {
        return new[]
        {
            new Upgrade { track = Track.Longer, prices = new[] { 100, 200, 300, 400 }, first = 4f, step = 1f, now = "LASTS {0:0}s", more = "+1s" },
            new Upgrade { track = Track.Stronger, prices = new[] { 300, 600 }, first = 1f, step = 1f, now = "ESCAPES {0:0}x", more = "+1" },
            new Upgrade { track = Track.Faster, prices = new[] { 100, 200, 300, 400 }, first = 20f, step = -2.5f, now = "READY IN {0:0.#}s", more = "-2.5s" },
        };
    }

    public static Info Find(Kind k) { return All.Find(i => i.kind == k); }
    public static AbilityInfo Find(Ability a) { return Abilities.Find(i => i.ability == a); }

    // ------------------------------------------------------------------ which seal

    private const string ChosenKey = "sealy.seal", OwnedKey = "sealy.seal.owned.", SeenKey = "sealy.seal.seen.";

    /// <summary>Self-test only: plays as this seal whatever is saved.</summary>
    public static Kind? TestPick;

    /// <summary>The seal in play: the one a lesson lends (levels 1-4), else the chosen one.</summary>
    public static Kind Current { get { return TestPick ?? Lesson.Seal ?? Chosen; } }

    /// <summary>The seal the player chose. Falls back to Sealy if the saved one is not open.</summary>
    public static Kind Chosen
    {
        get
        {
            if (TestPick.HasValue) return TestPick.Value;
            var saved = (Kind)PlayerPrefs.GetInt(ChosenKey, 0);
            return Find(saved) != null && IsUnlocked(saved) ? saved : Kind.Sealy;
        }
    }

    public static bool Is(Kind k) { return Current == k; }

    /// <summary>True when the seal in play has this ability.</summary>
    public static bool Has(Ability a) { return System.Array.IndexOf(Find(Current).abilities, a) >= 0; }
    /// <summary>Abilities with a button. The others start by themselves: a tap in the air, a crate that hits.</summary>
    public static bool HasButton(Ability a) { return a != Ability.AirLeap && a != Ability.CrateThrow; }

    public static void Choose(Kind k)
    {
        if (!IsUnlocked(k)) return;
        PlayerPrefs.SetInt(ChosenKey, (int)k);
        PlayerPrefs.Save();
    }

    public static bool Bought(Kind k) { return PlayerPrefs.GetInt(OwnedKey + k, 0) == 1; }

    /// <summary>Open by playing or by buying (developer mode does not count here).</summary>
    public static bool Earned(Kind k)
    {
        var info = Find(k);
        return info.freeAfterLevel == 0 || Bought(k) || LevelProgress.HighestUnlocked > info.freeAfterLevel;
    }

    public static bool IsUnlocked(Kind k) { return DevMode.On || Earned(k); }

    /// <summary>The seal was bought.</summary>
    public static void Give(Kind k)
    {
        PlayerPrefs.SetInt(OwnedKey + k, 1);
        PlayerPrefs.Save();
    }

    /// <summary>A seal that was just earned and never shown on the choosing screen, or null.</summary>
    public static Info NewlyEarned()
    {
        return All.Find(i => i.freeAfterLevel > 0 && Earned(i.kind) && PlayerPrefs.GetInt(SeenKey + i.kind, 0) == 0);
    }

    public static void MarkSeen()
    {
        foreach (var i in All) if (i.freeAfterLevel > 0 && Earned(i.kind)) PlayerPrefs.SetInt(SeenKey + i.kind, 1);
    }

    public static Sprite Picture(Kind k) { return Resources.Load<Sprite>("Seals/" + Find(k).picture); }
    public static Sprite Icon(Ability a) { return Resources.Load<Sprite>("Seals/" + Find(a).icon); }

    // ------------------------------------------------------------------ what each seal does without pressing anything

    /// <summary>Leap speed out of the water, times this (1.1 = about a fifth higher).</summary>
    public static float LeapBoost { get { return (Is(Kind.Secelia) ? 1.1f : 1f) * CosmeticSets.Leap; } }
    /// <summary>Real seconds to choose a target in slow motion.</summary>
    public static float AimSeconds { get { return Is(Kind.Sealy) ? 2.2f : 1.6f; } }
    /// <summary>Tuf: every hit hurts less, swimming is slower and everything costs more energy.</summary>
    public static float DamageTaken { get { return Is(Kind.Tuf) ? 0.7f : 1f; } }
    public static float SwimSpeed { get { return (Is(Kind.Tuf) ? 0.85f : 1f) * CosmeticSets.SwimSpeed; } }
    public static float EnergyUse { get { return (Is(Kind.Tuf) ? 1.5f : 1f) * CosmeticSets.EnergyUse; } }

    // ------------------------------------------------------------------ ability upgrades (coins)

    private static readonly Dictionary<int, int> levels = new Dictionary<int, int>();   // read once: asked for every frame

    private static string LevelKey(Ability a, Track t) { return "sealy.ability." + a + "." + t; }

    public static Upgrade FindUpgrade(Ability a, Track t) { return System.Array.Find(Find(a).upgrades, u => u.track == t); }

    public static int Level(Ability a, Track t)
    {
        int id = (int)a * 10 + (int)t, level;
        if (!levels.TryGetValue(id, out level)) levels[id] = level = Mathf.Max(0, PlayerPrefs.GetInt(LevelKey(a, t), 0));
        var u = FindUpgrade(a, t);
        return u == null ? 0 : Mathf.Min(level, u.prices.Length);
    }

    public static void SetLevel(Ability a, Track t, int level)
    {
        levels[(int)a * 10 + (int)t] = Mathf.Max(0, level);
        PlayerPrefs.SetInt(LevelKey(a, t), Mathf.Max(0, level));
        PlayerPrefs.Save();
    }

    public static float Value(Ability a, Track t)
    {
        var u = FindUpgrade(a, t);
        return u == null ? 0f : u.first + u.step * Level(a, t);
    }

    /// <summary>Seconds until the ability is ready again, with the bonus of a worn set.</summary>
    public static float Recharge(Ability a) { return Value(a, Track.Faster) * CosmeticSets.RechargeTime; }

    /// <summary>Coins for the next upgrade, 0 when everything is bought.</summary>
    public static int Price(Ability a, Track t)
    {
        var u = FindUpgrade(a, t);
        int level = Level(a, t);
        return u == null || level >= u.prices.Length ? 0 : u.prices[level];
    }

    public static bool Buy(Ability a, Track t)
    {
        int price = Price(a, t);
        if (price <= 0 || !PlayerSave.TrySpend(price)) return false;
        SetLevel(a, t, Level(a, t) + 1);
        return true;
    }

    // ------------------------------------------------------------------ first-use guide

    /// <summary>True once the player has really used this ability in a level: the guide for it stops.</summary>
    public static bool Learned(Ability a) { return PlayerPrefs.GetInt("sealy.ability.done." + a, 0) == 1; }

    public static void SetLearned(Ability a, bool done)
    {
        if (Learned(a) == done) return;
        PlayerPrefs.SetInt("sealy.ability.done." + a, done ? 1 : 0);
        PlayerPrefs.Save();
    }
}
