using System;
using UnityEngine;

public enum EnvironmentalEventBand
{
    Good,
    Moderate,
    Unhealthy,
    VeryUnhealthy,
    Hazardous
}

[Serializable]
public class EnvironmentalEventData
{
    public string eventName;
    [TextArea] public string description;
    [Tooltip("Kategori ISPU yang menentukan kapan event ini dapat muncul.")]
    public EnvironmentalEventBand band;
    [Min(0), Tooltip("Bobot peluang dalam kategori ini. Gunakan persentase tabel; total per kategori = 100.")]
    public int weight = 1;
    [Tooltip("Perubahan ISPU yang diterapkan setiap pergantian waktu game (saat ini tiap 5 menit game).")]
    public float ispuChange;
    [Min(0.1f)] public float plantGrowthMultiplier = 1f;
    public bool watersAllPlants;
    public bool showsRainEffect;
    public bool showsBadRainEffect;
    public bool showsAwanAsamEffect;
    public bool showsGoodCloudEffect;
    public bool showsBadCloudEffect;
}