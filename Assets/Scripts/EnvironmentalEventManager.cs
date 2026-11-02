using System;
using System.Collections.Generic;
using UnityEngine;

public class EnvironmentalEventManager : MonoBehaviour
{
    private const float BadCloudOnlyISPUThreshold = 300f;

    public static EnvironmentalEventManager Instance { get; private set; }
    public static event Action<EnvironmentalEventData, int> OnEventStarted;
    public static event Action<string> OnChallengeFailed;

    [Header("Event Harian")]
    [SerializeField] private List<EnvironmentalEventData> eventPool = CreateDefaultEventPool();

    [Header("Efek Cuaca")]
    [SerializeField] private ParticleSystem rainEffect;
    [SerializeField] private ParticleSystem badRainEffect;
    [SerializeField] private ParticleSystem AwanAsamEffect;
    [SerializeField] private ParticleSystem goodCloudEffect;
    [SerializeField] private ParticleSystem badCloudEffect;

    private static readonly List<EnvironmentalEventData> DefaultEventPool = CreateDefaultEventPool();
    public EnvironmentalEventData CurrentEvent { get; private set; }
    public float CurrentGrowthMultiplier => CurrentEvent != null ? CurrentEvent.plantGrowthMultiplier : 1f;
    public bool IsChallengeFailed { get; private set; }
    public string ChallengeFailureReason { get; private set; }

    private System.Random eventRandom;
    private int lastObservedDay;
    private int lastObservedHour;
    private int lastObservedMinute;
    private bool hasObservedTime;
    private bool hasWarnedIncompleteEventPool;

    private static List<EnvironmentalEventData> CreateDefaultEventPool()
    {
        return new List<EnvironmentalEventData>
        {
            new EnvironmentalEventData
            {
                eventName = "Cerah",
                description = "Cuaca cerah. Pertumbuhan tanaman berjalan normal.",
                band = EnvironmentalEventBand.Good,
                weight = 40,
                ispuChange = 0,
                plantGrowthMultiplier = 1f
            },
            new EnvironmentalEventData
            {
                eventName = "Program Penghijauan",
                description = "Program penghijauan membantu memulihkan kualitas udara.",
                band = EnvironmentalEventBand.Good,
                weight = 30,
                ispuChange = -0.05f,
                plantGrowthMultiplier = 1.1f
            },
            new EnvironmentalEventData
            {
                eventName = "Kabut Polusi",
                description = "Kabut polusi ringan muncul di pagi hari.",
                band = EnvironmentalEventBand.Good,
                weight = 20,
                ispuChange = 0.05f,
                plantGrowthMultiplier = 0.95f
            },
            new EnvironmentalEventData
            {
                eventName = "Udara Bersih Murni",
                description = "Udara sangat bersih mendukung pertumbuhan tanaman.",
                band = EnvironmentalEventBand.Good,
                weight = 10,
                ispuChange = -0.25f,
                plantGrowthMultiplier = 1.15f
            },
            new EnvironmentalEventData
            {
                eventName = "Kabut Polusi",
                description = "Kabut polusi menaikkan ISPU dan memperlambat pertumbuhan tanaman.",
                band = EnvironmentalEventBand.Moderate,
                weight = 40,
                ispuChange = 0.2f,
                plantGrowthMultiplier = 0.75f
            },
            new EnvironmentalEventData
            {
                eventName = "Cerah",
                description = "Cuaca cerah. Pertumbuhan tanaman berjalan normal.",
                band = EnvironmentalEventBand.Moderate,
                weight = 30,
                ispuChange = 0,
                plantGrowthMultiplier = 1f
            },
            new EnvironmentalEventData
            {
                eventName = "Hujan",
                description = "Hujan membersihkan udara dan menyirami semua tanaman.",
                band = EnvironmentalEventBand.Moderate,
                weight = 20,
                ispuChange = -0.25f,
                plantGrowthMultiplier = 1f,
                watersAllPlants = true,
                showsRainEffect = true
            },
            new EnvironmentalEventData
            {
                eventName = "Gelombang Panas",
                description = "Gelombang panas meningkatkan polusi dan memperlambat pertumbuhan tanaman.",
                band = EnvironmentalEventBand.Moderate,
                weight = 10,
                ispuChange = 0.1f,
                plantGrowthMultiplier = 0.8f
            },
            new EnvironmentalEventData
            {
                eventName = "Kabut Polusi",
                description = "Kabut polusi menaikkan ISPU dan memperlambat pertumbuhan tanaman.",
                band = EnvironmentalEventBand.Unhealthy,
                weight = 40,
                ispuChange = 0.25f,
                plantGrowthMultiplier = 0.7f
            },
            new EnvironmentalEventData
            {
                eventName = "Badai Debu",
                description = "Badai debu memperburuk kualitas udara dan pertumbuhan tanaman.",
                band = EnvironmentalEventBand.Unhealthy,
                weight = 30,
                ispuChange = 0.5f,
                plantGrowthMultiplier = 0.5f
            },
            new EnvironmentalEventData
            {
                eventName = "Gelombang Panas",
                description = "Gelombang panas memperburuk polusi dan menghambat pertumbuhan tanaman.",
                band = EnvironmentalEventBand.Unhealthy,
                weight = 20,
                ispuChange = 0.2f,
                plantGrowthMultiplier = 0.6f
            },
            new EnvironmentalEventData
            {
                eventName = "Hujan",
                description = "Hujan membersihkan udara dan menyirami semua tanaman.",
                band = EnvironmentalEventBand.Unhealthy,
                weight = 10,
                ispuChange = -0.5f,
                plantGrowthMultiplier = 1f,
                watersAllPlants = true,
                showsRainEffect = true
            },
            new EnvironmentalEventData
            {
                eventName = "Hujan Asam",
                description = "Hujan asam memperburuk kualitas udara dan menghambat pertumbuhan tanaman.",
                band = EnvironmentalEventBand.VeryUnhealthy,
                weight = 60,
                ispuChange = 0.25f,
                plantGrowthMultiplier = 0.5f
            },
            new EnvironmentalEventData
            {
                eventName = "Badai Debu Ekstrem",
                description = "Badai debu ekstrem menaikkan ISPU dengan cepat dan sangat menghambat tanaman.",
                band = EnvironmentalEventBand.VeryUnhealthy,
                weight = 30,
                ispuChange = 0.75f,
                plantGrowthMultiplier = 0.25f
            },
            new EnvironmentalEventData
            {
                eventName = "Kabut Asam",
                description = "Kabut asam sangat berbahaya bagi kualitas udara dan tanaman.",
                band = EnvironmentalEventBand.VeryUnhealthy,
                weight = 10,
                ispuChange = 0.5f,
                plantGrowthMultiplier = 0.1f
            },
            new EnvironmentalEventData
            {
                eventName = "Kabut Beracun",
                description = "ISPU berbahaya memperlambat pertumbuhan, tetapi tanaman masih dapat tumbuh.",
                band = EnvironmentalEventBand.Hazardous,
                weight = 50,
                ispuChange = 0.5f,
                plantGrowthMultiplier = 0.25f
            },
            new EnvironmentalEventData
            {
                eventName = "Badai Polusi",
                description = "Badai polusi menghambat pertumbuhan tanaman secara signifikan.",
                band = EnvironmentalEventBand.Hazardous,
                weight = 30,
                ispuChange = 0.75f,
                plantGrowthMultiplier = 0.15f
            },
            new EnvironmentalEventData
            {
                eventName = "Hujan Pembersih Udara",
                description = "Hujan menurunkan ISPU dan menyirami lahan; tanaman tetap dapat diproduksi.",
                band = EnvironmentalEventBand.Hazardous,
                weight = 20,
                ispuChange = -0.5f,
                plantGrowthMultiplier = 0.5f,
                watersAllPlants = true,
                showsRainEffect = true
            }
        };
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        eventRandom = new System.Random(Guid.NewGuid().GetHashCode());
        StopWeatherEffects();
    }

    private void OnEnable()
    {
        GameTimeManager.OnDayChanged += HandleDayChanged;
        GameTimeManager.OnTimeChanged += HandleTimeChanged;
        ISPUManager.OnISPUChanged += HandleISPUChanged;
    }

    private void Start()
    {
        if (GameTimeManager.Instance != null)
        {
            lastObservedDay = GameTimeManager.Instance.CurrentDay;
            lastObservedHour = GameTimeManager.Instance.CurrentHour;
            lastObservedMinute = GameTimeManager.Instance.CurrentMinute;
            hasObservedTime = true;
        }

        int day = GameTimeManager.Instance != null ? GameTimeManager.Instance.CurrentDay : 1;
        if (ISPUManager.Instance != null)
            UpdateCloudEffects(ISPUManager.Instance.CurrentISPU);
        StartNewDay(day, false);
    }

    private void HandleTimeChanged(int day, int hour, int minute)
    {
        bool timeAdvanced = hasObservedTime
            && (day != lastObservedDay || hour != lastObservedHour || minute != lastObservedMinute);

        lastObservedDay = day;
        lastObservedHour = hour;
        lastObservedMinute = minute;
        hasObservedTime = true;

        if (IsChallengeFailed || !timeAdvanced || CurrentEvent == null
            || CurrentEvent.ispuChange == 0 || ISPUManager.Instance == null)
            return;

        ISPUManager.Instance.ChangeISPU(CurrentEvent.ispuChange);
    }

    private void OnDisable()
    {
        GameTimeManager.OnDayChanged -= HandleDayChanged;
        GameTimeManager.OnTimeChanged -= HandleTimeChanged;
        ISPUManager.OnISPUChanged -= HandleISPUChanged;
        StopWeatherEffects();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void HandleDayChanged(int day)
    {
        if (IsChallengeFailed) return;
        StartNewDay(day, true);
    }

    private void StartNewDay(int day, bool resolveFarm)
    {
        if (IsChallengeFailed) return;

        GridTile[] tiles = FindObjectsByType<GridTile>(FindObjectsSortMode.None);
        if (resolveFarm)
            FarmManager.ResolveDaily(tiles);

        if (IsChallengeFailed) return;

        CurrentEvent = ChooseEvent();
        if (CurrentEvent == null)
        {
            UpdateWeatherEffects(null);
            return;
        }

        UpdateWeatherEffects(CurrentEvent);

        if (CurrentEvent.watersAllPlants)
        {
            foreach (GridTile tile in tiles)
            {
                if (tile != null)
                    tile.WaterFromRain();
            }
        }

        OnEventStarted?.Invoke(CurrentEvent, day);
    }

    private void UpdateWeatherEffects(EnvironmentalEventData eventData)
    {
        SetEffectState(rainEffect, eventData != null && eventData.showsRainEffect, "Rain Effect");
        SetEffectState(badRainEffect, eventData != null && eventData.showsBadRainEffect, "Bad Rain Effect");
        float ispu = ISPUManager.Instance != null ? ISPUManager.Instance.CurrentISPU : 0f;
        UpdateCloudEffects(ispu);
    }

    private void UpdateCloudEffects(float ispu)
    {
        if (ispu > BadCloudOnlyISPUThreshold)
        {
            SetEffectState(goodCloudEffect, false, "Awan Baik");
            SetEffectState(badCloudEffect, true, "Awan Buruk");
            SetEffectState(AwanAsamEffect, false, "Awan Asam");
            return;
        }

        SetEffectState(goodCloudEffect,
            CurrentEvent != null && CurrentEvent.showsGoodCloudEffect,
            "Awan Baik");
        SetEffectState(badCloudEffect,
            CurrentEvent != null && CurrentEvent.showsBadCloudEffect,
            "Awan Buruk");
        SetEffectState(AwanAsamEffect,
            CurrentEvent != null && CurrentEvent.showsAwanAsamEffect,
            "Awan Asam");
    }

    private void SetEffectState(ParticleSystem effect, bool shouldPlay, string effectName)
    {
        if (effect == null)
        {
            if (shouldPlay)
                Debug.LogWarning($"{effectName} belum dihubungkan pada EnvironmentalEventManager.", this);
            return;
        }

        if (shouldPlay)
        {
            if (!effect.isPlaying)
                effect.Play(true);
        }
        else if (effect.isPlaying || effect.particleCount > 0)
        {
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
    }

    private void StopWeatherEffects()
    {
        StopEffect(rainEffect);
        StopEffect(badRainEffect);
        StopEffect(AwanAsamEffect);
        StopEffect(goodCloudEffect);
        StopEffect(badCloudEffect);
    }

    private static void StopEffect(ParticleSystem effect)
    {
        if (effect != null)
            effect.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }

    public void FailChallenge(string reason)
    {
        if (IsChallengeFailed) return;

        IsChallengeFailed = true;
        StopEffect(rainEffect);
        StopEffect(badRainEffect);
        StopEffect(AwanAsamEffect);
        StopEffect(goodCloudEffect);
        float currentISPU = ISPUManager.Instance != null ? ISPUManager.Instance.CurrentISPU : 0f;
        SetEffectState(badCloudEffect, currentISPU > BadCloudOnlyISPUThreshold, "Awan Buruk");
        ChallengeFailureReason = string.IsNullOrWhiteSpace(reason)
            ? "Tanaman gagal bertahan."
            : reason;
        OnChallengeFailed?.Invoke(ChallengeFailureReason);
        Debug.LogWarning($"Challenge gagal: {ChallengeFailureReason}", this);
    }

    private void HandleISPUChanged(float value, string status)
    {
        UpdateCloudEffects(value);
    }

    private EnvironmentalEventData ChooseEvent()
    {
        if (ISPUManager.Instance == null)
        {
            Debug.LogWarning("ISPUManager tidak ditemukan; event lingkungan tidak dapat dipilih berdasarkan kategori ISPU.", this);
            return null;
        }

        EnvironmentalEventBand currentBand = GetBandForISPU(ISPUManager.Instance.CurrentISPU);
        List<EnvironmentalEventData> candidates = eventPool;
        if (!HasEventsForBand(eventPool, currentBand))
        {
            candidates = DefaultEventPool;
            if (!hasWarnedIncompleteEventPool)
            {
                Debug.LogWarning(
                    $"Event pool Inspector belum memiliki event berbobot untuk kategori {currentBand}; memakai event default kategori tersebut.",
                    this);
                hasWarnedIncompleteEventPool = true;
            }
        }

        int totalWeight = 0;
        foreach (EnvironmentalEventData eventData in candidates)
        {
            if (eventData != null && eventData.band == currentBand)
                totalWeight += Mathf.Max(0, eventData.weight);
        }

        if (totalWeight <= 0)
        {
            Debug.LogWarning($"Tidak ada event berbobot positif untuk kategori ISPU {currentBand}.", this);
            return null;
        }

        int roll = eventRandom.Next(totalWeight);
        foreach (EnvironmentalEventData eventData in candidates)
        {
            if (eventData == null || eventData.band != currentBand) continue;

            roll -= Mathf.Max(0, eventData.weight);
            if (roll < 0)
                return eventData;
        }

        return null;
    }

    private static EnvironmentalEventBand GetBandForISPU(float ispu)
    {
        if (ispu <= ISPUManager.GoodMaxISPU) return EnvironmentalEventBand.Good;
        if (ispu <= ISPUManager.ModerateMaxISPU) return EnvironmentalEventBand.Moderate;
        if (ispu <= ISPUManager.UnhealthyMaxISPU) return EnvironmentalEventBand.Unhealthy;
        if (ispu <= ISPUManager.VeryUnhealthyMaxISPU) return EnvironmentalEventBand.VeryUnhealthy;
        return EnvironmentalEventBand.Hazardous;
    }

    private static bool HasEventsForBand(List<EnvironmentalEventData> events, EnvironmentalEventBand band)
    {
        if (events == null) return false;

        return events.Exists(eventData =>
            eventData != null && eventData.band == band && eventData.weight > 0);
    }
}