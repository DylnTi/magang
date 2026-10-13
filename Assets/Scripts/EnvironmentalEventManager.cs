using System;
using System.Collections.Generic;
using UnityEngine;

public class EnvironmentalEventManager : MonoBehaviour
{
    public static EnvironmentalEventManager Instance { get; private set; }
    public static event Action<EnvironmentalEventData, int> OnEventStarted;

    [Header("Event Harian")]
    [SerializeField] private List<EnvironmentalEventData> eventPool = new List<EnvironmentalEventData>
    {
        new EnvironmentalEventData
        {
            eventName = "Cuaca Cerah",
            description = "Cuaca cerah. Pertumbuhan tanaman berjalan normal.",
            weight = 1,
            ispuChange = 0,
            plantGrowthMultiplier = 1f
        },
        new EnvironmentalEventData
        {
            eventName = "Hujan",
            description = "Hujan membersihkan udara dan menyirami semua tanaman.",
            weight = 1,
            ispuChange = -5,
            plantGrowthMultiplier = 1f,
            watersAllPlants = true
        },
        new EnvironmentalEventData
        {
            eventName = "Kabut Polusi",
            description = "Kabut polusi menaikkan ISPU dan memperlambat pertumbuhan tanaman.",
            weight = 1,
            ispuChange = 10,
            plantGrowthMultiplier = 0.75f
        },
        new EnvironmentalEventData
        {
            eventName = "Bonus Seluruh Tanaman",
            description = "Kondisi lingkungan mendukung. Semua tanaman tumbuh lebih cepat hari ini.",
            weight = 1,
            ispuChange = 0,
            plantGrowthMultiplier = 1.5f
        }
    };

    public EnvironmentalEventData CurrentEvent { get; private set; }
    public float CurrentGrowthMultiplier => CurrentEvent != null ? CurrentEvent.plantGrowthMultiplier : 1f;

    private System.Random eventRandom;
    private float ispuTickTimer;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
    eventRandom = new System.Random(Guid.NewGuid().GetHashCode());
    }

    private void OnEnable()
    {
        GameTimeManager.OnDayChanged += HandleDayChanged;
    }

    private void Start()
    {
        int day = GameTimeManager.Instance != null ? GameTimeManager.Instance.CurrentDay : 1;
        StartNewDay(day);
    }

    private void Update()
    {
        if (CurrentEvent == null || CurrentEvent.ispuChange == 0 || ISPUManager.Instance == null)
            return;

        ispuTickTimer += Time.deltaTime;
        while (ispuTickTimer >= 1f)
        {
            ispuTickTimer -= 1f;
            float secondsPerDay = GameTimeManager.Instance != null
                ? GameTimeManager.Instance.RealSecondsPerGameDay
                : 288f;
            ISPUManager.Instance.ChangeISPU(CurrentEvent.ispuChange / secondsPerDay);
        }
    }

    private void OnDisable()
    {
        GameTimeManager.OnDayChanged -= HandleDayChanged;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void HandleDayChanged(int day)
    {
        StartNewDay(day);
    }

    private void StartNewDay(int day)
    {
        GridTile[] tiles = FindObjectsByType<GridTile>();
        int unwateredIncrease = 0;

        foreach (GridTile tile in tiles)
        {
            if (tile != null)
                unwateredIncrease += tile.BeginNewDay();
        }

        if (ISPUManager.Instance != null)
            ISPUManager.Instance.ChangeISPU(unwateredIncrease);

        CurrentEvent = ChooseEvent();
        if (CurrentEvent == null) return;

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

    private EnvironmentalEventData ChooseEvent()
    {
        bool hasAlternative = eventPool.Exists(eventData =>
            eventData != null && eventData.weight > 0 && eventData != CurrentEvent);

        int totalWeight = 0;
        foreach (EnvironmentalEventData eventData in eventPool)
        {
            if (eventData != null && (!hasAlternative || eventData != CurrentEvent))
                totalWeight += Mathf.Max(0, eventData.weight);
        }

        if (totalWeight <= 0) return null;

        int roll = eventRandom.Next(totalWeight);
        foreach (EnvironmentalEventData eventData in eventPool)
        {
            if (eventData == null || (hasAlternative && eventData == CurrentEvent)) continue;

            roll -= Mathf.Max(0, eventData.weight);
            if (roll < 0)
                return eventData;
        }

        return null;
    }
}