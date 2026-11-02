using System;
using System.Collections.Generic;

public enum SoilState
{
    Empty,
    Tilled,
    Watered,
    Cropped,
    Harvestable
}

[Serializable]
public class SoilData
{
    public bool isTilled;
    public bool isWatered;
    public bool hasCrop;
    public bool isHarvestable;

    public SoilState State => isHarvestable
        ? SoilState.Harvestable
        : hasCrop
            ? SoilState.Cropped
            : isWatered
                ? SoilState.Watered
                : isTilled ? SoilState.Tilled : SoilState.Empty;
}

[Serializable]
public class CropInstance
{
    public string cropId;
    public int stage;
    public float wateredDayProgress;
    public bool isDead;
    public bool isWithered;
    public bool hasCompost;
    public int appliedFertilizerLevel;
    public float fertilizerGrowthMultiplier = 1f;
    public long dryPeriodStartedAtGameMinute;
    public bool hasDryPeriodStartTime;
}

[Serializable]
public class FarmTileSaveData
{
    public int positionX;
    public int positionY;
    public SoilData soil = new SoilData();
    public CropInstance crop;
}

[Serializable]
public class FarmSaveData
{
    public int currentDay = 1;
    public List<FarmTileSaveData> tiles = new List<FarmTileSaveData>();
}