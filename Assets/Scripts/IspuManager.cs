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

    /// <summary>Event global: dipanggil tiap kali ISPU berubah. (newISPU, statusText)</summary>
    public static event Action<int, string> OnISPUChanged;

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
            int delta = UnityEngine.Random.Range(-maxChangePerTick, maxChangePerTick + 1);
            SetISPU(currentISPU + delta);
        }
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
        if (value <= 100) return "Baik";
        if (value <= 200) return "Sedang";
        if (value <= 300) return "Tidak Sehat";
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
            <= 100 => 1.0f,
            <= 200 => 0.85f,
            <= 300 => 0.55f,
            _ => 0.25f
        };
        // Interpolasi: sensitivitas 0 = tidak kena penalti sama sekali, 1 = kena penalti penuh
        return Mathf.Clamp(Mathf.Lerp(1f, penalty, ispuSensitivity), 0.05f, 1f);
    }

    /// <summary>True jika kualitas udara buruk (ISPU > 200), dipakai untuk efek visual polusi.</summary>
    public bool IsAirPoor => currentISPU > 200;
}