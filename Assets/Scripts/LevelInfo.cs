/// <summary>
/// The name of each level, shown on the banner when the level starts and on the world map.
/// Add a line here when a new level scene (GameLevel_C01_LNN) is added.
/// Levels are grouped by place (see LevelAreas): the pond 1-4, outside the house 5-7, the aquarium 8-13, Antarctica 14-16.
/// </summary>
public static class LevelInfo
{
    private static readonly string[] Titles =
    {
        "",                    // no level 0
        "FIRST LEAP",          // 1  pond, lesson: swim and leap (what is in levels 1-4 is in Levels/Lesson.cs)
        "TAKE AIM",            // 2  pond, lesson: slow-motion aim at stars only the ball can reach
        "POWER UP",            // 3  pond, lesson: multi-ball and shield against falling crates
        "SECELIA'S TRICKS",    // 4  pond, lesson: air leap and quick escapes with a lent Secelia
        "CRATE STORM",         // 5  outside the house
        "POP THE BALLOONS",    // 6  outside the house: free Secelia from the balloon cage
        "BALLOON CHASE",       // 7  outside the house
        "FIRST PENGUIN",       // 8  aquarium: one penguin, then two
        "PENGUIN PAIR",        // 9  aquarium: two penguins, then two with armour
        "FEED TUF",            // 10 aquarium: hit penguins for food, feed Tuf
        "PENGUIN SQUAD",       // 11 aquarium: four penguins, then two tough ones
        "HUNGRY TUF",          // 12 aquarium
        "SPEAR CAPTAIN",       // 13 aquarium boss
        "POLAR BEAR",          // 14 Antarctica boss
        "CAPTAIN'S REVENGE",   // 15 Antarctica boss
        "POLAR KING",          // 16 Antarctica's last level
        // Levels 17-27 have one new idea each: what is in them is written in Levels/LevelPlans.cs.
        "STRONG CURRENT",      // 17 wild sea
        "WINDY DAY",           // 18 wild sea
        "THE STORM",           // 19 wild sea
        "THIN ICE",            // 20 wild sea
        "THICK ICE",           // 21 wild sea
        "PINBALL",             // 22 wild sea
        "GLASS BUMPERS",       // 23 wild sea
        "GUARD THE BABY",      // 24 wild sea
        "PENGUIN BOAT",        // 25 wild sea
        "FIRE RAFT",           // 26 wild sea
        "RISING TIDE",         // 27 wild sea
        // Levels 28-50 are copies of levels 1-16 (base level in brackets), made harder by LevelRecipes.
        "TIN PENGUINS",        // 28 toy town (9)
        "TUF'S TOY PARTY",     // 29 toy town (10)
        "TOY SOLDIERS",        // 30 toy town (11)
        "HUNGRY AGAIN",        // 31 toy town (12)
        "BIG BEAR PARADE",     // 32 toy town boss (14)
        "DEEP CRATES",         // 33 deep sea (4)
        "BUBBLE CAGE",         // 34 deep sea (6)
        "DEEP PATROL",         // 35 deep sea (8)
        "JELLY BALLOONS",      // 36 deep sea (7)
        "DEEP FEAST",          // 37 deep sea (10)
        "ANGLER SQUAD",        // 38 deep sea (11)
        "STARVING TUF",        // 39 deep sea (12)
        "MINE FIELD",          // 40 deep sea (5)
        "SUNKEN CAPTAIN",      // 41 deep sea boss (15)
        "SNOW PATROL",         // 42 north pole (9)
        "ICE BALLOONS",        // 43 north pole (6)
        "BLIZZARD CHASE",      // 44 north pole (7)
        "FROST SQUAD",         // 45 north pole (11)
        "FROZEN FEAST",        // 46 north pole (12)
        "ICE CAPTAIN",         // 47 north pole boss (13)
        "GREAT BEAR",          // 48 north pole boss (14)
        "CAPTAIN'S LAST STAND",// 49 north pole boss (15)
        "KING OF THE POLE",    // 50 final boss (16)
    };

    /// <summary>Boss levels get a BOSS tag on the map.</summary>
    public static bool IsBoss(int level)
    {
        return (level >= 13 && level <= 16) || level == 32 || level == 41 || level >= 47;
    }

    public static int Count { get { return Titles.Length - 1; } }

    public static string TitleOf(int level)
    {
        return level > 0 && level < Titles.Length ? Titles[level] : "";
    }
}
