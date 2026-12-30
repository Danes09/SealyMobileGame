using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Self-test, part "picks" (-sealyPart picks): choosing 3 power-ups before a level, buying more uses, once per level.
// It changes coins and progress in the saved game (and puts them back), so it runs alone.
public partial class SealySelfTest
{
    private static readonly string[] PickKeys = { "sealy.power.slot0", "sealy.power.slot1", "sealy.power.slot2" };

    private static string Picked() { return string.Join(", ", Enumerable.Range(0, PowerUps.Slots).Select(i => PowerUps.Slot(i).ToString())); }

    private static IEnumerator Press(string name)
    {
        var b = Named(name);
        if (b == null) Note("no button " + name);
        else b.onClick.Invoke();
        yield return 0.35;
    }

    private static string RowText(string kind)
    {
        var row = GameObject.Find("Power " + kind);
        return row == null ? "no row" : string.Join(" | ", row.GetComponentsInChildren<TMPro.TextMeshProUGUI>().Select(t => t.text).Where(t => t != ""));
    }

    IEnumerator PicksScript()
    {
        var keys = PickKeys.Concat(PowerUps.All.Select(i => "sealy.power.uses." + i.kind)).Concat(SealKeys).ToArray();
        var saved = keys.ToDictionary(k => k, k => PlayerPrefs.HasKey(k) ? (int?)PlayerPrefs.GetInt(k) : null);
        atEnd = () =>
        {
            foreach (var s in saved) if (s.Value.HasValue) PlayerPrefs.SetInt(s.Key, s.Value.Value); else PlayerPrefs.DeleteKey(s.Key);
            PlayerPrefs.Save();
        };
        foreach (var k in PickKeys.Concat(PowerUps.All.Select(i => "sealy.power.uses." + i.kind))) PlayerPrefs.DeleteKey(k);
        PowerUps.TestPick = null;
        Seals.TestPick = null;

        // ---------------------------------------------------------------- choose
        SceneManager.LoadScene("MainMenuScene"); yield return 2.0;
        PlayerPrefs.SetInt("sealy.coins", 1000);
        Check(Picked() == "Shield, MultiBall, Heal" && PowerUps.All.All(i => PowerUps.Uses(i.kind) == 1), "a new player starts with 3 chosen, 1 use each (" + Picked() + ")");
        SealScreen.Open(LevelProgress.SceneNameFor(9), "LEVEL 9: " + LevelInfo.TitleOf(9)); yield return 0.5;
        Check(Enumerable.Range(0, 3).All(i => Named("PowerSlot " + i) != null) && Named("PowerSlot 3") == null, "the seal screen shows 3 power-up slots");
        Shot("choose");
        yield return Press("PowerSlot 1");
        Check(ArmouryScreen.IsOpen && PowerUps.All.All(i => GameObject.Find("Card " + i.kind) != null), "a tap on a slot shows all 7");
        Shot("pick");
        yield return Press("Card Dash");
        Check(!ArmouryScreen.IsOpen && SealScreen.IsOpen && Picked() == "Shield, Dash, Heal", "a tap on DASH puts it in that slot and goes back (" + Picked() + ")");
        yield return Press("PowerSlot 0"); yield return Press("Card Dash");
        Check(Picked() == "Dash, Shield, Heal", "one that is in another slot changes places, never twice (" + Picked() + ")");

        // ---------------------------------------------------------------- more uses
        yield return Press("PowerSlot 2");
        yield return Press("AddUse Dash");
        Check(PowerUps.Uses(PowerUps.Kind.Dash) == 2 && PlayerSave.Coins == 700 && ArmouryScreen.IsOpen && Picked() == "Dash, Shield, Heal", "+1 USE costs coins and chooses nothing (1000 -> " + PlayerSave.Coins + ", uses " + PowerUps.Uses(PowerUps.Kind.Dash) + ")");
        yield return Press("AddUse Dash");
        Check(PowerUps.Uses(PowerUps.Kind.Dash) == 3 && PlayerSave.Coins == 100 && !Named("AddUse Dash").interactable, "3 uses is the most (coins " + PlayerSave.Coins + ")");
        yield return Press("AddUse Friend");
        Check(PowerUps.Uses(PowerUps.Kind.Friend) == 1 && PlayerSave.Coins == 100, "not enough coins: nothing is bought");
        Shot("pick_upgraded");
        ArmouryScreen.Close(); yield return 0.3;
        Check(SealScreen.IsOpen && Picked() == "Dash, Shield, Heal", "X goes back without a change");
        Shot("choose_changed");

        // ---------------------------------------------------------------- in the level
        yield return Press("SealPlay"); yield return 2.5;
        var hero = PlayerManagerScript.Instance; hero.isInvulnerable = true; hero.playerHealth = 9999;
        GameManagerScript.Instance.gameEndCondition = 999;
        Check(PowerUps.Taken.Count == 3 && PowerUps.UsesLeft(PowerUps.Kind.Dash) == 3 && PowerUps.UsesLeft(PowerUps.Kind.Shield) == 1 && PowerUps.UsesLeft(PowerUps.Kind.MultiBall) == 0, "the level starts with the 3 chosen and their uses");
        yield return WaitNormalTime();
        PowerMenu.Instance.Open(); yield return 0.7;
        int rows = PowerUps.All.Count(i => GameObject.Find("Power " + i.kind) != null);
        Check(rows == 3, "the list has 3 (" + rows + ")");
        Shot("list");
        PowerMenu.Instance.Close(); yield return 0.3; yield return WaitNormalTime();
        Check(PowerUps.Use(PowerUps.Kind.Shield) && PowerUps.UsesLeft(PowerUps.Kind.Shield) == 0, "SHIELD works once");
        double off = Now + 9; while (Now < off && PowerUps.IsOn(PowerUps.Kind.Shield)) yield return 0.0;
        yield return WaitNormalTime();
        Check(!PowerUps.IsOn(PowerUps.Kind.Shield) && !PowerUps.Use(PowerUps.Kind.Shield), "and not a second time in this level");
        Check(!PowerUps.Use(PowerUps.Kind.MultiBall), "one that was not chosen does not work");
        PowerMenu.Instance.Open(); yield return 0.7;
        Check(RowText("Shield").Contains("used up in this level"), "the list says so (" + RowText("Shield") + ")");
        Shot("list_used");
        PowerMenu.Instance.Close();
        GameManagerScript.Instance.ReplayGame(); yield return 2.0;
        Check(PowerUps.UsesLeft(PowerUps.Kind.Shield) == 1 && PowerUps.UsesLeft(PowerUps.Kind.Dash) == 3, "a new try gives all uses back");

        // ---------------------------------------------------------------- NEXT LEVEL
        SceneManager.LoadScene(LevelProgress.SceneNameFor(4)); yield return 1.5;
        GameManagerScript.Instance.LoadNextLevel(); yield return 0.6;
        Check(SealScreen.IsOpen && SceneManager.GetActiveScene().name == LevelProgress.SceneNameFor(4) && Named("PowerSlot 0") != null, "NEXT LEVEL lets the player choose first");
        yield return Press("SealPlay"); yield return 1.5;
        Check(SceneManager.GetActiveScene().name == LevelProgress.SceneNameFor(5) && Time.timeScale > 0.9f, "PLAY goes on to level 5");
        PlayerPrefs.SetInt("sealy.seal.owned.Secelia", 0); DevMode.On = false; LevelProgress.SetHighestUnlocked(2);
        SceneManager.LoadScene(LevelProgress.SceneNameFor(1)); yield return 1.5;
        GameManagerScript.Instance.LoadNextLevel(); yield return 1.5;
        Check(SceneManager.GetActiveScene().name == LevelProgress.SceneNameFor(2) && !SealScreen.IsOpen, "the first levels follow without a question");

        // ---------------------------------------------------------------- survival: back every 5 waves
        SceneManager.LoadScene(SurvivalMode.SceneName); yield return 2.5;
        hero = PlayerManagerScript.Instance; hero.isInvulnerable = true; hero.playerHealth = 9999;
        yield return WaitNormalTime();
        PowerUps.Use(PowerUps.Kind.Shield);
        var waves = FindFirstObjectByType<SurvivalMode>();
        for (int i = 0; i < 4; i++) { waves.SendMessage("NextWave"); yield return 0.05; }
        int four = PowerUps.UsesLeft(PowerUps.Kind.Shield);
        waves.SendMessage("NextWave"); yield return 0.5;
        Check(four == 0 && PowerUps.UsesLeft(PowerUps.Kind.Shield) == 1, "survival: used up until wave 6, then back (" + four + " -> " + PowerUps.UsesLeft(PowerUps.Kind.Shield) + ")");
        Shot("survival_back");

        // ---------------------------------------------------------------- a tall phone
        SceneManager.LoadScene("MainMenuScene"); yield return 1.5;
        SealScreen.Open(LevelProgress.SceneNameFor(9), "LEVEL 9: " + LevelInfo.TitleOf(9)); yield return 0.5;
        Shot("choose_tall", TallWidth, TallHeight);
        SealScreen.Close();
    }
}
