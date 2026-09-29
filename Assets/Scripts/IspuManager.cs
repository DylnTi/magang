using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// Singleton pengelola nilai ISPU (0-500). Letakkan di GameObject "ISPUManager" pada Managers.
/// Menyiarkan perubahan lewat OnISPUChanged(int newISPU, string statusText) ke UIManager & GridTile.
/// </summary>
public class ISPUManager : MonoBehaviour
{
    public static ISPUManager Instance { get; private set; }

    [Header("Nilai ISPU (0-500)")]
    [SerializeField, Range(0, 500)] private int currentISPU = 50;
    public int CurrentISPU => currentISPU;

    [Header("Perubahan Berkala")]
    [Tooltip("Jeda waktu (detik) antar perubahan ISPU otomatis")]
    [SerializeField] private float updateInterval = 15f;

    [Tooltip("Perubahan acak maksimum tiap tick (naik/turun)")]
    [SerializeField] private int maxChangePerTick = 30;

    [Header("Event Lingkungan")]
    [Range(0f, 1f)] [SerializeField] private float clearWeatherChance = 0.7f;
    [Range(0f, 1f)] [SerializeField] private float pollutionFogChance = 0.2f;
    [SerializeField, Min(0)] private int greeningISPUReduction = 20;

    public string CurrentEventName { get; private set; } = "Cerah";
    public float EventGrowthMultiplier { get; private set; } = 1.2f;

    /// <summary>Event global: dipanggil tiap kali ISPU berubah. (newISPU, statusText)</summary>
    public static event Action<int, string> OnISPUChanged;
    public static event Action<string> OnEnvironmentEvent;

    private void Awake()
    {
        // Pola singleton standar
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        Broadcast(); // kirim nilai awal agar UI & tile langsung tersinkron
        StartCoroutine(ISPULoop());
    }

    private IEnumerator ISPULoop()
    {
        var wait = new WaitForSeconds(updateInterval);
        while (true)
        {
            yield return wait;
            RollEnvironmentEvent();
        }
    }

    private void RollEnvironmentEvent()
    {
        int plantedCount = 0;
        foreach (GridTile tile in FindObjectsByType<GridTile>(FindObjectsSortMode.None))
            if (tile.IsPlanted) plantedCount++;
        int plantMitigation = Mathf.RoundToInt(plantedCount * 0.5f);

        float roll = UnityEngine.Random.value;
        if (roll < clearWeatherChance)
        {
            CurrentEventName = "Cerah";
            EventGrowthMultiplier = 1.2f;
            int delta = UnityEngine.Random.Range(-maxChangePerTick, maxChangePerTick + 1) - plantMitigation;
            SetISPU(currentISPU + delta);
        }
        else if (roll < clearWeatherChance + pollutionFogChance)
        {
            CurrentEventName = "Kabut Polusi";
            EventGrowthMultiplier = 0.75f;
            SetISPU(currentISPU + 10 - plantMitigation);
        }
        else
        {
            CurrentEventName = "Program Penghijauan";
            EventGrowthMultiplier = 1.25f;
            SetISPU(currentISPU - greeningISPUReduction - plantMitigation);
        }

        OnEnvironmentEvent?.Invoke(CurrentEventName);
        Debug.Log($"[Event Lingkungan] {CurrentEventName} aktif. Pertumbuhan x{EventGrowthMultiplier:0.00}, ISPU {currentISPU}.");
    }

    /// <summary>Set nilai ISPU langsung (misal dipicu event gameplay lain) dan siarkan perubahannya.</summary>
    public void SetISPU(int value)
    {
        currentISPU = Mathf.Clamp(value, 0, 500);
        Broadcast();
    }

    private void Broadcast()
    {
        OnISPUChanged?.Invoke(currentISPU, GetStatusText(currentISPU));
    }

    /// <summary>Kategori status ISPU: Baik / Sedang / Tidak Sehat / Berbahaya.</summary>
    public string GetStatusText(int value)
    {
        if (value <= 50) return "Baik";
        if (value <= 100) return "Sedang";
        if (value <= 199) return "Tidak Sehat";
        if (value <= 299) return "Sangat Tidak Sehat";
        return "Berbahaya";
    }

    /// <summary>
    /// Multiplier kecepatan tumbuh berdasarkan ISPU saat ini & sensitivitas tanaman.
    /// Dipakai GridTile dalam rumus Growth Speed.
    /// </summary>
    public float GetGrowthMultiplier(float ispuSensitivity)
    {
        float penalty = currentISPU switch
        {
            <= 50 => 1.0f,
            <= 100 => 0.85f,
            <= 199 => 0.55f,
            <= 299 => 0.35f,
            _ => 0.2f
        };
        // Interpolasi: sensitivitas 0 = tidak kena penalti sama sekali, 1 = kena penalti penuh
        return Mathf.Clamp(Mathf.Lerp(1f, penalty, ispuSensitivity) * EventGrowthMultiplier, 0.05f, 1.5f);
    }

    /// <summary>True jika kualitas udara buruk (ISPU > 200), dipakai untuk efek visual polusi.</summary>
    public bool IsAirPoor => currentISPU > 200;
}