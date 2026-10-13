using System;
using UnityEngine;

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

    [Tooltip("SpriteRenderer terpisah untuk sprite tanaman")]
    [SerializeField] private SpriteRenderer cropRenderer;

    [Header("Jarak Interaksi")]
    [Tooltip("Jarak maksimal player ke pusat petak yang bisa dicangkul, ditanami, atau disiram.")]
    [SerializeField] private float interactionRange = 1.25f;

    [Tooltip("Warna tanah setelah tanaman disiram.")]
    [SerializeField] private Color wateredSoilColor = new Color(0.81f, 0.65f, 0.53f, 1f);
    private Color originalSoilColor;

    // --- State tile saat ini ---
    private CropData cropData;
    private bool isPlanted;
    private bool isWatered;
    private bool hasCompost;
    private bool isTilled;
    private int currentStage;
    private float growthTimer;
    private Sprite originalSoilSprite;

    /// <summary>Diset dari UI pemilihan bibit (tombol "Tanam Jahe", dll) sebelum pemain klik tile.</summary>
    public static CropData SelectedCropToPlant;
    public static ToolType SelectedTool = ToolType.None;
    public static event Action<CropData> OnSelectedCropChanged;
    public static event Action<ToolType> OnSelectedToolChanged;

    public static void SelectCrop(CropData crop)
    {
        if (crop == null)
        {
            SelectedTool = ToolType.None;
            SelectedCropToPlant = null;
            OnSelectedCropChanged?.Invoke(null);
            OnSelectedToolChanged?.Invoke(ToolType.None);
            return;
        }

        if (crop.toolType != ToolType.None)
        {
            SelectedTool = crop.toolType;
            SelectedCropToPlant = null;
            Debug.Log($"{GetToolDisplayName(crop.toolType)} aktif");
            OnSelectedToolChanged?.Invoke(crop.toolType);
            return;
        }

        string name = crop.plantName ?? "";
        string normalized = name.Trim();

        if (normalized.Equals("Cangkul", StringComparison.OrdinalIgnoreCase))
        {
            SelectedTool = ToolType.Hoe;
            SelectedCropToPlant = null;
            Debug.Log("Cangkul aktif");
            OnSelectedToolChanged?.Invoke(ToolType.Hoe);
            return;
        }

        if (normalized.Equals("Penyiram", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("Penyiram", StringComparison.OrdinalIgnoreCase)
            || normalized.Equals("WateringCan", StringComparison.OrdinalIgnoreCase))
        {
            SelectedTool = ToolType.WateringCan;
            SelectedCropToPlant = null;
            Debug.Log("Penyiram aktif");
            OnSelectedToolChanged?.Invoke(ToolType.WateringCan);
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

    public bool IsFullyGrown => isPlanted && currentStage >= CropData.TotalStages - 1;
    public bool HasLivingPlant => isPlanted && cropData != null;

    public int BeginNewDay()
    {
        if (!HasLivingPlant)
        {
            isWatered = false;
            RefreshSoilVisual();
            return 0;
        }

        int ispuIncrease = isWatered ? 0 : cropData.ispuIncreaseWhenNotWatered;
        isWatered = false;
        RefreshSoilVisual();
        return ispuIncrease;
    }

    public void WaterFromRain()
    {
        if (!isTilled) return;

        isWatered = true;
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
        RefreshSoilVisual();
    }

    private void OnDisable()
    {
    }

    // ---------------------------------------------------------------
    // INPUT PEMAIN
    // ---------------------------------------------------------------

    private void OnMouseDown()
    {
        if (UnityEngine.EventSystems.EventSystem.current != null
            && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject())
            return;

        Interact(true);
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
        else if (isPlanted && !isWatered && !hasCompost)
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

        if (soilRenderer != null)
        {
            if (tilledSoilSprite != null)
                soilRenderer.sprite = tilledSoilSprite;
            else
                Debug.LogWarning($"[GridTile] Sprite petak tercangkul belum diisi pada {name}.");

            RefreshSoilVisual();
        }
        Debug.Log("Lahan sudah dicangkul.");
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
        currentStage = 0;
        growthTimer = 0f;

        UpdateCropSprite();
        Debug.Log($"[GridTile] Bibit {cropToPlant.GetSeedName()} telah tertanam di petak {name}.");
    }

    private void WaterCrop()
    {
        if (!isPlanted)
        {
            Debug.Log($"[GridTile] Petak {name} belum memiliki tanaman untuk disiram.");
            return;
        }

        if (isWatered)
        {
            Debug.Log($"[GridTile] Tanaman di petak {name} sudah disiram.");
            return;
        }

        isWatered = true;
        RefreshSoilVisual();
        if (Player.Instance != null)
            Player.Instance.PlayWateringAnimation();
        if (ISPUManager.Instance != null && cropData != null)
            ISPUManager.Instance.ReduceISPU(cropData.ispuReductionWhenWatered);
        Debug.Log($"[GridTile] Tanaman di petak {name} sudah disiram. Pertumbuhan dimulai.");
    }

    private void TryApplyCompost()
    {
        if (!isPlanted || !isWatered) return;
        if (CompostBin.Instance == null) return;

        if (CompostBin.Instance.TryConsumeCompost())
        {
            hasCompost = true;
            RefreshSoilVisual();
        }
    }

    public bool TryHarvestToInventory()
    {
        if (!IsFullyGrown || InventoryManager.Instance == null || cropData == null)
            return false;

        Harvest(false);
        return true;
    }

    private void Harvest(bool spawnWorldItem)
    {
        CropData harvestedCrop = cropData;

        if (InventoryManager.Instance != null && cropData != null)
        {
            if (spawnWorldItem)
            {
                bool spawnedForPickup = InventoryManager.Instance.SpawnHarvestWorldItem(cropData, 1);
                if (!spawnedForPickup)
                    InventoryManager.Instance.AddHarvest(cropData, 1);
            }
            else
            {
                InventoryManager.Instance.AddHarvest(cropData, 1);
            }
        }

        if (ISPUManager.Instance != null && harvestedCrop != null)
            ISPUManager.Instance.ReduceISPU(harvestedCrop.ispuReductionOnHarvest);

        cropData = null;
        isPlanted = false;
        isWatered = false;
        hasCompost = false;
        isTilled = true;
        currentStage = 0;
        growthTimer = 0f;

        if (cropRenderer != null) cropRenderer.sprite = null;
        if (soilRenderer != null)
        {
            soilRenderer.sprite = originalSoilSprite;
            soilRenderer.color = originalSoilColor;
        }
    }

    // ---------------------------------------------------------------
    // PERTUMBUHAN
    // ---------------------------------------------------------------

    private void Update()
    {
        if (!isPlanted || !isWatered || IsFullyGrown) return;

        float baseSpeed = 1f;
        float soilMultiplier = hasCompost ? 1.5f : 1.0f;

        // Kompos = kebal ISPU tinggi -> multiplier dipaksa 1 (normal), tidak kena penalti polusi
        float ispuMultiplier = hasCompost || ISPUManager.Instance == null
            ? 1f
            : ISPUManager.Instance.GetGrowthMultiplier(cropData.ispuSensitivity);

        float eventMultiplier = EnvironmentalEventManager.Instance != null
            ? EnvironmentalEventManager.Instance.CurrentGrowthMultiplier
            : 1f;

        // Growth Speed = Base * Kompos * ISPU * Event
        float growthSpeed = baseSpeed * soilMultiplier * ispuMultiplier * eventMultiplier;

        growthTimer += Time.deltaTime * growthSpeed;
        if (growthTimer >= cropData.growthDuration)
        {
            growthTimer = 0f;
            currentStage = Mathf.Min(currentStage + 1, CropData.TotalStages - 1);
            UpdateCropSprite();
            Debug.Log($"[GridTile] Tanaman {cropData.plantName} di petak {name} tumbuh ke stage {currentStage + 1}/{CropData.TotalStages}.");
        }
    }

    private void UpdateCropSprite()
    {
        if (cropRenderer == null)
        {
            Debug.LogWarning($"[GridTile] Petak {name} tidak punya Crop Renderer.");
            return;
        }

        if (cropData == null) return;

        Sprite sprite = cropData.GetSprite(currentStage);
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

        soilRenderer.color = isWatered ? wateredSoilColor : originalSoilColor;
    }
}