using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "My Farm";
    [SerializeField] private string introSceneName = "IntroDialog";

    public void PlayGame()
    {
        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogError("[MainMenu] Gameplay Scene Name belum diisi.", this);
            return;
        }

        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void StartNewGame()
    {
        if (string.IsNullOrWhiteSpace(introSceneName))
        {
            Debug.LogError("[MainMenu] Intro Scene Name belum diisi.", this);
            return;
        }

        AchievementManager.ResetSavedProgress();
        ElderMissionManager.ResetSavedProgress();
        Time.timeScale = 1f;
        SceneManager.LoadScene(introSceneName);
    }

    public void ExitGame()
    {
        Time.timeScale = 1f;
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}