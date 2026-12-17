using UnityEditor;
using UnityEngine;

/// <summary>Editor shortcuts for testing saved progress, coins and upgrades.</summary>
public static class LevelProgressMenu
{
    [MenuItem("Sealy Bounce/Level Progress/Reset (only level 1 unlocked)")]
    private static void ResetProgress()
    {
        LevelProgress.ResetProgress();
        Debug.Log("Level progress reset. Highest unlocked level: " + LevelProgress.HighestUnlocked);
    }

    [MenuItem("Sealy Bounce/Level Progress/Unlock all levels")]
    private static void UnlockAll()
    {
        LevelProgress.SetHighestUnlocked(99);
        Debug.Log("All levels unlocked.");
    }

    [MenuItem("Sealy Bounce/Shop/Add 500 coins")]
    private static void AddCoins()
    {
        PlayerSave.AddCoins(500);
        Debug.Log("Coins: " + PlayerSave.Coins);
    }

    [MenuItem("Sealy Bounce/Shop/Reset coins and upgrades")]
    private static void ResetShop()
    {
        PlayerSave.ResetAll();
        Debug.Log("Coins and upgrades reset.");
    }
}
