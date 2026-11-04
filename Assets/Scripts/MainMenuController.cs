using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenuController : MonoBehaviour
{
    [SerializeField] private string gameplaySceneName = "My Farm";
    [SerializeField] private string introSceneName = "IntroDialog";
    [SerializeField] private string mainMenuSceneName = "MainMenu";
    [SerializeField] private Button continueButton;

    private void Awake()
    {
        if (SceneManager.GetActiveScene().name != mainMenuSceneName)
            return;

        if (continueButton == null)
            continueButton = FindContinueButton();

        if (continueButton == null)
            return;

        continueButton.interactable = GameSaveSystem.HasSaveFile();
    }

    public void PlayGame()
    {
        LoadGame();
    }

    public void LoadGame()
    {
        if (string.IsNullOrWhiteSpace(gameplaySceneName))
        {
            Debug.LogError("[MainMenu] Gameplay Scene Name belum diisi.", this);
            return;
        }

        if (!GameSaveSystem.LoadSavedGame())
        {
            Debug.LogWarning("[MainMenu] Belum ada save untuk dilanjutkan. Pilih Permainan Baru.", this);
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

        if (!GameSaveSystem.StartNewGame())
            return;

        Time.timeScale = 1f;
        SceneManager.LoadScene(introSceneName);
    }

    private Button FindContinueButton()
    {
        Button[] buttons = Resources.FindObjectsOfTypeAll<Button>();
        foreach (Button button in buttons)
        {
            if (button.gameObject.scene != gameObject.scene)
                continue;

            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            {
                if (button.onClick.GetPersistentTarget(i) == this
                    && (button.onClick.GetPersistentMethodName(i) == nameof(LoadGame)
                        || button.onClick.GetPersistentMethodName(i) == nameof(PlayGame)))
                    return button;
            }
        }

        return null;
    }
}