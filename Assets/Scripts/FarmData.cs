using System;

[Serializable]
public class SoilData
{
    public bool isTilled;
    public bool wateredToday;
    public float wetMinutesRemaining;
}

[Serializable]
public class CropInstance
{
    public CropData data;
    public int currentStage;
    public float stageProgressMinutes;
    public float currentDryMinutes;
    public bool wateredToday;
    public bool isDead;
    public bool hasCompost;
    public int appliedFertilizerLevel;
    public float fertilizerGrowthMultiplier = 1f;
}