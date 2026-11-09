using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Collider2D))]
public class GridTile : MonoBehaviour
{
    [Header("Tanaman")]
    [SerializeField] private CropData defaultCropToPlant;

    [Header("Visual")]
    [SerializeField] private SpriteRenderer soilRenderer;
    [SerializeField] private Sprite tilledSoilSprite;
    [SerializeField] private Sprite wetTilledSoilSprite;
    [SerializeField] private SpriteRenderer cropRenderer;
    [SerializeField] private Color wateredSoilColor = new Color(0.55f, 0.42f, 0.34f, 1f);
    [SerializeField, Min(1)] private int defaultWetSoilDurationHours = 2;

    [Header("Interaksi")]
    [SerializeField, Min(0f)] private float interactionRange = 1.25f;

    private SoilData soilData = new SoilData();
    private CropInstance cropInstance;
    private Color originalSoilColor = Color.white;
    private Sprite originalSoilSprite;

    private CropData cropData => cropInstance != null ? cropInstance.data : null;
    private bool isPlanted => cropInstance != null;
    private bool isWatered
    {
        get => soilData.wetMinutesRemaining > 0f;
    }
    private bool isTilled
    {
        get => soilData.isTilled;
        set => soilData.isTilled = value;
    }
    private bool isDead
    {
        get => cropInstance != null && cropInstance.isDead;
        set { if (cropInstance != null) cropInstance.isDead = value; }
    }
    private bool hasCompost
    {
        get => cropInstance != null && cropInstance.hasCompost;
        set { if (cropInstance != null) cropInstance.hasCompost = value; }
    }
    private int appliedFertilizerLevel
    {
        get => cropInstance != null ? cropInstance.appliedFertilizerLevel : 0;
        set { if (cropInstance != null) cropInstance.appliedFertilizerLevel = value; }
    }
    private float fertilizerGrowthMultiplier
    {
        get => cropInstance != null ? cropInstance.fertilizerGrowthMultiplier : 1f;
        set { if (cropInstance != null) cropInstance.fertilizerGrowthMultiplier = value; }
    }
    private int currentStage
    {
        get => cropInstance != null ? cropInstance.currentStage : 0;
        set { if (cropInstance != null) cropInstance.currentStage = value; }
    }
    private float stageProgressMinutes
    {
        get => cropInstance != null ? cropInstance.stageProgressMinutes : 0f;
        set { if (cropInstance != null) cropInstance.stageProgressMinutes = value; }
    }
    private float currentDryMinutes
    {
        get => cropInstance != null ? cropInstance.currentDryMinutes : 0f;
        set { if (cropInstance != null) cropInstance.currentDryMinutes = value; }
    }

    public static CropData SelectedCropToPlant;
    public static ToolType SelectedTool = ToolType.None;
    public static event Action<CropData> OnSelectedCropChanged;
    public static event Action<ToolType> OnSelectedToolChanged;
    public static event Action OnPlantPopulationChanged;
    public static event Action<CropData> OnCropPlanted;
    public static event Action<CropData> OnCropWatered;

    private static readonly HashSet<GridTile> ActiveTiles = new HashSet<GridTile>();

    public bool IsFullyGrown => isPlanted && !IsDead && cropData != null && currentStage >= cropData.HarvestStage;
    public bool HasLivingPlant => isPlanted && cropData != null;
    public bool IsDead => isPlanted && isDead;

    private void Awake()
    {
        if (soilRenderer == null)
            soilRenderer = GetComponent<SpriteRenderer>();

        if (soilRenderer != null)
        {
            originalSoilColor = soilRenderer.color;
            originalSoilSprite = soilRenderer.sprite;
        }

        GameSaveSystem.LoadIfPresent();
        if (GameSaveSystem.TryGetTileData(transform.position, out GridTileSaveData savedData))
            RestoreSaveData(savedData);
    }

    private void OnEnable()
    {
        ActiveTiles.Add(this);
        GameTimeManager.OnGameTick += HandleGameTick;
        RefreshSoilVisual();
    }

    private void OnDisable()
    {
        ActiveTiles.Remove(this);
        GameTimeManager.OnGameTick -= HandleGameTick;
    }

    private void OnMouseDown()
    {
        if (!IsPointerOverUI())
            Interact(true);
    }

    public static void SelectCrop(CropData crop)
    {
        if (crop == null)
        {
            SelectTool(ToolType.None);
            return;
        }

        if (crop.toolType.IsTool())
        {
            SelectTool(crop.toolType);
            return;
        }

        string normalizedName = (crop.plantName ?? string.Empty).Trim();
        if (normalizedName.Equals("Cangkul", StringComparison.OrdinalIgnoreCase))
        {
            SelectTool(ToolType.Hoe);
            return;
        }

        if (normalizedName.Equals("Penyiram", StringComparison.OrdinalIgnoreCase)
            || normalizedName.Equals("Watering Can", StringComparison.OrdinalIgnoreCase)
            || normalizedName.Equals("WateringCan", StringComparison.OrdinalIgnoreCase))
        {
            SelectTool(ToolType.WateringCan);
            return;
        }

        SelectedTool = ToolType.None;
        SelectedCropToPlant = crop;
        OnSelectedCropChanged?.Invoke(crop);
    }

    public static void SelectTool(ToolType tool)
    {
        SelectedTool = tool;
        SelectedCropToPlant = null;
        OnSelectedCropChanged?.Invoke(null);
        OnSelectedToolChanged?.Invoke(tool);
    }

    public static string GetToolDisplayName(ToolType tool)
    {
        return tool switch
        {
            ToolType.Hoe => "Cangkul",
            ToolType.WateringCan => "Penyiram",
            _ => string.Empty
        };
    }

    public static int CountLivingPlants()
    {
        int count = 0;
        foreach (GridTile tile in ActiveTiles)
        {
            if (tile != null && tile.HasLivingPlant && !tile.IsDead)
                count++;
        }

        return count;
    }

    public static void NotifyPlantPopulationChanged()
    {
        OnPlantPopulationChanged?.Invoke();
    }

    internal static List<GridTile> GetTilesForSave()
    {
        return new List<GridTile>(ActiveTiles);
    }

    internal GridTileSaveData CaptureSaveData()
    {
        GridTileSaveData data = new GridTileSaveData
        {
            x = transform.position.x,
            y = transform.position.y,
            z = transform.position.z,
            isTilled = soilData.isTilled,
            wateredToday = soilData.wateredToday,
            wetMinutesRemaining = soilData.wetMinutesRemaining,
            hasCrop = cropInstance != null
        };

        if (cropInstance != null)
        {
            data.cropId = GameSaveSystem.GetCropId(cropInstance.data);
            data.currentStage = cropInstance.currentStage;
            data.stageProgressMinutes = cropInstance.stageProgressMinutes;
            data.currentDryMinutes = cropInstance.currentDryMinutes;
            data.cropWateredToday = cropInstance.wateredToday;
            data.isDead = cropInstance.isDead;
            data.hasCompost = cropInstance.hasCompost;
            data.appliedFertilizerLevel = cropInstance.appliedFertilizerLevel;
            data.fertilizerGrowthMultiplier = cropInstance.fertilizerGrowthMultiplier;
        }

        return data;
    }

    private void RestoreSaveData(GridTileSaveData data)
    {
        soilData = new SoilData
        {
            isTilled = data.isTilled,
            wateredToday = data.wateredToday,
            wetMinutesRemaining = Mathf.Max(0f, data.wetMinutesRemaining)
        };

        cropInstance = null;
        if (data.hasCrop)
        {
            CropData savedCrop = GameSaveSystem.FindCrop(data.cropId);
            if (savedCrop == null)
            {
                Debug.LogError($"[GridTile] CropData save tidak ditemukan untuk petak {name}: {data.cropId}.");
            }
            else
            {
                cropInstance = new CropInstance
                {
                    data = savedCrop,
                    currentStage = Mathf.Clamp(data.currentStage, 0, savedCrop.HarvestStage),
                    stageProgressMinutes = Mathf.Max(0f, data.stageProgressMinutes),
                    currentDryMinutes = Mathf.Max(0f, data.currentDryMinutes),
                    wateredToday = data.cropWateredToday,
                    isDead = data.isDead,
                    hasCompost = data.hasCompost,
                    appliedFertilizerLevel = data.appliedFertilizerLevel,
                    fertilizerGrowthMultiplier = Mathf.Max(1f, data.fertilizerGrowthMultiplier)
                };
            }
        }

        if (cropInstance != null)
            UpdateCropSprite();
        else if (cropRenderer != null)
            cropRenderer.sprite = null;

        RefreshSoilVisual();
    }

    public static GridTile FindNearestHarvestable(Vector2 position)
    {
        GridTile nearestTile = null;
        float nearestDistance = float.PositiveInfinity;
        foreach (GridTile tile in ActiveTiles)
        {
            if (tile == null || (!tile.IsFullyGrown && !tile.IsDead))
                continue;

            float distance = Vector2.Distance(position, tile.transform.position);
            if (distance <= tile.interactionRange && distance < nearestDistance)
            {
                nearestTile = tile;
                nearestDistance = distance;
            }
        }

        return nearestTile;
    }

    public static GridTile FindNearestDeadPlant(Vector2 position, float maxDistance)
    {
        GridTile nearestTile = null;
        float nearestDistance = maxDistance;
        foreach (GridTile tile in ActiveTiles)
        {
            if (tile == null || !tile.IsDead)
                continue;

            float distance = Vector2.Distance(position, tile.transform.position);
            if (distance <= nearestDistance)
            {
                nearestTile = tile;
                nearestDistance = distance;
            }
        }

        return nearestTile;
    }

    public float GetDailyISPUContribution()
    {
        if (!HasLivingPlant || IsDead || IsFullyGrown)
            return 0f;

        return cropInstance.wateredToday ? 0f : cropData.ispuIncreasePerDryDay;
    }

    public void ResolveDaily(float globalISPU)
    {
        if (HasLivingPlant && !IsDead && !IsFullyGrown)
        {
            float effectiveISPU = Mathf.Max(0f, globalISPU) * Mathf.Max(0f, cropData.ispuSensitivity);

            if (effectiveISPU > cropData.ispuTolerance)
            {
                MarkCropDead($"ISPU efektif {effectiveISPU:0.0} melewati toleransi {cropData.ispuTolerance}");
            }

            UpdateCropSprite();
        }

        if (cropInstance != null)
            cropInstance.wateredToday = false;
        soilData.wateredToday = false;
        RefreshSoilVisual();
    }

    private void HandleGameTick(int gameMinutes)
    {
        if (HasLivingPlant && !IsDead && IsFullyGrown)
        {
            currentDryMinutes = 0f;
            soilData.wetMinutesRemaining = GetWetDurationMinutes();
            RefreshSoilVisual();
            return;
        }

        float wetMinutesThisTick = Mathf.Min(gameMinutes, soilData.wetMinutesRemaining);
        if (wetMinutesThisTick > 0f)
            soilData.wetMinutesRemaining = Mathf.Max(0f, soilData.wetMinutesRemaining - gameMinutes);

        if (!HasLivingPlant || IsDead)
        {
            if (wetMinutesThisTick > 0f)
                RefreshSoilVisual();
            return;
        }

        float dryMinutesThisTick = gameMinutes - wetMinutesThisTick;
        if (dryMinutesThisTick <= 0f)
        {
            currentDryMinutes = 0f;
        }
        else
        {
            currentDryMinutes += dryMinutesThisTick;
            if (currentDryMinutes >= cropData.maxDryHours * 60f)
                MarkCropDead($"kering selama {currentDryMinutes / 60f:0.##} jam game");
        }

        if (wetMinutesThisTick <= 0f || IsDead || IsFullyGrown)
        {
            if (wetMinutesThisTick > 0f)
                RefreshSoilVisual();
            return;
        }

        float fertilizerMultiplier = hasCompost ? Mathf.Max(1f, fertilizerGrowthMultiplier) : 1f;
        float eventMultiplier = EnvironmentalEventManager.Instance != null
            ? Mathf.Max(0.5f, EnvironmentalEventManager.Instance.CurrentGrowthMultiplier)
            : 1f;
        float growthMultiplier = fertilizerMultiplier * eventMultiplier;
        stageProgressMinutes += wetMinutesThisTick * growthMultiplier;
        bool didGrow = false;

        while (currentStage < cropData.HarvestStage)
        {
            float requiredMinutes = cropData.GetStageDurationHours(currentStage) * 60f;
            if (stageProgressMinutes < requiredMinutes)
                break;

            stageProgressMinutes -= requiredMinutes;
            currentStage++;
            didGrow = true;
            Debug.Log($"[GridTile] {cropData.plantName} tumbuh ke stage {currentStage + 1}/{cropData.StageCount}.");
            UpdateCropSprite();
        }

        if (didGrow)
            BGMController.PlayPlantGrowth();

        if (IsFullyGrown)
        {
            currentDryMinutes = 0f;
            soilData.wetMinutesRemaining = GetWetDurationMinutes();
            RefreshSoilVisual();
            return;
        }

        if (soilData.wetMinutesRemaining <= 0f)
            RefreshSoilVisual();
    }

    private void MarkCropDead(string reason)
    {
        if (isDead || cropData == null) return;

        isDead = true;
        UpdateCropSprite();
        OnPlantPopulationChanged?.Invoke();
        Debug.LogWarning($"[GridTile] {cropData.plantName} mati di petak {name}: {reason}.");
    }

    public void WaterFromRain()
    {
        if (!isTilled || IsDead) return;

        soilData.wetMinutesRemaining = GetWetDurationMinutes();
        soilData.wateredToday = true;
        currentDryMinutes = 0f;
        if (cropInstance != null)
        {
            cropInstance.wateredToday = true;
            ISPUManager.Instance?.ReduceISPU(cropData.ispuReductionPerWater);
        }
        RefreshSoilVisual();
    }

    public void SetUntilledSoilSprite(Sprite sprite)
    {
        if (sprite == null || soilRenderer == null) return;

        originalSoilSprite = sprite;
        RefreshSoilVisual();
    }

    private float GetWetDurationMinutes()
    {
        int durationHours = cropData != null
            ? cropData.soilWetDurationHours
            : defaultWetSoilDurationHours;
        return Mathf.Max(1, durationHours) * 60f;
    }

    public void Interact(bool allowHarvest = true)
    {
        if (InventoryPanelUI.IsMainInventoryOpen)
        {
            Debug.Log("[GridTile] Tutup bag terlebih dahulu untuk melakukan aksi di lahan.");
            return;
        }

        if (SelectedTool == ToolType.Hoe || SelectedTool == ToolType.WateringCan)
        {
            TileTargetCursor cursor = FindAnyObjectByType<TileTargetCursor>();
            if (cursor == null || cursor.GetTargetTile() != this)
            {
                Debug.Log("[GridTile] Aksi alat hanya bisa dipakai pada petak di dalam kotak merah.");
                return;
            }
        }

        if (Player.Instance != null
            && Vector2.Distance(Player.Instance.transform.position, transform.position) > interactionRange)
        {
            Debug.Log($"[GridTile] Petak {name} terlalu jauh.");
            return;
        }

        if (SelectedTool == ToolType.Hoe)
        {
            TillSoil();
            return;
        }

        if (SelectedTool == ToolType.WateringCan)
        {
            WaterCrop();
            return;
        }

        if (IsFullyGrown)
        {
            if (allowHarvest)
                Harvest(true);
            else
                Debug.Log("[GridTile] Tanaman matang. Klik tanaman untuk memanen, lalu tekan Ambil/I.");
            return;
        }

        if (!isPlanted && isTilled)
            PlantCrop();
        else if (!isPlanted)
            Debug.Log($"[GridTile] Petak {name} belum dicangkul, jadi belum bisa ditanami.");
        else if (isWatered && !hasCompost)
            TryApplyCompost();
    }

    private void TillSoil()
    {
        if (isPlanted || isTilled) return;

        isTilled = true;
        bool isRaining = EnvironmentalEventManager.Instance != null
            && EnvironmentalEventManager.Instance.CurrentEvent != null
            && EnvironmentalEventManager.Instance.CurrentEvent.watersAllPlants;
        if (isRaining)
            WaterFromRain();
        else
        {
            soilData.wetMinutesRemaining = 0f;
            soilData.wateredToday = false;
        }
        RefreshSoilVisual();
        BGMController.PlayHoe();
    }

    private void PlantCrop()
    {
        CropData cropToPlant = SelectedCropToPlant != null ? SelectedCropToPlant : defaultCropToPlant;
        if (cropToPlant == null)
        {
            Debug.Log($"[GridTile] Petak {name} tidak ditanami: belum ada bibit yang dipilih.");
            return;
        }

        if (InventoryManager.Instance != null && !InventoryManager.Instance.TryUseSeed(cropToPlant))
        {
            Debug.Log($"[GridTile] Stok {cropToPlant.GetSeedName()} habis.");
            return;
        }

        cropInstance = new CropInstance
        {
            data = cropToPlant,
            currentStage = 0,
            stageProgressMinutes = 0f,
            currentDryMinutes = 0f,
            wateredToday = soilData.wateredToday,
            fertilizerGrowthMultiplier = 1f
        };

        UpdateCropSprite();
        OnPlantPopulationChanged?.Invoke();
        OnCropPlanted?.Invoke(cropToPlant);
        BGMController.PlayPlanting();
    }

    private void WaterCrop()
    {
        if (!isTilled)
        {
            Debug.Log($"[GridTile] Petak {name} belum dicangkul.");
            return;
        }

        if (IsDead)
        {
            Debug.Log($"[GridTile] Tanaman di petak {name} sudah mati.");
            return;
        }

        if (isWatered)
        {
            Debug.Log($"[GridTile] Tanah di petak {name} masih basah; siram lagi setelah kering.");
            return;
        }

        soilData.wetMinutesRemaining = GetWetDurationMinutes();
        soilData.wateredToday = true;
        currentDryMinutes = 0f;
        if (cropInstance != null)
        {
            cropInstance.wateredToday = true;
            ISPUManager.Instance?.ReduceISPU(cropData.ispuReductionPerWater);
            OnCropWatered?.Invoke(cropData);
        }
        RefreshSoilVisual();
        Player.Instance?.PlayWateringAnimation();
        BGMController.PlayWatering();
    }

    private void TryApplyCompost()
    {
        if (!isPlanted || !isWatered || CompostBin.Instance == null)
            return;

        if (CompostBin.Instance.TryConsumeCompost(out int level, out float growthMultiplier))
        {
            hasCompost = true;
            appliedFertilizerLevel = level;
            fertilizerGrowthMultiplier = growthMultiplier;
        }
    }

    public bool TryHarvestToInventory()
    {
        if (Player.Instance == null
            || Vector2.Distance(Player.Instance.transform.position, transform.position) > interactionRange)
            return false;

        if (IsDead)
        {
            if (CompostBin.Instance == null || !CompostBin.Instance.TryCollectWitheredPlant())
                return false;

            RemoveDeadPlant();
            return true;
        }

        if (!IsFullyGrown || InventoryManager.Instance == null || cropData == null)
            return false;

        Harvest(false);
        return true;
    }

    private void RemoveDeadPlant()
    {
        if (!IsDead) return;

        cropInstance = null;
        if (cropRenderer != null)
            cropRenderer.sprite = null;
        RefreshSoilVisual();
        OnPlantPopulationChanged?.Invoke();
    }

    public bool TryConvertDeadPlantToCompost()
    {
        if (!IsDead) return false;
        RemoveDeadPlant();
        return true;
    }

    private void Harvest(bool spawnWorldItem)
    {
        CropData harvestedCrop = cropData;
        float qualityMultiplier = GetHarvestQualityMultiplier();
        if (InventoryManager.Instance != null && harvestedCrop != null)
        {
            if (spawnWorldItem)
            {
                bool spawned = InventoryManager.Instance.SpawnHarvestWorldItem(harvestedCrop, 1, qualityMultiplier);
                if (!spawned)
                    InventoryManager.Instance.AddHarvest(harvestedCrop, 1, qualityMultiplier);
            }
            else
            {
                InventoryManager.Instance.AddHarvest(harvestedCrop, 1, qualityMultiplier);
            }
        }

        if (harvestedCrop != null && ISPUManager.Instance != null)
            ISPUManager.Instance.ReduceISPU(harvestedCrop.ispuReductionPerHarvest);

        if (!spawnWorldItem)
            BGMController.PlayPickup(true);

        cropInstance = null;
        isTilled = true;
        if (cropRenderer != null)
            cropRenderer.sprite = null;
        RefreshSoilVisual();
        OnPlantPopulationChanged?.Invoke();
    }

    private float GetHarvestQualityMultiplier()
    {
        float ispu = ISPUManager.Instance != null ? ISPUManager.Instance.CurrentISPU : 0f;
        float quality = ispu <= 50f ? 1f
            : ispu <= 100f ? 0.95f
            : ispu < 200f ? 0.85f
            : ispu < 300f ? 0.65f
            : 0.4f;

        EnvironmentalEventData currentEvent = EnvironmentalEventManager.Instance != null
            ? EnvironmentalEventManager.Instance.CurrentEvent
            : null;
        if (currentEvent != null)
            quality *= Mathf.Clamp(currentEvent.plantGrowthMultiplier, 0.5f, 1.1f);

        if (hasCompost)
            quality += (1f - quality) * Mathf.Clamp01((fertilizerGrowthMultiplier - 1f) / 1.5f);

        return Mathf.Clamp(quality, 0.1f, 1f);
    }

    private void UpdateCropSprite()
    {
        if (cropRenderer == null || cropData == null) return;

        Sprite sprite = IsDead && cropData.deadSprite != null
            ? cropData.deadSprite
            : cropData.GetSprite(currentStage);
        cropRenderer.sprite = sprite;
        if (sprite == null)
            Debug.LogWarning($"[GridTile] Sprite stage {currentStage + 1} untuk {cropData.GetSeedName()} kosong.");
    }

    private void RefreshSoilVisual()
    {
        if (soilRenderer == null) return;

        if (isTilled)
        {
            if (isWatered && wetTilledSoilSprite != null)
                soilRenderer.sprite = wetTilledSoilSprite;
            else if (tilledSoilSprite != null)
                soilRenderer.sprite = tilledSoilSprite;
        }
        else if (originalSoilSprite != null)
        {
            soilRenderer.sprite = originalSoilSprite;
        }

        soilRenderer.color = isWatered && wetTilledSoilSprite == null
            ? wateredSoilColor
            : originalSoilColor;
    }

    private static bool IsPointerOverUI()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        PointerEventData pointerData = new PointerEventData(EventSystem.current) { position = Input.mousePosition };
        List<RaycastResult> results = new List<RaycastResult>();
        eventSystem.RaycastAll(pointerData, results);
        foreach (RaycastResult result in results)
        {
            if (result.module is GraphicRaycaster)
                return true;
        }

        return false;
    }
}