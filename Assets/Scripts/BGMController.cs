using System;
using UnityEngine.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BGMController : MonoBehaviour
{
    [Serializable]
    private sealed class SceneTrack
    {
        public string sceneName;
        public AudioClip introClip;
        public AudioClip loopClip;
    }

    private static BGMController instance;

    [SerializeField] private SceneTrack[] sceneTracks;
    [SerializeField] private AudioClip introClip;
    [SerializeField] private AudioClip loopClip;

    [Header("UI Click Buttons")]
    [SerializeField] private AudioClip uiClickClip;
    [SerializeField] private Button[] uiClickButtons;

    [Header("Gameplay SFX")]
    [SerializeField] private AudioClip grassFootstepClip;
    [SerializeField] private AudioClip roadFootstepClip;
    [SerializeField] private AudioClip wateringClip;
    [SerializeField] private AudioClip hoeClip;
    [SerializeField] private AudioClip plantingClip;
    [SerializeField] private AudioClip inventorySelectClip;
    [SerializeField] private AudioClip inventoryOpenClip;
    [SerializeField] private AudioClip pickupClip;
    [SerializeField] private AudioClip harvestClip;
    [SerializeField] private AudioClip itemPlaceClip;
    [SerializeField] private AudioClip plantGrowthClip;
    [SerializeField, Range(0f, 1f)] private float gameplaySfxVolume = 1f;
    [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.45f;

    private AudioSource introSource;
    private AudioSource loopSource;
    private AudioSource sfxSource;
    private bool inventoryStateInitialized;
    private bool inventoryWasOpen;
    private readonly System.Collections.Generic.HashSet<Button> registeredClickButtons =
        new System.Collections.Generic.HashSet<Button>();

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            string sceneName = gameObject.scene.name;
            if (!TryGetSceneTrack(sceneName, out AudioClip nextIntroClip, out AudioClip nextLoopClip))
            {
                nextIntroClip = introClip;
                nextLoopClip = loopClip;

                if (nextIntroClip == null && nextLoopClip == null)
                {
                    AudioSource[] localSources = GetComponents<AudioSource>();
                    if (localSources.Length == 1)
                        nextLoopClip = localSources[0].clip;
                    else if (localSources.Length > 1)
                    {
                        nextIntroClip = localSources[0].clip;
                        nextLoopClip = localSources[1].clip;
                    }
                }
            }

            if (nextIntroClip != null || nextLoopClip != null)
                instance.StoreSceneTrack(sceneName, nextIntroClip, nextLoopClip);

            instance.CopySfxSettings(this);
            instance.RegisterUiClickButtons(uiClickButtons);
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);

        AudioSource[] sources = GetComponents<AudioSource>();
        if (sources.Length == 1 && introClip == null && loopClip == null)
        {
            introSource = gameObject.AddComponent<AudioSource>();
            loopSource = sources[0];
            loopClip = loopSource.clip;
        }
        else
        {
            introSource = sources.Length > 0 ? sources[0] : gameObject.AddComponent<AudioSource>();
            loopSource = sources.Length > 1 ? sources[1] : gameObject.AddComponent<AudioSource>();

            if (introClip == null && loopClip == null && sources.Length > 1)
            {
                introClip = introSource.clip;
                loopClip = loopSource.clip;
            }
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

        RegisterUiClickButtons(uiClickButtons);
        SceneManager.sceneLoaded += HandleSceneLoaded;
        PlayTrackForScene(SceneManager.GetActiveScene().name, true);
    }

    private void RegisterUiClickButtons(Button[] buttons)
    {
        if (buttons == null)
            return;

        foreach (Button button in buttons)
        {
            if (button == null || !registeredClickButtons.Add(button))
                continue;

            UIButtonSfx buttonSfx = button.GetComponent<UIButtonSfx>();
            if (buttonSfx == null)
                buttonSfx = button.gameObject.AddComponent<UIButtonSfx>();

            buttonSfx.Configure(uiClickClip, gameplaySfxVolume);
        }
    }

    private void CopySfxSettings(BGMController source)
    {
        if (source.uiClickClip != null) uiClickClip = source.uiClickClip;
        if (source.grassFootstepClip != null) grassFootstepClip = source.grassFootstepClip;
        if (source.roadFootstepClip != null) roadFootstepClip = source.roadFootstepClip;
        if (source.wateringClip != null) wateringClip = source.wateringClip;
        if (source.hoeClip != null) hoeClip = source.hoeClip;
        if (source.plantingClip != null) plantingClip = source.plantingClip;
        if (source.inventorySelectClip != null) inventorySelectClip = source.inventorySelectClip;
        if (source.inventoryOpenClip != null) inventoryOpenClip = source.inventoryOpenClip;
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
        introSource.Stop();
        loopSource.Stop();
        introClip = newIntroClip;
        loopClip = newLoopClip;
        introSource.clip = introClip;
        loopSource.clip = loopClip;

        if (introClip != null)
        {
            introSource.Play();

            if (loopClip != null)
                loopSource.PlayScheduled(AudioSettings.dspTime + introClip.length);
        }
        else if (loopClip != null)
        {
            loopSource.Play();
        }
    }

    private void Update()
    {
        bool inventoryIsOpen = InventoryPanelUI.IsMainInventoryOpen;
        if (!inventoryStateInitialized)
        {
            inventoryWasOpen = inventoryIsOpen;
            inventoryStateInitialized = true;
            return;
        }

        if (inventoryIsOpen && !inventoryWasOpen)
            PlayInventoryOpen();

        inventoryWasOpen = inventoryIsOpen;
    }

    public static void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null)
            return;

        if (instance != null && instance.sfxSource != null)
            instance.sfxSource.PlayOneShot(clip, Mathf.Clamp01(volume));
        else
            AudioSource.PlayClipAtPoint(clip, Vector3.zero, Mathf.Clamp01(volume));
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
            PlaySfx(instance.inventoryOpenClip, instance.gameplaySfxVolume);
    }

    public static void PlayPickup(bool isHarvest)
    {
        if (instance != null)
            PlaySfx(isHarvest ? instance.harvestClip : instance.pickupClip, instance.gameplaySfxVolume);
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
        inventoryStateInitialized = false;
        PlayTrackForScene(scene.name, false);
    }

    private void PlayTrackForScene(string sceneName, bool useDefaultTrack)
    {
        if (TryGetSceneTrack(sceneName, out AudioClip trackIntroClip, out AudioClip trackLoopClip))
        {
            PlayTrack(trackIntroClip, trackLoopClip);
            return;
        }

        if (useDefaultTrack && (introClip != null || loopClip != null))
        {
            PlayTrack(introClip, loopClip);
            return;
        }

        Debug.LogWarning(
            $"[BGMController] Tidak ada klip BGM untuk scene '{sceneName}'. Isi Scene Tracks atau AudioSource Clip.",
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