using System;
using UnityEngine;
using UnityEngine.Serialization;

public class GameTimeManager : MonoBehaviour
{
    public static GameTimeManager Instance { get; private set; }
    public static event Action<int, int, int> OnTimeChanged;
    public static event Action<int> OnDayChanged;
    public static event Action<int> OnGameTick;

    [Header("Waktu Awal")]
    [SerializeField, Min(1)] private int startingDay = 1;
    [SerializeField, Range(0, 23)] private int startingHour = 6;
    [SerializeField, Range(0, 59)] private int startingMinute;

    [Header("Kecepatan Waktu")]
    [Tooltip("Jumlah menit game yang dilewati setiap tick.")]
    [SerializeField, Range(1, 60)] private int gameMinutesPerTick = 5;
    [Tooltip("Jumlah detik nyata untuk setiap tick waktu game.")]
    [FormerlySerializedAs("realSecondsPer5Minutes")]
    [SerializeField, Min(0.01f)] private float realSecondsPerTick = 1f;

    private float timeAccumulator;
    private int minuteOfDay;

    public int CurrentDay { get; private set; }
    public int CurrentHour => minuteOfDay / 60;
    public int CurrentMinute => minuteOfDay % 60;
    public int GameMinutesPerTick => Mathf.Clamp(gameMinutesPerTick, 1, 60);
    public float RealSecondsPerGameDay => Mathf.Max(0.01f, realSecondsPerTick) * (24f * 60f / GameMinutesPerTick);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        GameSaveSystem.LoadIfPresent();
        if (GameSaveSystem.HasLoadedSave)
        {
            CurrentDay = Mathf.Max(1, GameSaveSystem.Data.day);
            minuteOfDay = Mathf.Clamp(GameSaveSystem.Data.minuteOfDay, 0, 24 * 60 - 1);
        }
        else
        {
            CurrentDay = Mathf.Max(1, startingDay);
            minuteOfDay = startingHour * 60 + startingMinute;
        }
    }

    private void Start()
    {
        BroadcastTime();
    }

    private void Update()
    {
        GameSaveSystem.TickAutosave(Time.unscaledDeltaTime);
        timeAccumulator += Time.deltaTime;
        float secondsPerInterval = Mathf.Max(0.01f, realSecondsPerTick);

        while (timeAccumulator >= secondsPerInterval)
        {
            timeAccumulator -= secondsPerInterval;
            OnGameTick?.Invoke(GameMinutesPerTick);
            AdvanceMinutes(GameMinutesPerTick);
        }
    }

    private void OnApplicationPause(bool paused)
    {
        GameSaveSystem.SaveOnApplicationPause(paused);
    }

    private void OnApplicationQuit()
    {
        GameSaveSystem.SaveOnApplicationQuit();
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