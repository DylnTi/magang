using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public class PauseMenuController : MonoBehaviour
{
    [Header("Pause Menu")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private string menuSceneName = "MainMenu";
    [SerializeField] private bool pauseOnEscape = true;

    public bool IsPaused { get; private set; }

    private void Start()
    {
        if (pausePanel != null)
            pausePanel.SetActive(false);

        Time.timeScale = 1f;
    }

    private void Update()
    {
        bool compostIsOpen = CompostBin.Instance != null && CompostBin.Instance.IsOpen;
        if (pauseOnEscape && !compostIsOpen && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
            TogglePause();
    }

    public void Pause()
    {
        IsPaused = true;
        Time.timeScale = 0f;
        if (pausePanel != null)
            pausePanel.SetActive(true);
    }

    public void Resume()
    {
        IsPaused = false;
        Time.timeScale = 1f;
        if (pausePanel != null)
            pausePanel.SetActive(false);
    }

    public void TogglePause()
    {
        if (IsPaused)
            Resume();
        else
            Pause();
    }

    public void BackToMenu()
    {
        if (!GameSaveSystem.SaveGame())
            Debug.LogWarning("[PauseMenu] Save belum dilakukan sebelum kembali ke menu.", this);
        Time.timeScale = 1f;
        IsPaused = false;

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
        GameSaveSystem.StartNewGame();
        ReloadCurrentScene();
    }

    private void ReloadCurrentScene()
    {
        Time.timeScale = 1f;
        IsPaused = false;
        SceneManager.LoadScene(SceneManager.GetActiveScene().name);
    }

    private void OnDestroy()
    {
        Time.timeScale = 1f;
    }
}