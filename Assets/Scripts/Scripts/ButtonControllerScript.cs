using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class ButtonControllerScript : MonoBehaviour
{
    public GameObject button;
    public int pointsToActvivateButton;
    public bool isActivated = false;

    public List<GameObject> objectsToDisable = new List<GameObject>();
    
    void LateUpdate()
    {
        if (!isActivated)
            CheckControlStatus();
    }

    private float nextCheck;

    // The green finish button only shows once the floor is cleared: enough points AND no enemy
    // (boss, captain or penguin) still standing. It used to show behind a living boss.
    private static bool EnemiesLeft()
    {
        // Only the enemies on this floor (on screen) count: a penguin left behind on a lower floor
        // must not block the finish.
        var cam = Camera.main;
        foreach (var e in FindObjectsByType<EnemyManagerScript>(FindObjectsSortMode.None))
        {
            if (e.enemyHealth <= 0f || !e.gameObject.activeInHierarchy) continue;
            if (cam == null) return true;
            // Measured in the level, not on the screen: a tall phone shows a bit of the floor below.
            Vector2 d = e.transform.position - cam.transform.position;
            if (Mathf.Abs(d.x) < 3.4f && d.y > -CameraFit.NormalSize * 1.1f && d.y < CameraFit.NormalSize * 1.25f) return true;
        }
        return false;
    }

    void CheckControlStatus()
    {
        if (GameManagerScript.Instance == null || GameManagerScript.Instance.playerGameEndPoints < pointsToActvivateButton) return;
        if (Time.unscaledTime < nextCheck) return;
        nextCheck = Time.unscaledTime + 0.25f;
        if (!EnemiesLeft())
        {
            if (objectsToDisable.Count > 0)
            {
                foreach (GameObject i in objectsToDisable)
                    i.SetActive(false);
            }

            isActivated = true;
            button.SetActive(true);
            Juice.Ring(button.transform.position, 1.2f, 0.4f, new Color(0.5f, 1f, 0.5f));
            GameAudio.Play("coin", 1f, 0f);
        }
    }
}
