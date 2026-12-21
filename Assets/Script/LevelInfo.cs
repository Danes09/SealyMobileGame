/// <summary>
/// The name of each level, shown on the banner when the level starts.
/// Add a line here when a new level scene (GameLevel_C01_LNN) is added.
/// Levels 1-3 teach swimming and leaping with stars, 4-11 ramp up to the first bosses, 12-16 are the harder "dusk" set.
/// </summary>
public static class LevelInfo
{
    private static readonly string[] Titles =
    {
        "",                    // no level 0
        "FIRST LEAP",          // 1  touch stars: swim, then leap
        "STAR TRAIL",          // 2  a zig-zag of stars under and over the water
        "MOVING STARS",        // 3  stars that slide side to side
        "CRATE BREAKER",       // 4  hit falling crates
        "FIRST PENGUIN",       // 5  one penguin, then two
        "PENGUIN PAIR",        // 6  two penguins, then two with armour
        "FEED TUF",            // 7  hit penguins for food, feed Tuf
        "POP THE BALLOONS",    // 8  free Secelia from the balloon cage
        "PENGUIN SQUAD",       // 9  four penguins, then two tough ones
        "SPEAR CAPTAIN",       // 10 first boss
        "POLAR BEAR",          // 11 big boss
        "CRATE STORM",         // 12
        "HUNGRY TUF",          // 13
        "BALLOON CHASE",       // 14
        "CAPTAIN'S REVENGE",   // 15
        "POLAR KING",          // 16 last level
    };

    /// <summary>Boss levels get a BOSS tag on their level button.</summary>
    public static bool IsBoss(int level)
    {
        return level == 10 || level == 11 || level == 15 || level == 16;
    }

    public static int Count { get { return Titles.Length - 1; } }

    public static string TitleOf(int level)
    {
        return level > 0 && level < Titles.Length ? Titles[level] : "";
    }
}
