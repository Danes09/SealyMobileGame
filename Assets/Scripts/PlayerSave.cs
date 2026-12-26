using UnityEngine;

/// <summary>
/// Saved coins and shop upgrades. Kept between sessions with PlayerPrefs.
/// </summary>
public static class PlayerSave
{
    private const string CoinsKey = "sealy.coins";
    private const string HealthUpgradeKey = "sealy.healthUpgrade";
    private const string AimUpgradeKey = "sealy.aimUpgrade";
    private static int aimUpgrade = -1;   // read once: slow aim asks for it every frame

    public static int Coins
    {
        get { return Mathf.Max(0, PlayerPrefs.GetInt(CoinsKey, 0)); }
    }

    /// <summary>Extra max health bought in the shop. Added to Sealy's health at the start of every level.</summary>
    public static int HealthUpgrade
    {
        get { return Mathf.Max(0, PlayerPrefs.GetInt(HealthUpgradeKey, 0)); }
    }

    /// <summary>How many times the slow-motion aim range was upgraded in the shop.</summary>
    public static int AimUpgrade
    {
        get
        {
            if (aimUpgrade < 0) aimUpgrade = Mathf.Max(0, PlayerPrefs.GetInt(AimUpgradeKey, 0));
            return aimUpgrade;
        }
    }

    public static void SetAimUpgrade(int value)
    {
        aimUpgrade = Mathf.Max(0, value);
        PlayerPrefs.SetInt(AimUpgradeKey, aimUpgrade);
        PlayerPrefs.Save();
    }

    public static void AddCoins(int amount)
    {
        if (amount <= 0) return;
        PlayerPrefs.SetInt(CoinsKey, Coins + amount);
        PlayerPrefs.Save();
    }

    /// <summary>Takes the coins and returns true, or changes nothing and returns false if there are not enough.</summary>
    public static bool TrySpend(int amount)
    {
        if (amount < 0 || Coins < amount) return false;
        PlayerPrefs.SetInt(CoinsKey, Coins - amount);
        PlayerPrefs.Save();
        return true;
    }

    public static void SetHealthUpgrade(int value)
    {
        PlayerPrefs.SetInt(HealthUpgradeKey, Mathf.Max(0, value));
        PlayerPrefs.Save();
    }

    public static void ResetAll()
    {
        PlayerPrefs.DeleteKey(CoinsKey);
        PlayerPrefs.DeleteKey(HealthUpgradeKey);
        PlayerPrefs.DeleteKey(AimUpgradeKey);
        aimUpgrade = 0;
        PlayerPrefs.Save();
    }
}
