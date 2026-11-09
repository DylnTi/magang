using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    private static PauseMenuController inputOwner;
    private static bool isPaused;

    [Header("Pause Menu")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private string menuSceneName = "MainMenu";
    [SerializeField] private string newGameSceneName = "IntroDialog";
    [SerializeField] private bool pauseOnEscape = true;

    public bool IsPaused => isPaused;

    private void Awake()
    {
        if (inputOwner == null)
            inputOwner = this;
    }

    private void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        if (!IntroDialogueController.IsGameplayGuideActive)
            Time.timeScale = 1f;
        isPaused = false;
    }

    private void Update()
    {
        if (IntroDialogueController.IsGameplayGuideActive
            || inputOwner != this || !pauseOnEscape || ElderMissionManager.IsNotificationPausing || Keyboard.current == null
            || !Keyboard.current.escapeKey.wasPressedThisFrame)
            return;

        TogglePause();
    }

    public void Pause()
    {
        isPaused = true;
        Time.timeScale = 0f;
    }

    public void OpenPauseMenu()
    {
        if (IntroDialogueController.IsGameplayGuideActive)
            return;

        Pause();
        if (pausePanel != null)
            pausePanel.SetActive(true);
        else
            Debug.LogError("[PauseMenu] Pause Panel belum dihubungkan.", this);
    }

    public void Resume()
    {
        if (IntroDialogueController.IsGameplayGuideActive)
        {
            Time.timeScale = 0f;
            return;
        }

        isPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void TogglePause()
    {
        if (IsPaused)
        {
            if (pausePanel != null && !pausePanel.activeSelf)
                pausePanel.SetActive(true);
            else
                Resume();
        }
        else
            OpenPauseMenu();
    }

    public void QuitGame()
    {
        Time.timeScale = 1f;
        isPaused = false;
        Application.Quit();
    }

    public void BackToMenu()
    {
        if (!GameSaveSystem.SaveGame())
            Debug.LogWarning("[PauseMenu] Save belum dilakukan sebelum kembali ke menu.", this);

        Time.timeScale = 1f;
        isPaused = false;

        if (string.IsNullOrWhiteSpace(menuSceneName))
        {
            Debug.LogError("[PauseMenu] Menu Scene Name belum diisi.", this);
            return;
        }

        SceneManager.LoadScene(menuSceneName);
    }

    public void SaveGame()
    {
        if (!GameSaveSystem.SaveGame())
            Debug.LogWarning("[PauseMenu] Save belum dilakukan. Pastikan game sedang berada di scene gameplay.", this);
    }

    public void LoadGame()
    {
        if (!GameSaveSystem.LoadSavedGame())
        {
            Debug.LogWarning("[PauseMenu] Belum ada save yang dapat dimuat.", this);
            return;
        }

        ReloadCurrentScene();
    }

    public void RestartFromBeginning()
    {
        if (string.IsNullOrWhiteSpace(newGameSceneName))
        {
            Debug.LogError("[PauseMenu] Nama scene mulai baru belum diisi.", this);
            return;
        }

        if (!GameSaveSystem.StartNewGame())
            return;

        Time.timeScale = 1f;
        isPaused = false;
        SceneManager.LoadScene(newGameSceneName);
    }

    private void ReloadCurrentScene()
    {
        Time.timeScale = 1f;
        isPaused = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        if (inputOwner == this)
        {
            inputOwner = null;
            isPaused = false;
            Time.timeScale = 1f;
        }
    }
}
