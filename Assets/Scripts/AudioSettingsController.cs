using System;
using UnityEngine;
using UnityEngine.UI;

public class AudioSettingsController : MonoBehaviour
{
    [SerializeField] private BGMController audioController;
    [SerializeField] private Slider musicVolumeSlider;
    [SerializeField] private Slider sfxVolumeSlider;
    [SerializeField] private GameObject applyCloseTarget;
    [SerializeField] private GameObject closeTarget;

    private void Start()
    {
        BindVolumeSliders();
        BindButtons();
    }

    public void BindVolumeSliders()
    {
        audioController = BGMController.Instance;
        if (audioController == null)
            audioController = FindAnyObjectByType<BGMController>();

        if (audioController == null)
        {
            Debug.LogWarning("[AudioSettings] BGMController tidak ditemukan; slider volume belum terhubung.", this);
            return;
        }

        if (musicVolumeSlider == null && sfxVolumeSlider == null)
        {
            Debug.LogError("[AudioSettings] Slider Music dan Sfx belum dihubungkan.", this);
            return;
        }

        audioController.BindVolumeSliders(sfxVolumeSlider, musicVolumeSlider);
    }

    public void ApplySettings()
    {
        if (audioController == null)
        {
            Debug.LogError("[AudioSettings] BGMController belum ditemukan.", this);
            return;
        }

        GameObject panel = FindSettingsPanel();
        if (panel == null)
        {
            Debug.LogError("[AudioSettings] Panel Audio setting tidak ditemukan.", this);
            return;
        }

        if (!panel.activeInHierarchy)
            return;

        PlayerPrefs.Save();
        CloseTarget(applyCloseTarget, "Apply");
    }

    private void BindButtons()
    {
        Button[] buttons = Resources.FindObjectsOfTypeAll<Button>();
        foreach (Button button in buttons)
        {
            if (button.gameObject.scene != gameObject.scene)
                continue;

            if (string.Equals(button.name, "Apply", StringComparison.OrdinalIgnoreCase))
            {
                button.onClick.RemoveListener(ApplySettings);
                button.onClick.AddListener(ApplySettings);
            }
            else if (string.Equals(button.name, "Back", StringComparison.OrdinalIgnoreCase))
            {
                button.onClick.RemoveListener(Close);
                button.onClick.AddListener(Close);
            }
            else if (string.Equals(button.name, "Close", StringComparison.OrdinalIgnoreCase))
            {
                button.onClick.RemoveListener(Close);
                button.onClick.AddListener(Close);
            }
        }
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
            Debug.LogWarning($"[AudioSettings] GameObject target untuk {actionName} belum diisi.", this);
            return;
        }

        target.SetActive(false);
    }

    private GameObject FindSettingsPanel()
    {
        GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();
        foreach (GameObject candidate in objects)
        {
            if (candidate.scene == gameObject.scene
                && string.Equals(candidate.name.Trim(), "Audio setting", StringComparison.OrdinalIgnoreCase))
                return candidate;
        }

        return null;
    }
}
