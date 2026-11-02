using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Satu petak di grid kebun (prefab di GridParent). Klik kiri (OnMouseDown) memicu aksi
/// berurutan: Tanam -> Siram -> Beri Kompos -> (tumbuh otomatis) -> Panen.
/// Butuh Collider2D di GameObject ini agar OnMouseDown terdeteksi.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class GridTile : MonoBehaviour
{
    [Header("Tanaman yang akan ditanam saat tile diklik pertama kali")]
    [Tooltip("Fallback jika SelectedCropToPlant belum diisi lewat UI pemilihan bibit")]
    [SerializeField] private CropData defaultCropToPlant;

    [Header("Referensi Visual")]
    [Tooltip("SpriteRenderer tanah, dipakai untuk efek meredup saat ISPU buruk")]
    [SerializeField] private SpriteRenderer soilRenderer;

    [Tooltip("Sprite tanah setelah dicangkul. Isi jika sudah memiliki sprite-nya.")]
    [SerializeField] private Sprite tilledSoilSprite;
    [Tooltip("Opsional. Jika kosong, kondisi basah ditampilkan dengan warna tanah yang lebih gelap.")]
    [SerializeField] private Sprite wetTilledSoilSprite;

    [Tooltip("SpriteRenderer terpisah untuk sprite tanaman")]
    [SerializeField] private SpriteRenderer cropRenderer;

    [Header("Jarak Interaksi")]
    [Tooltip("Jarak maksimal player ke pusat petak yang bisa dicangkul, ditanami, atau disiram.")]
    [SerializeField] private float interactionRange = 1.25f;

    [Tooltip("Warna tanah setelah disiram, dibuat lebih gelap dari warna normal.")]
    [SerializeField] private Color wateredSoilColor = new Color(0.55f, 0.42f, 0.34f, 1f);
    private Color originalSoilColor;

    // --- State tile saat ini ---
    private CropData cropData;
    private bool isPlanted;
    private bool isWatered;
    private bool hasCompost;
    private bool isTilled;
    private bool isWithered;
    private bool isDead;
    private int appliedFertilizerLevel;
    private float fertilizerGrowthMultiplier = 1f;
    private int currentStage;
    private float wateredDayProgress;
    private long dryPeriodStartedAtGameMinute;
    private bool hasDryPeriodStartTime;
    private Sprite originalSoilSprite;

    /// <summary>Diset dari UI pemilihan bibit (tombol "Tanam Jahe", dll) sebelum pemain klik tile.</summary>
    public static CropData SelectedCropToPlant;
    public static ToolType SelectedTool = ToolType.None;
    public static event Action<CropData> OnSelectedCropChanged;
    public static event Action<ToolType> OnSelectedToolChanged;
    public static event Action OnPlantPopulationChanged;
    public static event Action<CropData> OnCropPlanted;
    private static readonly HashSet<GridTile> ActiveTiles = new HashSet<GridTile>();

    public static void SelectCrop(CropData crop)
    {
        if (crop == null)
        {
            SelectTool(ToolType.None);
            return;
        }

        if (crop.toolType.IsTool())
        {
            Debug.Log($"{GetToolDisplayName(crop.toolType)} aktif");
            SelectTool(crop.toolType);
            return;
        }

        string name = crop.plantName ?? "";
        string normalized = name.Trim();

        if (normalized.Equals("Cangkul", StringComparison.OrdinalIgnoreCase))
        {
            Debug.Log("Cangkul aktif");
            SelectTool(ToolType.Hoe);
            return;
        }

        if (normalized.Equals("Penyiram", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("Watering Can", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("WateringCan", StringComparison.OrdinalIgnoreCase))
        {
            Debug.Log("Penyiram aktif");
            SelectTool(ToolType.WateringCan);
            return;
        }

        SelectedTool = ToolType.None;
        SelectedCropToPlant = crop;
        string cropName = crop.GetSeedName();
        Debug.Log($"Bibit aktif: {cropName}");
        OnSelectedCropChanged?.Invoke(crop);
    }

    public static void SelectTool(ToolType tool)
    {
        SelectedTool = tool;
        SelectedCropToPlant = null;
        OnSelectedCropChanged?.Invoke(null);
        OnSelectedToolChanged?.Invoke(tool);
    }

    /// <summary>Nama alat yang enak dibaca, dipakai UI (SelectedSeedUI) buat nampilin nama alat aktif.</summary>
    public static string GetToolDisplayName(ToolType tool)
    {
        return tool switch
        {
            ToolType.Hoe => "Cangkul",
            ToolType.WateringCan => "Penyiram",
            _ => ""
        };
    }

    public bool IsFullyGrown => isPlanted && !isDead && currentStage >= CropData.TotalStages - 1;
    public bool HasLivingPlant => isPlanted && cropData != null;
    public bool IsDead => isPlanted && (isDead || isWithered);

    public static int CountLivingPlants()
    {
        int count = 0;
        foreach (GridTile tile in FindObjectsByType<GridTile>())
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

    public float BeginNewDay()
    {
        if (!HasLivingPlant || isDead)
        {
            isWatered = false;
            RefreshSoilVisual();
            return 0;
        }

        bool missedWatering = !isWatered;
        float ispuIncrease = missedWatering ? cropData.ispuIncreaseWhenNotWatered : 0f;

        if (isWatered && !IsFullyGrown)
        {
            float soilMultiplier = hasCompost ? fertilizerGrowthMultiplier : 1f;
            float ispuMultiplier = hasCompost || ISPUManager.Instance == null
                ? 1f
                : ISPUManager.Instance.GetGrowthMultiplier(cropData.ispuSensitivity);
            float eventMultiplier = EnvironmentalEventManager.Instance != null
                ? EnvironmentalEventManager.Instance.CurrentGrowthMultiplier
                : 1f;
            wateredDayProgress += Mathf.Max(0.01f, soilMultiplier * ispuMultiplier * eventMultiplier);

            while (currentStage < CropData.TotalStages - 1
                && wateredDayProgress >= cropData.GetWateredDaysRequired(currentStage))
            {
                wateredDayProgress -= cropData.GetWateredDaysRequired(currentStage);
                currentStage++;
                Debug.Log($"[GridTile] Tanaman {cropData.plantName} di petak {name} tumbuh ke stage {currentStage + 1}/{CropData.TotalStages}.");
            }

            UpdateCropSprite();
        }

        isWatered = false;
        RefreshSoilVisual();
        return ispuIncrease;
    }

    public void WaterFromRain()
    {
        if (!isTilled || isDead) return;

        isWatered = true;
        StartDryPeriodTimer();
        RecoverFromWithering();
        RefreshSoilVisual();
    }

    private void Awake()
    {
        if (soilRenderer == null) soilRenderer = GetComponent<SpriteRenderer>();
        if (soilRenderer != null)
        {
            originalSoilColor = soilRenderer.color;
            originalSoilSprite = soilRenderer.sprite;
        }
    }

    public void SetUntilledSoilSprite(Sprite sprite)
    {
        if (sprite == null || soilRenderer == null) return;

        soilRenderer.sprite = sprite;
        originalSoilSprite = sprite;
    }

    private void OnEnable()
    {
        ActiveTiles.Add(this);
        ISPUManager.OnISPUChanged += HandleISPUChanged;
        GameTimeManager.OnTimeChanged += HandleTimeChanged;
        if (ISPUManager.Instance != null)
            HandleISPUChanged(ISPUManager.Instance.CurrentISPU, null);

        RefreshSoilVisual();
    }

    private void OnDisable()
    {
        ActiveTiles.Remove(this);
        ISPUManager.OnISPUChanged -= HandleISPUChanged;
        GameTimeManager.OnTimeChanged -= HandleTimeChanged;
    }

    // ---------------------------------------------------------------
    // INPUT PEMAIN
    // ---------------------------------------------------------------

    private void OnMouseDown()
    {
        if (IsPointerOverUI())
            return;

        Interact(true);
    }

    private static bool IsPointerOverUI()
    {
        EventSystem eventSystem = EventSystem.current;
        if (eventSystem == null) return false;

        PointerEventData pointerData = new PointerEventData(eventSystem)
        {
            position = Input.mousePosition
        };
        List<RaycastResult> raycastResults = new List<RaycastResult>();
        eventSystem.RaycastAll(pointerData, raycastResults);

        foreach (RaycastResult result in raycastResults)
        {
            if (result.module is GraphicRaycaster)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Jalankan aksi di tile ini (tanam/siram/cangkul/panen sesuai state & alat aktif).
    /// Bisa dipanggil dari klik mouse langsung atau tombol UI "Pakai".
    /// Tombol Pakai tidak boleh memanen; hasil panen diambil lewat WorldItem/Ambil.
    /// </summary>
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
            GridTile targetTile = cursor != null ? cursor.GetTargetTile() : null;

            if (targetTile != this)
            {
                Debug.Log($"[GridTile] Aksi alat hanya bisa dipakai pada petak di dalam kotak merah.");
                return;
            }
        }

        if (Player.Instance != null)
        {
            float distance = Vector2.Distance(Player.Instance.transform.position, transform.position);
            if (distance > interactionRange)
            {
                Debug.Log($"[GridTile] Petak {name} terlalu jauh. Dekati maksimal 1 petak untuk berinteraksi.");
                return;
            }
        }

        // Klik langsung memanen dan membuat WorldItem. Pakai/F tidak memanen.
        if (IsFullyGrown && allowHarvest)
        {
            Harvest(true);
            return;
        }

        if (IsFullyGrown)
        {
            Debug.Log("[GridTile] Tanaman matang. Klik tanaman untuk memanen, lalu tekan Ambil/I.");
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

        if (!isPlanted && isTilled)
        {
            PlantCrop();
        }
        else if (!isPlanted && !isTilled)
        {
            Debug.Log($"[GridTile] Petak {name} belum dicangkul, jadi belum bisa ditanami.");
        }
        else if (isPlanted && isWatered && !hasCompost)
        {
            TryApplyCompost();
        }
    }

    private void TillSoil()
    {
        if (isPlanted) return;
        isTilled = true;
        isWatered = EnvironmentalEventManager.Instance != null
            && EnvironmentalEventManager.Instance.CurrentEvent != null
            && EnvironmentalEventManager.Instance.CurrentEvent.watersAllPlants;
        if (isWatered)
            StartDryPeriodTimer();

        if (soilRenderer != null)
        {
            if (tilledSoilSprite != null)
                soilRenderer.sprite = tilledSoilSprite;
            else
                Debug.LogWarning($"[GridTile] Sprite petak tercangkul belum diisi pada {name}.");

            RefreshSoilVisual();
        }
        Debug.Log("Lahan sudah dicangkul.");
        SaveManager.SaveFarm();
    }

    private void PlantCrop()
    {
        CropData cropToPlant = SelectedCropToPlant != null ? SelectedCropToPlant : defaultCropToPlant;
        if (cropToPlant == null)
        {
            Debug.Log($"[GridTile] Petak {name} tidak ditanami: belum ada bibit yang dipilih.");
            return;
        }

        // Kalau InventoryManager ada, wajib punya stok bibit dulu sebelum bisa menanam
        if (InventoryManager.Instance != null)
        {
            if (!InventoryManager.Instance.TryUseSeed(cropToPlant))
            {
                Debug.Log($"[GridTile] Petak {name} tidak ditanami: stok {cropToPlant.GetSeedName()} habis.");
                return;
            }
        }

        cropData = cropToPlant;
        isPlanted = true;
        hasCompost = false;
        appliedFertilizerLevel = 0;
        fertilizerGrowthMultiplier = 1f;
        isWithered = false;
        isDead = ISPUManager.Instance != null && ISPUManager.Instance.CurrentISPU >= 300f;
        wateredDayProgress = 0f;
        StartDryPeriodTimer();
        currentStage = 0;

        UpdateCropSprite();
        OnPlantPopulationChanged?.Invoke();
        OnCropPlanted?.Invoke(cropToPlant);
        Debug.Log($"[GridTile] Bibit {cropToPlant.GetSeedName()} telah tertanam di petak {name}.");
        SaveManager.SaveFarm();
    }

    private void WaterCrop()
    {
        if (!isTilled)
        {
            Debug.Log($"[GridTile] Petak {name} belum dicangkul, jadi belum bisa disiram.");
            return;
        }

        if (isPlanted && isDead)
        {
            Debug.Log($"Tanaman di petak {name} sudah mati dan tidak dapat diselamatkan.");
            return;
        }

        if (isWatered)
        {
            Debug.Log($"Tanaman di petak {name} sudah disiram hari ini.");
            return;
        }

        isWatered = true;
        if (isPlanted)
            StartDryPeriodTimer();
        RefreshSoilVisual();
        if (Player.Instance != null)
            Player.Instance.PlayWateringAnimation();
        if (ISPUManager.Instance != null && cropData != null)
            ISPUManager.Instance.ReduceISPU(cropData.ispuReductionWhenWatered);
        if (isPlanted)
            RecoverFromWithering();
        Debug.Log(isPlanted
            ? $"[GridTile] Tanaman di petak {name} sudah disiram. Pertumbuhan dimulai."
            : $"[GridTile] Tanah di petak {name} sudah disiram.");
        SaveManager.SaveFarm();
    }

    private void TryApplyCompost()
    {
        if (!isPlanted || !isWatered) return;
        if (CompostBin.Instance == null) return;

        if (CompostBin.Instance.TryConsumeCompost(out int level, out float growthMultiplier))
        {
            hasCompost = true;
            appliedFertilizerLevel = level;
            fertilizerGrowthMultiplier = growthMultiplier;
            RefreshSoilVisual();
            SaveManager.SaveFarm();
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

        if ((EnvironmentalEventManager.Instance != null
                && EnvironmentalEventManager.Instance.IsChallengeFailed)
            || !IsFullyGrown || InventoryManager.Instance == null || cropData == null)
            return false;

        Harvest(false);
        return true;
    }

    private void RemoveDeadPlant()
    {
        if (!isPlanted || (!isDead && !isWithered)) return;

        cropData = null;
        isPlanted = false;
        isWatered = false;
        hasCompost = false;
        appliedFertilizerLevel = 0;
        fertilizerGrowthMultiplier = 1f;
        isWithered = false;
        isDead = false;
        hasDryPeriodStartTime = false;
        currentStage = 0;
        wateredDayProgress = 0f;

        if (cropRenderer != null)
            cropRenderer.sprite = null;

        if (soilRenderer != null)
        {
            soilRenderer.sprite = isTilled && tilledSoilSprite != null
                ? tilledSoilSprite
                : originalSoilSprite;
            soilRenderer.color = originalSoilColor;
        }

        OnPlantPopulationChanged?.Invoke();
        SaveManager.SaveFarm();
    }

    public bool TryConvertDeadPlantToCompost()
    {
        if (!IsDead)
            return false;

        RemoveDeadPlant();
        return true;
    }

    private void Harvest(bool spawnWorldItem)
    {
        float qualityMultiplier = GetHarvestQualityMultiplier();
        if (InventoryManager.Instance != null && cropData != null)
        {
            if (spawnWorldItem)
            {
                bool spawnedForPickup = InventoryManager.Instance.SpawnHarvestWorldItem(cropData, 1, qualityMultiplier);
                if (!spawnedForPickup)
                    InventoryManager.Instance.AddHarvest(cropData, 1, qualityMultiplier);
            }
            else
            {
                InventoryManager.Instance.AddHarvest(cropData, 1, qualityMultiplier);
            }
        }

        cropData = null;
        isPlanted = false;
        isWatered = false;
        hasCompost = false;
        appliedFertilizerLevel = 0;
        fertilizerGrowthMultiplier = 1f;
        isWithered = false;
        isDead = false;
        hasDryPeriodStartTime = false;
        isTilled = true;
        currentStage = 0;
        wateredDayProgress = 0f;

        if (cropRenderer != null) cropRenderer.sprite = null;
        RefreshSoilVisual();

        OnPlantPopulationChanged?.Invoke();
        SaveManager.SaveFarm();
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

    // ---------------------------------------------------------------
    // PERTUMBUHAN
    // ---------------------------------------------------------------

    private void UpdateCropSprite()
    {
        if (cropRenderer == null)
        {
            Debug.LogWarning($"[GridTile] Petak {name} tidak punya Crop Renderer.");
            return;
        }

        if (cropData == null) return;

        Sprite sprite = (isWithered || isDead) && cropData.deadSprite != null
            ? cropData.deadSprite
            : cropData.GetSprite(currentStage);
        cropRenderer.sprite = sprite;

        if (sprite == null)
        {
            Debug.LogWarning($"[GridTile] Sprite stage {currentStage + 1} untuk {cropData.GetSeedName()} kosong.");
        }
    }

    // ---------------------------------------------------------------
    // EFEK VISUAL POLUSI
    // ---------------------------------------------------------------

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

    public FarmTileSaveData CaptureSaveData()
    {
        Vector3 position = transform.position;
        FarmTileSaveData data = new FarmTileSaveData
        {
            positionX = Mathf.RoundToInt(position.x * 1000f),
            positionY = Mathf.RoundToInt(position.y * 1000f),
            soil = new SoilData
            {
                isTilled = isTilled,
                isWatered = isWatered,
                hasCrop = isPlanted,
                isHarvestable = IsFullyGrown
            }
        };

        if (isPlanted && cropData != null)
        {
            data.crop = new CropInstance
            {
                cropId = cropData.GetStableId(),
                stage = currentStage,
                wateredDayProgress = wateredDayProgress,
                isDead = isDead,
                isWithered = isWithered,
                hasCompost = hasCompost,
                appliedFertilizerLevel = appliedFertilizerLevel,
                fertilizerGrowthMultiplier = fertilizerGrowthMultiplier,
                dryPeriodStartedAtGameMinute = dryPeriodStartedAtGameMinute,
                hasDryPeriodStartTime = hasDryPeriodStartTime
            };
        }

        return data;
    }

    public void RestoreSaveData(FarmTileSaveData data)
    {
        if (data == null || data.soil == null) return;

        isTilled = data.soil.isTilled;
        isWatered = data.soil.isWatered;
        if (data.crop != null)
        {
            cropData = SaveManager.ResolveCropData(data.crop.cropId);
            if (cropData != null)
            {
                isPlanted = true;
                currentStage = Mathf.Clamp(data.crop.stage, 0, CropData.TotalStages - 1);
                wateredDayProgress = Mathf.Max(0f, data.crop.wateredDayProgress);
                isDead = data.crop.isDead;
                isWithered = data.crop.isWithered;
                hasCompost = data.crop.hasCompost;
                appliedFertilizerLevel = data.crop.appliedFertilizerLevel;
                fertilizerGrowthMultiplier = Mathf.Max(1f, data.crop.fertilizerGrowthMultiplier);
                dryPeriodStartedAtGameMinute = data.crop.dryPeriodStartedAtGameMinute;
                hasDryPeriodStartTime = data.crop.hasDryPeriodStartTime;
                UpdateCropSprite();
            }
            else
            {
                Debug.LogWarning($"[GridTile] CropData dengan ID '{data.crop.cropId}' tidak ditemukan saat load.");
            }
        }

        RefreshSoilVisual();
    }

    private void RecoverFromWithering()
    {
        if (isDead) return;

        if (!isWithered) return;

        isWithered = false;
        UpdateCropSprite();
    }

    private void StartDryPeriodTimer()
    {
        if (GameTimeManager.Instance == null)
        {
            hasDryPeriodStartTime = false;
            return;
        }

        dryPeriodStartedAtGameMinute = GetGameTimeMinute(
            GameTimeManager.Instance.CurrentDay,
            GameTimeManager.Instance.CurrentHour,
            GameTimeManager.Instance.CurrentMinute);
        hasDryPeriodStartTime = true;
    }

    private void HandleTimeChanged(int day, int hour, int minute)
    {
        if (!HasLivingPlant || isDead || cropData == null)
            return;

        long currentGameMinute = GetGameTimeMinute(day, hour, minute);
        if (!hasDryPeriodStartTime)
        {
            dryPeriodStartedAtGameMinute = currentGameMinute;
            hasDryPeriodStartTime = true;
            return;
        }

        float limitInHours = Mathf.Max(0.01f, cropData.unwateredTimeLimit);
        if (cropData.unwateredTimeUnit == UnwateredTimeUnit.Days)
            limitInHours *= 24f;

        long limitInMinutes = Mathf.CeilToInt(limitInHours * 60f);
        if (currentGameMinute - dryPeriodStartedAtGameMinute < limitInMinutes)
            return;

        isWatered = false;
        RefreshSoilVisual();
        isWithered = true;
        isDead = true;
        UpdateCropSprite();
        OnPlantPopulationChanged?.Invoke();
        EnvironmentalEventManager.Instance?.FailChallenge(
            $"{cropData.plantName} layu dan mati karena tidak disiram selama {cropData.unwateredTimeLimit:0.##} " +
            $"{(cropData.unwateredTimeUnit == UnwateredTimeUnit.Days ? "hari" : "jam")}.");
        SaveManager.SaveFarm();
    }

    private static long GetGameTimeMinute(int day, int hour, int minute)
    {
        return ((long)day - 1) * 24 * 60 + hour * 60L + minute;
    }

    private void HandleISPUChanged(float value, string status)
    {
        if (value >= 300f && HasLivingPlant && !isDead)
        {
            isDead = true;
            UpdateCropSprite();
            OnPlantPopulationChanged?.Invoke();
            SaveManager.SaveFarm();
        }
    }
}