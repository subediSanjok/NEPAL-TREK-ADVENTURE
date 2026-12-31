using UnityEngine;
using UnityEngine.SceneManagement;

namespace NepalTrek.Core
{
    /// <summary>
    /// Centralized scene navigation helper for Stage 1 and future additive region streaming.
    /// </summary>
    public static class SceneLoader
    {
        public const string MainMenuScene = "MainMenu";
        public const string Stage1ValleyScene = "Stage1_HimalayanValley";

        public static void LoadMainMenu()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(MainMenuScene, LoadSceneMode.Single);
        }

        public static void LoadStage1Valley()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(Stage1ValleyScene, LoadSceneMode.Single);
        }

        public static void QuitApplication()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
