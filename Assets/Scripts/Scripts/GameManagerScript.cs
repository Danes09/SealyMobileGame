using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum ItemDrop
{
    ITEM_BOMB = 0,
    ITEM_ENERGY = 1,
    ITEM_FOOD = 2,
    ITEM_HEAL = 3,
    ITEM_POINTS = 4,

    OBJECT_BUTTON = 101,

    TOTAL = 999
};

public class GameManagerScript : MonoBehaviour
{
    //Fill Water
    public GameObject Pipe;
    public ZoneTransitionManager zone;
    public float waterFillYOffset = 2f;
    public float waterFillTime = 0.5f;
    [SerializeField] public bool isFill = false;
    public GameObject JumpCooldown;
    public GameObject Walldectect;

    private CameraControlScript camControlScript;
    private bool gamePaused = false;

    public string gameLevelName;

    public int playerGameEndPoints = 0;
    public int gameEndCondition = 0;

    public int buttonPoints = 5;

    [HideInInspector] public bool tufRevived = false;

    public static GameManagerScript Instance;

    
    public GameObject[] tutorialBubbles; //delete the above one if we're going with multiple 

    private GameObject[] tutorialCheck;
    int exceptArrayId;

    private float timeElapsed;


    private int currentSceneIndex;

    private bool levelWon = false;
    private bool coinsBanked = false;
    private int coinsEarned = 0;


    void Start()
    {
        
        // Simple Singleton.
        Instance = this;

        // Sets the Script accordingly.
        camControlScript = this.GetComponent<CameraControlScript>();

        currentSceneIndex = SceneManager.GetActiveScene().buildIndex;
    }

    /* int exceptionObj = 2; //Position of object in the array
        for (int i = 0; i < myObjs.Length; i++)
        {
            if (i != exceptionObj) // If not the exception ID
                myObjs[i].SetActive(false);
        }
     */



    void Update()
    {
        checkIfTutorialNeeded();

        updateTimeElapsed();

        

        // Checks if the player has met the game end requirements.
        CheckGameEnd();

        //increaseGameSpeedForInfiniteLevel();
    }

    private void FixedUpdate()
    {
        if (isFill == true)
        {
            // Levels 2 to 5 have no pipe object; the water still has to fill.
            if (Pipe != null) Pipe.SetActive(true);
            StartCoroutine(FillWaterTime());
            //StartCoroutine(FillWaterInEnd());
        } 

    }

    void updateTimeElapsed()
    {
        timeElapsed += Time.deltaTime; //done to findout how much time has passed. This shall be used to for increasing game speed accordingly.. in the infinite levels
        //print("time elapsed: " + timeElapsed);

        //print("time elapsed:" + timeElapsed);

    }

    public void increaseGameSpeedForInfiniteLevel()
    {
        //timeElapsed=


/* guide for multiplier of speed? 
            if (timer > 1)
        {

            score += (1 * scoreMultiplier);
            //score += 1;
            scoreText.text = "" + score;
            timer = 0;

        }
*/

        if (currentSceneIndex % 9 == 0) //if the scene index is a multiple of 9
        {
            // for every 10 seconds, increase game speed by 0.10
            {
                print("infinite level");
                Time.timeScale += 0.10f;
            }

        }

        else
        {
            print("Not infinite level");
            Time.timeScale = 1f;
        }

    }

    /*void move()
    {
        if (transform.position.y >= 21)
        {
            moveDirection = Vector3.down;
        }
        else if (transform.position.y <= -0.01)
        {
            moveDirection = Vector3.up;
        }
        // implicit else... if it's in between, it should keep moving in the same direction it last was...

        transform.Translate(moveDirection * Time.deltaTime * speed1);
    }*/

    void FillWater()
    {
        if (zone.waterSurface.transform.position.y <= 17)
        {
            zone.waterBody.transform.Translate(Vector3.up * (waterFillYOffset / waterFillTime) * Time.deltaTime);
            zone.waterSurface.transform.Translate(Vector3.up * (waterFillYOffset / waterFillTime) * Time.deltaTime);
        }
        else if (zone.waterSurface.transform.position.y >= 17)
        {
            isFill = false;
        }
        JumpCooldown.SetActive(false);
        Walldectect.SetActive(true);
    }

    /*IEnumerator FillWaterInEnd()
    {
        yield return new WaitForSeconds(4);

        isFill = false;
    }*/

    IEnumerator FillWaterTime()
    {
        yield return new WaitForSeconds(2);
        FillWater();
    }



/*If all the tutorial bubbles are closed, open the first one*/
   public void checkIfTutorialNeeded()
    {

        if (Input.GetKey(KeyCode.T) && 
            !tutorialBubbles[0].activeInHierarchy &&
            !tutorialBubbles[1].activeInHierarchy &&
            !tutorialBubbles[2].activeInHierarchy &&
            !tutorialBubbles[3].activeInHierarchy)
        {

            openTutorial0();

        }   
        /*If even one tutorial bubble is open, close all of them when Y is pressed*/
        
        else if(Input.GetKey(KeyCode.Y) && 
            (tutorialBubbles[0].activeInHierarchy||
            tutorialBubbles[1].activeInHierarchy||
            tutorialBubbles[2].activeInHierarchy||
            tutorialBubbles[3].activeInHierarchy) )
        {
            closeAllTutorials();
        }


    }

    public void openTutorial0()
    {
        /*TEMPORARY DISABLE*/
        //Time.timeScale = 0; 

        tutorialBubbles[0].SetActive(true);
        tutorialBubbles[1].SetActive(false);
        tutorialBubbles[2].SetActive(false);
        tutorialBubbles[3].SetActive(false);
    }

    public void openTutorial1()
    {
        /*TEMPORARY DISABLE*/
        //Time.timeScale = 0; 

        tutorialBubbles[0].SetActive(false);
        tutorialBubbles[1].SetActive(true);
        tutorialBubbles[2].SetActive(false);
        tutorialBubbles[3].SetActive(false);
    }



    public void openTutorial2()
    {
        /*TEMPORARY DISABLE*/
        //Time.timeScale = 0; 
        

        tutorialBubbles[0].SetActive(false);
        tutorialBubbles[1].SetActive(false);
        tutorialBubbles[2].SetActive(true);
        tutorialBubbles[3].SetActive(false);
    }


    public void openTutorial3()
    {
        /*TEMPORARY DISABLE*/
        //Time.timeScale = 0; 

        tutorialBubbles[0].SetActive(false);
        tutorialBubbles[1].SetActive(false);
        tutorialBubbles[2].SetActive(false);
        tutorialBubbles[3].SetActive(true);

    }

    /* Use a button to close all tutorials*/
    public void closeAllTutorials()
    {
        tutorialBubbles[0].SetActive(false);
        tutorialBubbles[1].SetActive(false);
        tutorialBubbles[2].SetActive(false);
        tutorialBubbles[3].SetActive(false);

        Time.timeScale = 1;
    }












    public  void CheckGameEnd()
    {
        // A target of 0 means the level has no points win (the endless level).
        if (gameEndCondition > 0 && playerGameEndPoints >= gameEndCondition)
        {
            WinLevel();
        }
    }

    // Turns this run's points into saved coins (1 point = 1 coin) when the level ends.
    // Only the first call banks anything; later calls return the same amount.
    // After a CONTINUE only the points earned since then are added, so no coin is paid twice.
    public int BankCoins()
    {
        if (!coinsBanked)
        {
            coinsBanked = true;
            int total = Mathf.Max(coinsEarned, (int)PlayerManagerScript.Instance.playerTotalPoints);
            PlayerSave.AddCoins(total - coinsEarned);
            coinsEarned = total;
        }
        return coinsEarned;
    }

    /// <summary>One CONTINUE (for watching an ad) per try at a level.</summary>
    public bool CanContinue { get { return !continueUsed && !levelWon; } }
    /// <summary>The win coins can be doubled once (for watching an ad).</summary>
    public bool CanDoubleCoins { get { return levelWon && !coinsDoubled && coinsEarned > 0; } }
    private bool continueUsed = false;
    private bool coinsDoubled = false;

    // Reward of the game-over ad: carry on from the same spot with full health and a short shield.
    public void ContinueAfterAd()
    {
        if (!CanContinue) return;
        continueUsed = true;
        coinsBanked = false;
        PlayerManagerScript.Instance.Revive();
        SurvivalMode.Continue();
        GameUIManagerScript.Instance.gameOverPanel.SetActive(false);
        gamePaused = false;
        Time.timeScale = 1f;
        PowerUps.FreeShield();
        Juice.Text(PlayerManagerScript.Instance.transform.position + Vector3.up * 1.1f, "BACK IN!", new Color(0.45f, 1f, 0.55f), 1.2f);
        GameAudio.Play("unlock", 1f, 0f);
    }

    // Reward of the win ad: pays this level's coins a second time. Returns the new total.
    public int DoubleCoinsAfterAd()
    {
        if (!CanDoubleCoins) return coinsEarned;
        coinsDoubled = true;
        PlayerSave.AddCoins(coinsEarned);
        coinsEarned *= 2;
        return coinsEarned;
    }

    // Runs once per level: saves progress, pauses the game and shows the win panel.
    public void WinLevel()
    {
        if (levelWon) return;
        levelWon = true;

        int level = LevelProgress.CurrentLevelNumber();
        if (level > 0) LevelProgress.MarkCompleted(level);

        Time.timeScale = 0;
        GameUIManagerScript.Instance.DisplayWinUI();
        Juice.LevelWon();
    }



    public void AddGameEndPoints(int value)
    {
        // Adds points that contribute to the game end points.
        playerGameEndPoints = playerGameEndPoints + value;

        // Checks if the points hit allows the player to progress upwards in the level.
        camControlScript.CheckReqForProgression(playerGameEndPoints);
    }

    public void PauseToggle()
    {
        if (gamePaused == false)
        {
            Debug.Log("Pause Game");
            gamePaused = true;
            GameUIManagerScript.Instance.TogglePauseMenuUI(true);
            Time.timeScale = 0;
        }
        else if (gamePaused == true)
        {
            Debug.Log("Resume Game");
            gamePaused = false;
            GameUIManagerScript.Instance.TogglePauseMenuUI(false);
            Time.timeScale = 1;
        }
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene("MainMenuScene");
    }
    // Old version that loads by build index. Kept for scenes that still use it.
    public void NextLevel(int scene)
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(scene);
    }

    // Loads the level after this one, worked out from the scene name.
    public void LoadNextLevel()
    {
        // A seal was just earned: show it (and let the player pick it) before the next level.
        if (LevelProgress.HasNextLevel() && Seals.NewlyEarned() != null)
        {
            int next = LevelProgress.CurrentLevelNumber() + 1;
            SealScreen.Open(LevelProgress.NextLevelSceneName(), "LEVEL " + next + ": " + LevelInfo.TitleOf(next));
            return;
        }
        Time.timeScale = 1;
        if (LevelProgress.HasNextLevel())
            SceneManager.LoadScene(LevelProgress.NextLevelSceneName());
        else
            SceneManager.LoadScene("MainMenuScene");
    }
    public void ReplayGame()
    {
        Time.timeScale = 1;
        // Replay this very scene (levels 17-50 are copies, so the saved name could point at the original).
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
    public void RestartGame()
    {
        Time.timeScale = 1;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }
}
