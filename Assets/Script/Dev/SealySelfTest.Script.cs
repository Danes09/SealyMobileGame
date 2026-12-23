using System.Collections;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// The steps the self-test plays. Rewritten for each check. Waits are in real seconds.
public partial class SealySelfTest
{
    IEnumerator Script()
    {
        yield return 3.0;
        Cosmetics.Equip(Cosmetics.Find("sealy_santa"));
        foreach (int lv in new int[0])
        {
            SceneManager.LoadScene(LevelProgress.SceneNameFor(lv)); yield return 2.5;
            Calm();
            int hats = FindObjectsByType<SpriteRenderer>(FindObjectsSortMode.None).Count(r => r.name == "ChristmasHat" && r.isVisible);
            Check(hats > 0, "level " + lv + ": Santa hat visible (" + hats + ")");
            var pm = FindFirstObjectByType<PlayerMovement>();
            var c = Camera.main;
            if (pm != null && c != null) { c.orthographicSize = 2.2f; c.transform.position = new Vector3(pm.transform.position.x, pm.transform.position.y + 0.3f, c.transform.position.z); }
            yield return 0.2;
            Shot("hat_L" + lv);
        }
        SurvivalMode.Play(); yield return 3.0;
        Check(SceneManager.GetActiveScene().name == SurvivalMode.SceneName, "survival loads");
        int pen = All<EnemyManagerScript>().Length;
        Check(pen > 0, "survival has penguins (" + pen + ")");
        Shot("survival_start");
        if (PlayerManagerScript.Instance != null) { PlayerManagerScript.Instance.isInvulnerable = true; PlayerManagerScript.Instance.playerHealth = 9999; }
        Time.timeScale = 4f; yield return 16.0; Time.timeScale = 1f;
        var hud = GameObject.Find("SurvivalHUD");
        string w = hud != null ? hud.GetComponentsInChildren<TMPro.TextMeshProUGUI>()[0].text : "";
        Check(w.StartsWith("WAVE 3"), "wave 3 after 60 s (" + w + ")");
        int alive = All<EnemyManagerScript>().Count(e => e.enemyHealth > 0f);
        Check(alive >= pen, "penguins keep coming back (" + alive + " alive, started with " + pen + ")");
        Check(PlayerManagerScript.Instance.playerTotalPoints > 0, "points scored (" + PlayerManagerScript.Instance.playerTotalPoints + ")");
        Shot("survival_wave3");
    }
}
