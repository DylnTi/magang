using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "My Farm";

    public void PlayGame()
    {
        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogError("[MainMenu] Gameplay Scene Name belum diisi.", this);
            return;
        }

        GameSaveSystem.LoadIfPresent();
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }

    public void LoadGame()
    {
        PlayGame();
    }

    public void StartNewGame()
    {
        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogError("[MainMenu] Gameplay Scene Name belum diisi.", this);
            return;
        }

        GameSaveSystem.StartNewGame();
        Time.timeScale = 1f;
        SceneManager.LoadScene(gameplaySceneName);
    }
}