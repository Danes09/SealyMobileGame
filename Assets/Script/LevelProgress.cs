using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Saves which numbered levels the player has unlocked, and works out the next level from scene names.
/// Level scenes are named GameLevel_C01_L01, GameLevel_C01_L02, and so on.
/// </summary>
public static class LevelProgress
{
    private const string Key = "sealy.highestUnlockedLevel";
    private const string ScenePrefix = "GameLevel_C01_L";

    /// <summary>Highest level number the player may start. Level 1 is always unlocked.</summary>
    public static int HighestUnlocked
    {
        get { return Mathf.Max(1, PlayerPrefs.GetInt(Key, 1)); }
    }

    public static bool IsUnlocked(int level)
    {
        return DevMode.On || level <= HighestUnlocked;
    }

    public static string SceneNameFor(int level)
    {
        return ScenePrefix + level.ToString("00");
    }

    /// <summary>Returns the level number for a level scene name, or 0 if the scene is not a numbered level.</summary>
    public static int LevelNumberOf(string sceneName)
    {
        if (string.IsNullOrEmpty(sceneName) || !sceneName.StartsWith(ScenePrefix))
            return 0;

        int number;
        return int.TryParse(sceneName.Substring(ScenePrefix.Length), out number) ? number : 0;
    }

    public static int CurrentLevelNumber()
    {
        return LevelNumberOf(SceneManager.GetActiveScene().name);
    }

    /// <summary>True when the current scene is a numbered level and the level after it is in the build.</summary>
    public static bool HasNextLevel()
    {
        int current = CurrentLevelNumber();
        return current > 0 && Application.CanStreamedLevelBeLoaded(SceneNameFor(current + 1));
    }

    public static string NextLevelSceneName()
    {
        return SceneNameFor(CurrentLevelNumber() + 1);
    }

    /// <summary>Unlocks the level after the one just completed. Never lowers saved progress.</summary>
    public static void MarkCompleted(int level)
    {
        if (level + 1 > HighestUnlocked)
        {
            PlayerPrefs.SetInt(Key, level + 1);
            PlayerPrefs.Save();
        }
    }

    /// <summary>Sets saved progress directly. Used by the editor menu for testing.</summary>
    public static void SetHighestUnlocked(int level)
    {
        PlayerPrefs.SetInt(Key, Mathf.Max(1, level));
        PlayerPrefs.Save();
    }

    public static void ResetProgress()
    {
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }
}
