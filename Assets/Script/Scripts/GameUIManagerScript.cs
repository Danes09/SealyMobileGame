using TMPro;
using UnityEngine;

public class GameUIManagerScript : MonoBehaviour
{
    public TextMeshProUGUI playerHealthUI;
    public TextMeshProUGUI playerEnergyUI;
    public TextMeshProUGUI playerHungerUI;
    public TextMeshProUGUI playerPointsUI;
    public TextMeshProUGUI playerboxleftui;
    public TextMeshProUGUI tuffoodleftui;
    public TextMeshProUGUI[] gameEndPointsUI;

    public int boxleft = 5;

    [Header("First scene")]
    public bool Firstscene;
    [Tooltip("What the goal counter counts, e.g. BOXES or STARS.")]
    public string goalWord = "BOXES";

    public GameObject pauseMenuUI;
    public GameObject gameOverPanel;
    public GameObject WinPanel;
    [Tooltip("Hidden on the win panel when there is no level after this one.")]
    public GameObject nextLevelButton;


    public static GameUIManagerScript Instance;
    void Start()
    {
        // Simple singleton
        Instance = this;
    }

    void Update()
    {
        UpdatePlayerStatsUI();
    }

    void UpdatePlayerStatsUI()
    {
        // The old text HUD is hidden once a level uses the SealyHUD prefab; skip the string work then.
        if (playerHealthUI == null || !playerHealthUI.gameObject.activeInHierarchy)
        {
            if (Firstscene && playerboxleftui != null)
            {
                playerboxleftui.text = goalWord + " LEFT: " + boxleft;
                playerboxleftui.enabled = boxleft != 0;
            }
            return;
        }

        playerHealthUI.text = "HP: \n" + (int)PlayerManagerScript.Instance.playerHealth;
        playerEnergyUI.text = "E: \n" + (int)PlayerManagerScript.Instance.playerEnergy;
        playerHungerUI.text = "HGR: \n" + (int)PlayerManagerScript.Instance.playerHunger;
        if (Firstscene == true)
        {
            playerboxleftui.text = "BOX LEFT : " + boxleft;
        }
        playerPointsUI.text = "Points: " + (int)PlayerManagerScript.Instance.playerTotalPoints;


        if (boxleft == 0)
        {
            playerboxleftui.enabled = false;
        }
    }

    public void TogglePauseMenuUI(bool toggle)
    {
        pauseMenuUI.SetActive(toggle);
    }

    public void DisplayGameEndUI()
    {
        // A level that is already won stays won.
        if (WinPanel != null && WinPanel.activeSelf) return;
        if (gameOverPanel.activeSelf) return;

        UpdateGameEndPointsUI();
        gameOverPanel.SetActive(true);
        SurvivalMode.Lost();
        Juice.LevelLost();
    }
    public void DisplayWinUI()
    {
        UpdateGameEndPointsUI();
        if (nextLevelButton != null) nextLevelButton.SetActive(LevelProgress.HasNextLevel());
        if (WinPanel != null) WinPanel.SetActive(true);
    }

    // Shows the final points and the coins they were turned into.
    void UpdateGameEndPointsUI()
    {
        int coins = GameManagerScript.Instance.BankCoins();
        foreach (TextMeshProUGUI pointsText in gameEndPointsUI)
        {
            if (pointsText != null)
                pointsText.text = "Points: " + (int)PlayerManagerScript.Instance.playerTotalPoints + "\n+" + coins + " $";
        }
    }
}
