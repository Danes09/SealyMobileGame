using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement; // Required for SceneManager

namespace RoundBoxGames.SpritetoSoftBody2DConverter
{
    public class RestartScene : MonoBehaviour
    {

        public string SceneName;
        public void RestartCurrentScene()
        {
            // Option 1: Reload by scene name (Safer/More readable)
            SceneManager.LoadScene(SceneManager.GetActiveScene().name);

            // Option 2: Reload by Build Index (Slightly faster processing)
            // SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void LoadTheScene()
        {
            // Option 1: Reload by scene name (Safer/More readable)
            SceneManager.LoadScene(SceneName);

            // Option 2: Reload by Build Index (Slightly faster processing)
            // SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }
}
