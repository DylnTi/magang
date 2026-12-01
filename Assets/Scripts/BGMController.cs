using System;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BGMController : MonoBehaviour
{
    private const string SfxVolumePreferenceKey = "Audio_SfxVolume";
    private const string MusicVolumePreferenceKey = "Audio_MusicVolume";

    [Serializable]
    public sealed class SceneTrack
    {
        public string sceneName;
        public AudioClip introClip;
        public AudioClip loopClip;
    }

    [Serializable]
    public sealed class ButtonSfxOverride
    {
        public Button button;
        public AudioClip clip;
        [Range(0f, 1f)] public float volume = 1f;
    }

    private static BGMController instance;

    public static BGMController Instance => instance;

    [SerializeField] private SceneTrack[] sceneTracks;

    [Header("Bag Open Buttons")]
    [SerializeField] private AudioClip bagOpenClip;
    [SerializeField] private Button[] bagOpenButtons;

    [Header("UI Click Buttons")]
    [SerializeField] private AudioClip uiClickClip;
    [SerializeField] private Button[] uiClickButtons;

    [Header("Button SFX Overrides")]
    [SerializeField] private ButtonSfxOverride[] buttonSfxOverrides;

    [Header("Gameplay SFX")]
    [SerializeField] private AudioClip grassFootstepClip;
    [SerializeField] private AudioClip roadFootstepClip;
    [SerializeField] private AudioClip wateringClip;
    [SerializeField] private AudioClip hoeClip;
    [SerializeField] private AudioClip plantingClip;
    [SerializeField] private AudioClip inventorySelectClip;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip harvestClip;
    [SerializeField] private AudioClip itemPlaceClip;
    [SerializeField] private AudioClip plantGrowthClip;
    [SerializeField, Range(0f, 1f)] private float gameplaySfxVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.45f;

    [Header("Volume Adjustment")]
    [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float musicVolume = 1f;

    private AudioSource introSource;
    private AudioSource loopSource;
    private AudioSource sfxSource;
    private Slider sfxVolumeSlider;
    private Slider musicVolumeSlider;
    private readonly System.Collections.Generic.HashSet<Button> registeredClickButtons =
        new System.Collections.Generic.HashSet<Button>();

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            string sceneName = gameObject.scene.name;
            if (TryGetSceneTrack(sceneName, out AudioClip nextIntroClip, out AudioClip nextLoopClip))
                instance.StoreSceneTrack(sceneName, nextIntroClip, nextLoopClip);

            instance.CopySfxSettings(this);
            instance.RegisterButtonSfx(bagOpenButtons, bagOpenClip);
            instance.RegisterButtonSfx(uiClickButtons, uiClickClip);
            instance.RegisterButtonSfxOverrides(buttonSfxOverrides);
            Destroy(gameObject);
            return;
        }

        instance = this;
        if (transform.parent != null)
            transform.SetParent(null, true);
        DontDestroyOnLoad(gameObject);
        LoadVolumeSettings();

        AudioSource[] sources = GetComponents<AudioSource>();
        if (sources.Length == 1)
        {
            introSource = gameObject.AddComponent<AudioSource>();
            loopSource = sources[0];
        }
        else
        {
            introSource = sources.Length > 0 ? sources[0] : gameObject.AddComponent<AudioSource>();
            loopSource = sources.Length > 1 ? sources[1] : gameObject.AddComponent<AudioSource>();
        }
        sfxSource = sources.Length > 2 ? sources[2] : gameObject.AddComponent<AudioSource>();

        introSource.enabled = true;
        loopSource.enabled = true;
        sfxSource.enabled = true;
        introSource.playOnAwake = false;
        introSource.loop = false;
        loopSource.playOnAwake = false;
        loopSource.loop = true;
        sfxSource.playOnAwake = false;
        sfxSource.loop = false;
        sfxSource.spatialBlend = 0f;
        ApplyMusicVolume();

        RegisterButtonSfx(bagOpenButtons, bagOpenClip);
        RegisterButtonSfx(uiClickButtons, uiClickClip);
        RegisterButtonSfxOverrides(buttonSfxOverrides);
        SceneManager.sceneLoaded += HandleSceneLoaded;
        PlayTrackForScene(SceneManager.GetActiveScene().name);
    }

    private void RegisterButtonSfx(Button[] buttons, AudioClip clip)
    {
        if (buttons == null || clip == null)
            return;

        foreach (Button button in buttons)
        {
            if (button == null)
                continue;

            registeredClickButtons.Add(button);

            UIButtonSfx buttonSfx = button.GetComponent<UIButtonSfx>();
            if (buttonSfx == null)
                buttonSfx = button.gameObject.AddComponent<UIButtonSfx>();

            buttonSfx.Configure(clip, gameplaySfxVolume);
        }
    }

    private void RegisterButtonSfxOverrides(ButtonSfxOverride[] overrides)
    {
        if (overrides == null)
            return;

        foreach (ButtonSfxOverride entry in overrides)
        {
            if (entry == null || entry.button == null || entry.clip == null)
                continue;

            registeredClickButtons.Add(entry.button);
            UIButtonSfx buttonSfx = entry.button.GetComponent<UIButtonSfx>();
            if (buttonSfx == null)
                buttonSfx = entry.button.gameObject.AddComponent<UIButtonSfx>();

            buttonSfx.Configure(entry.clip, entry.volume);
        }
    }

    private void CopySfxSettings(BGMController source)
    {
        if (source.uiClickClip != null) uiClickClip = source.uiClickClip;
        if (source.bagOpenClip != null) bagOpenClip = source.bagOpenClip;
        if (source.grassFootstepClip != null) grassFootstepClip = source.grassFootstepClip;
        if (source.roadFootstepClip != null) roadFootstepClip = source.roadFootstepClip;
        if (source.wateringClip != null) wateringClip = source.wateringClip;
        if (source.hoeClip != null) hoeClip = source.hoeClip;
        if (source.plantingClip != null) plantingClip = source.plantingClip;
        if (source.inventorySelectClip != null) inventorySelectClip = source.inventorySelectClip;
        if (source.pickupClip != null) pickupClip = source.pickupClip;
        if (source.harvestClip != null) harvestClip = source.harvestClip;
        if (source.itemPlaceClip != null) itemPlaceClip = source.itemPlaceClip;
        if (source.plantGrowthClip != null) plantGrowthClip = source.plantGrowthClip;
        if (source.gameplaySfxVolume > 0f)
            gameplaySfxVolume = source.gameplaySfxVolume;
        if (source.footstepVolume > 0f)
            footstepVolume = source.footstepVolume;
    }

    private void PlayTrack(AudioClip newIntroClip, AudioClip newLoopClip)
    {
        if (introSource.clip == newIntroClip && loopSource.clip == newLoopClip
            && ((newIntroClip != null && introSource.isPlaying)
                || (newLoopClip != null && loopSource.isPlaying)))
            return;

        introSource.Stop();
        loopSource.Stop();
        introSource.clip = newIntroClip;
        loopSource.clip = newLoopClip;

        if (newIntroClip != null)
        {
            introSource.Play();

            if (newLoopClip != null)
                loopSource.PlayScheduled(AudioSettings.dspTime + newIntroClip.length);
        }
        else if (newLoopClip != null)
        {
            loopSource.Play();
        }
    }

    public static void PlaySfx(AudioClip clip, float volume = 1f)
    {
        PlaySfx(clip, volume, null);
    }

    public static void PlaySfx(AudioClip clip, float volume, AudioSource output)
    {
        if (clip == null)
            return;

        float finalVolume = Mathf.Clamp01(volume) * (instance != null
            ? instance.sfxVolume
            : PlayerPrefs.GetFloat(SfxVolumePreferenceKey, 1f));

        if (output != null)
            output.PlayOneShot(clip, finalVolume);
        else if (instance != null && instance.sfxSource != null)
            instance.sfxSource.PlayOneShot(clip, finalVolume);
        else
            AudioSource.PlayClipAtPoint(clip, Vector3.zero, finalVolume);
    }

    public void BindVolumeSliders(Slider sfxSlider, Slider musicSlider)
    {
        if (instance != null && instance != this)
        {
            instance.BindVolumeSliders(sfxSlider, musicSlider);
            return;
        }

        if (sfxVolumeSlider != null)
            sfxVolumeSlider.onValueChanged.RemoveListener(SetSfxVolume);
        if (musicVolumeSlider != null)
            musicVolumeSlider.onValueChanged.RemoveListener(SetMusicVolume);

        sfxVolumeSlider = sfxSlider;
        musicVolumeSlider = musicSlider;

        if (sfxVolumeSlider != null)
        {
            sfxVolumeSlider.minValue = 0f;
            sfxVolumeSlider.maxValue = 1f;
            sfxVolumeSlider.wholeNumbers = false;
            sfxVolumeSlider.SetValueWithoutNotify(sfxVolume);
            sfxVolumeSlider.onValueChanged.AddListener(SetSfxVolume);
        }

        if (musicVolumeSlider != null)
        {
            musicVolumeSlider.minValue = 0f;
            musicVolumeSlider.maxValue = 1f;
            musicVolumeSlider.wholeNumbers = false;
            musicVolumeSlider.SetValueWithoutNotify(musicVolume);
            musicVolumeSlider.onValueChanged.AddListener(SetMusicVolume);
        }
    }

    private void LoadVolumeSettings()
    {
        sfxVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(SfxVolumePreferenceKey, sfxVolume));
        musicVolume = Mathf.Clamp01(PlayerPrefs.GetFloat(MusicVolumePreferenceKey, musicVolume));
    }

    private void SetSfxVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(SfxVolumePreferenceKey, sfxVolume);
        PlayerPrefs.Save();
    }

    private void SetMusicVolume(float volume)
    {
        musicVolume = Mathf.Clamp01(volume);
        PlayerPrefs.SetFloat(MusicVolumePreferenceKey, musicVolume);
        PlayerPrefs.Save();
        ApplyMusicVolume();
    }

    private void ApplyMusicVolume()
    {
        if (introSource != null)
            introSource.volume = musicVolume;
        if (loopSource != null)
            loopSource.volume = musicVolume;
    }

    public static void PlayFootstep(bool onRoad, bool onMap)
    {
        if (instance != null)
        {
            if (!onRoad && !onMap)
                return;

            AudioClip clip = onRoad ? instance.roadFootstepClip : instance.grassFootstepClip;
            PlaySfx(clip, instance.footstepVolume);
        }
    }

    public static void PlayWatering()
    {
        if (instance != null)
            PlaySfx(instance.wateringClip, instance.gameplaySfxVolume);
    }

    public static void PlayHoe()
    {
        if (instance != null)
            PlaySfx(instance.hoeClip, instance.gameplaySfxVolume);
    }

    public static void PlayPlanting()
    {
        if (instance != null)
            PlaySfx(instance.plantingClip, instance.gameplaySfxVolume);
    }

    public static void PlayInventorySelect()
    {
        if (instance != null)
            PlaySfx(instance.inventorySelectClip, instance.gameplaySfxVolume);
    }

    public static void PlayInventoryOpen()
    {
        if (instance != null)
            PlaySfx(instance.bagOpenClip, instance.gameplaySfxVolume);
    }

    public static void PlayPickup(bool isHarvest)
    {
        if (instance != null)
            PlaySfx(
                isHarvest ? instance.harvestClip : instance.pickupClip,
                instance.gameplaySfxVolume);
    }

    public static void PlayItemPlace()
    {
        if (instance != null)
            PlaySfx(instance.itemPlaceClip, instance.gameplaySfxVolume);
    }

    public static void PlayPlantGrowth()
    {
        if (instance != null)
            PlaySfx(instance.plantGrowthClip, instance.gameplaySfxVolume);
    }

    private void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        PlayTrackForScene(scene.name);
    }

    private void PlayTrackForScene(string sceneName)
    {
        if (TryGetSceneTrack(sceneName, out AudioClip trackIntroClip, out AudioClip trackLoopClip))
        {
            PlayTrack(trackIntroClip, trackLoopClip);
            return;
        }

        Debug.LogWarning(
            $"[BGMController] Tidak ada klip BGM untuk scene '{sceneName}'. Isi track scene tersebut di Scene Tracks.",
            this);
    }

    private bool TryGetSceneTrack(string sceneName, out AudioClip trackIntroClip, out AudioClip trackLoopClip)
    {
        if (sceneTracks != null)
        {
            foreach (SceneTrack track in sceneTracks)
            {
                if (track != null && string.Equals(track.sceneName?.Trim(), sceneName, StringComparison.OrdinalIgnoreCase)
                    && (track.introClip != null || track.loopClip != null))
                {
                    trackIntroClip = track.introClip;
                    trackLoopClip = track.loopClip;
                    return true;
                }
            }
        }

        trackIntroClip = null;
        trackLoopClip = null;
        return false;
    }

    private void StoreSceneTrack(string sceneName, AudioClip trackIntroClip, AudioClip trackLoopClip)
    {
        SceneTrack[] tracks = sceneTracks ?? Array.Empty<SceneTrack>();
        for (int i = 0; i < tracks.Length; i++)
        {
            if (tracks[i] != null && string.Equals(tracks[i].sceneName?.Trim(), sceneName, StringComparison.OrdinalIgnoreCase))
            {
                tracks[i].introClip = trackIntroClip;
                tracks[i].loopClip = trackLoopClip;
                sceneTracks = tracks;
                return;
            }
        }

        Array.Resize(ref tracks, tracks.Length + 1);
        tracks[tracks.Length - 1] = new SceneTrack
        {
            sceneName = sceneName,
            introClip = trackIntroClip,
            loopClip = trackLoopClip
        };
        sceneTracks = tracks;
    }

    private void OnDestroy()
    {
        if (instance != this)
            return;

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        if (introSource != null)
            introSource.Stop();
        if (loopSource != null)
            loopSource.Stop();
        if (sfxSource != null)
            sfxSource.Stop();

        instance = null;
    }
}