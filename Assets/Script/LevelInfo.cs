/// <summary>
/// The name of each level, shown on the banner when the level starts.
/// Add a line here when a new level scene (GameLevel_C01_LNN) is added.
/// Levels 1-8 ramp from easy to the first bosses; 9-13 are the harder "dusk" set.
/// </summary>
public static class LevelInfo
{
    private static readonly string[] Titles =
    {
        "",                    // no level 0
        "CRATE BREAKER",       // 1  hit falling crates
        "FIRST PENGUIN",       // 2  one penguin, then two
        "PENGUIN PAIR",        // 3  two penguins, then two with armour
        "FEED TUF",            // 4  hit penguins for food, feed Tuf
        "POP THE BALLOONS",    // 5  free Secelia from the balloon cage
        "PENGUIN SQUAD",       // 6  four penguins, then two tough ones
        "SPEAR CAPTAIN",       // 7  first boss
        "POLAR BEAR",          // 8  big boss
        "CRATE STORM",         // 9
        "HUNGRY TUF",          // 10
        "BALLOON CHASE",       // 11
        "CAPTAIN'S REVENGE",   // 12
        "POLAR KING",          // 13 last level
    };

    /// <summary>Boss levels get a BOSS tag on their level button.</summary>
    public static bool IsBoss(int level)
    {
        return level == 7 || level == 8 || level == 12 || level == 13;
    }

    public static int Count { get { return Titles.Length - 1; } }

    public static string TitleOf(int level)
    {
        return level > 0 && level < Titles.Length ? Titles[level] : "";
    }
}
