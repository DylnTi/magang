using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class DisplaySettingsController : MonoBehaviour
{
    private const string ResolutionWidthKey = "Display_ResolutionWidth";
    private const string ResolutionHeightKey = "Display_ResolutionHeight";
    private static readonly int[,] ResolutionPresets =
    {
        { 1280, 720 },
        { 1366, 768 },
        { 1600, 900 },
        { 1920, 1080 },
        { 2560, 1440 }
    };

    [SerializeField] private TMP_Dropdown resolutionDropdown;
    [SerializeField] private GameObject applyCloseTarget;
    [SerializeField] private GameObject closeTarget;

    private readonly List<Resolution> availableResolutions = new List<Resolution>();

    private void Start()
    {
        PopulateResolutions();
        BindButtons();
    }

    private void PopulateResolutions()
    {
        if (resolutionDropdown == null)
        {
            Debug.LogError("[DisplaySettings] Resolution Dropdown belum dihubungkan.", this);
            return;
        }

        availableResolutions.Clear();
        Resolution[] supportedResolutions = Screen.resolutions;
        for (int i = 0; i < ResolutionPresets.GetLength(0); i++)
        {
            int width = ResolutionPresets[i, 0];
            int height = ResolutionPresets[i, 1];
            if (IsSupportedResolution(supportedResolutions, width, height))
                AddResolutionIfMissing(width, height);
        }

        AddResolutionIfMissing(Screen.width, Screen.height);
        availableResolutions.Sort((left, right) =>
        {
            int widthComparison = left.width.CompareTo(right.width);
            return widthComparison != 0 ? widthComparison : left.height.CompareTo(right.height);
        });

        List<string> options = new List<string>(availableResolutions.Count);
        int currentIndex = 0;
        bool hasSavedResolution =
            PlayerPrefs.HasKey(ResolutionWidthKey) && PlayerPrefs.HasKey(ResolutionHeightKey);
        int savedWidth = PlayerPrefs.GetInt(ResolutionWidthKey, Screen.width);
        int savedHeight = PlayerPrefs.GetInt(ResolutionHeightKey, Screen.height);
        for (int i = 0; i < availableResolutions.Count; i++)
        {
            Resolution resolution = availableResolutions[i];
            options.Add($"{resolution.width}x{resolution.height}");
            if (hasSavedResolution
                && resolution.width == savedWidth
                && resolution.height == savedHeight)
                currentIndex = i;
            else if (!hasSavedResolution
                && resolution.width == Screen.width
                && resolution.height == Screen.height)
                currentIndex = i;
        }

        resolutionDropdown.ClearOptions();
        resolutionDropdown.AddOptions(options);
        if (options.Count > 0)
            resolutionDropdown.SetValueWithoutNotify(currentIndex);
    }

    private static bool IsSupportedResolution(Resolution[] supportedResolutions, int width, int height)
    {
        foreach (Resolution resolution in supportedResolutions)
        {
            if (resolution.width == width && resolution.height == height)
                return true;
        }

        return false;
    }

    private bool ContainsResolution(Resolution candidate)
    {
        foreach (Resolution resolution in availableResolutions)
        {
            if (resolution.width == candidate.width && resolution.height == candidate.height)
                return true;
        }

        return false;
    }

    private void AddResolutionIfMissing(int width, int height)
    {
        if (width <= 0 || height <= 0 || ContainsResolution(width, height))
            return;

        availableResolutions.Add(new Resolution { width = width, height = height });
    }

    private bool ContainsResolution(int width, int height)
    {
        foreach (Resolution resolution in availableResolutions)
        {
            if (resolution.width == width && resolution.height == height)
                return true;
        }

        return false;
    }

    private void BindButtons()
    {
        Button[] buttons = Resources.FindObjectsOfTypeAll<Button>();
        foreach (Button button in buttons)
        {
            if (button.gameObject.scene != gameObject.scene)
                continue;

            if (string.Equals(button.name, "Apply", System.StringComparison.OrdinalIgnoreCase))
            {
                button.onClick.RemoveListener(ApplySelectedResolution);
                button.onClick.AddListener(ApplySelectedResolution);
            }
            else if (string.Equals(button.name, "Back", System.StringComparison.OrdinalIgnoreCase))
            {
                button.onClick.RemoveListener(Close);
                button.onClick.AddListener(Close);
            }
            else if (string.Equals(button.name, "Close", System.StringComparison.OrdinalIgnoreCase))
            {
                button.onClick.RemoveListener(Close);
                button.onClick.AddListener(Close);
            }
        }
    }

    private static void ApplySavedResolution()
    {
        if (!PlayerPrefs.HasKey(ResolutionWidthKey) || !PlayerPrefs.HasKey(ResolutionHeightKey))
            return;

        int width = PlayerPrefs.GetInt(ResolutionWidthKey);
        int height = PlayerPrefs.GetInt(ResolutionHeightKey);
        if (width <= 0 || height <= 0)
        {
            Debug.LogWarning(
                $"[DisplaySettings] Resolusi tersimpan {width}x{height} tidak valid.");
            return;
        }

        Resolution[] supportedResolutions = Screen.resolutions;
        bool isSupported = width == Screen.width && height == Screen.height;
        foreach (Resolution resolution in supportedResolutions)
        {
            if (resolution.width == width && resolution.height == height)
            {
                isSupported = true;
                break;
            }
        }

        if (!isSupported)
        {
            Debug.LogWarning(
                $"[DisplaySettings] Resolusi tersimpan {width}x{height} tidak didukung perangkat ini.");
            return;
        }

        Screen.SetResolution(width, height, Screen.fullScreen);
    }

    public void ApplySelectedResolution()
    {
        Transform panel = FindPanel(
            resolutionDropdown != null ? resolutionDropdown.transform : transform,
            "Display Setting");
        if (panel == null)
        {
            Debug.LogError("[DisplaySettings] Panel Display Setting tidak ditemukan.", this);
            return;
        }

        if (!panel.gameObject.activeInHierarchy)
            return;

        if (resolutionDropdown == null || availableResolutions.Count == 0)
        {
            Debug.LogError("[DisplaySettings] Resolusi belum siap atau Dropdown belum dihubungkan.", this);
            return;
        }

        int selectedIndex = resolutionDropdown.value;
        if (selectedIndex < 0 || selectedIndex >= availableResolutions.Count)
        {
            Debug.LogError("[DisplaySettings] Pilihan resolusi tidak valid.", this);
            return;
        }

        Resolution selectedResolution = availableResolutions[selectedIndex];
        Screen.SetResolution(selectedResolution.width, selectedResolution.height, Screen.fullScreen);
        PlayerPrefs.SetInt(ResolutionWidthKey, selectedResolution.width);
        PlayerPrefs.SetInt(ResolutionHeightKey, selectedResolution.height);
        PlayerPrefs.Save();
        CloseTarget(applyCloseTarget, "Apply");
    }

    private static Transform FindPanel(Transform child, string panelName)
    {
        for (Transform current = child; current != null; current = current.parent)
        {
            if (string.Equals(current.name.Trim(), panelName, System.StringComparison.OrdinalIgnoreCase))
                return current;
        }

        return null;
    }

    public void Close()
    {
        CloseTarget(closeTarget, "Close");
    }

    public void Back()
    {
        Close();
    }

    private void CloseTarget(GameObject target, string actionName)
    {
        if (target == null)
        {
            Debug.LogWarning($"[DisplaySettings] GameObject target untuk {actionName} belum diisi.", this);
            return;
        }

        target.SetActive(false);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterResolutionPersistence()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        ApplySavedResolution();
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        ApplySavedResolution();
    }
}
