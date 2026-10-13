using System;
using UnityEngine;

public class GameTimeManager : MonoBehaviour
{
    public const int GameMinutesPerTick = 5;

    public static GameTimeManager Instance { get; private set; }
    public static event Action<int, int, int> OnTimeChanged;
    public static event Action<int> OnDayChanged;

    [Header("Waktu Awal")]
    [SerializeField, Min(1)] private int startingDay = 1;
    [SerializeField, Range(0, 23)] private int startingHour = 6;
    [SerializeField, Range(0, 59)] private int startingMinute;

    [Header("Kecepatan Waktu")]
    [Tooltip("Jumlah detik nyata untuk menambah 5 menit game.")]
    [SerializeField, Min(0.01f)] private float realSecondsPer5Minutes = 1f; // 1 detik nyata = 5 menit game

    private float timeAccumulator;
    private int minuteOfDay;

    public int CurrentDay { get; private set; }
    public int CurrentHour => minuteOfDay / 60;
    public int CurrentMinute => minuteOfDay % 60;
    public float RealSecondsPerGameDay => Mathf.Max(0.01f, realSecondsPer5Minutes) * (24f * 60f / GameMinutesPerTick);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        CurrentDay = Mathf.Max(1, startingDay);
        minuteOfDay = startingHour * 60 + startingMinute;
    }

    private void Start()
    {
        BroadcastTime();
    }

    private void Update()
    {
        timeAccumulator += Time.deltaTime;
        float secondsPerInterval = Mathf.Max(0.01f, realSecondsPer5Minutes);

        while (timeAccumulator >= secondsPerInterval)
        {
            timeAccumulator -= secondsPerInterval;
            AdvanceMinutes(GameMinutesPerTick);
        }
    }

    private void AdvanceMinutes(int minutes)
    {
        minuteOfDay += minutes;
        if (minuteOfDay >= 24 * 60)
        {
            minuteOfDay -= 24 * 60;
            CurrentDay++;
            OnDayChanged?.Invoke(CurrentDay);
        }

        BroadcastTime();
    }

    private void BroadcastTime()
    {
        OnTimeChanged?.Invoke(CurrentDay, CurrentHour, CurrentMinute);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }
}