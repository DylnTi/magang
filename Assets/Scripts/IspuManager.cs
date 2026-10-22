using System;
using UnityEngine;

/// <summary>
/// Singleton pengelola nilai ISPU (0-500). Letakkan di GameObject "ISPUManager" pada Managers.
/// Menyiarkan perubahan lewat OnISPUChanged(float newISPU, string statusText) ke UI dan indikator ISPU.
/// </summary>
public class ISPUManager : MonoBehaviour
{
    public const float GoodMaxISPU = 50f;
    public const float ModerateMaxISPU = 100f;
    public const float UnhealthyMaxISPU = 200f;
    public const float VeryUnhealthyMaxISPU = 300f;

    public static ISPUManager Instance { get; private set; }

    [Header("Nilai ISPU (0-500)")]
    [SerializeField, Range(0f, 500f)] private float currentISPU = 50f;
    public float CurrentISPU => currentISPU;

    /// <summary>Event global: dipanggil tiap kali ISPU berubah. (newISPU, statusText)</summary>
    public static event Action<float, string> OnISPUChanged;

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
    }

    /// <summary>Set nilai ISPU langsung (misal dipicu event gameplay lain) dan siarkan perubahannya.</summary>
    public void SetISPU(float value)
    {
        currentISPU = Mathf.Clamp(value, 0, 500);
        Broadcast();
    }

    public void ReduceISPU(float amount)
    {
        if (amount <= 0) return;
        SetISPU(currentISPU - amount);
    }

    public void ChangeISPU(float amount)
    {
        if (Mathf.Approximately(amount, 0f)) return;
        SetISPU(currentISPU + amount);
    }

    private void Broadcast()
    {
        OnISPUChanged?.Invoke(currentISPU, GetStatusText(currentISPU));
    }

    /// <summary>Kategori status ISPU: Baik / Sedang / Tidak Sehat / Berbahaya.</summary>
    public string GetStatusText(float value)
    {
        if (value <= GoodMaxISPU) return "Baik";
        if (value <= ModerateMaxISPU) return "Sedang";
        if (value <= UnhealthyMaxISPU) return "Tidak Sehat";
        if (value <= VeryUnhealthyMaxISPU) return "Sangat Tidak Sehat";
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
            <= GoodMaxISPU => 1.0f,
            <= ModerateMaxISPU => 0.85f,
            <= UnhealthyMaxISPU => 0.55f,
            <= VeryUnhealthyMaxISPU => 0.25f,
            _ => 0.1f
        };
        // Interpolasi: sensitivitas 0 = tidak kena penalti sama sekali, 1 = kena penalti penuh
        return Mathf.Clamp(Mathf.Lerp(1f, penalty, ispuSensitivity), 0.05f, 1f);
    }

    /// <summary>True jika kualitas udara buruk (ISPU > 200), dipakai untuk efek visual polusi.</summary>
    public bool IsAirPoor => currentISPU > 200;
}