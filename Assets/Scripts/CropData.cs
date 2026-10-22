using UnityEngine;
using UnityEngine.Serialization;

public enum UnwateredTimeUnit
{
    Hours,
    Days
}

/// <summary>
/// Data satu jenis tanaman TOGA. Buat lewat: klik kanan Project -> Create -> Berkebun TOGA -> Crop Data.
/// </summary>
[CreateAssetMenu(fileName = "NewCropData", menuName = "Berkebun TOGA/Crop Data")]
public class CropData : ScriptableObject
{
    [Header("Jenis Data")]
    [Tooltip("None untuk bibit tanaman. Pilih alat jika asset CropData ini dipakai sebagai alat.")]
    public ToolType toolType = ToolType.None;

    [Header("Info Tanaman")]
    public string plantName;
    public string seedName;
    public string harvestName;

    [Header("Ekonomi")]
    [Min(0)] public int seedPrice = 5;
    [Min(0)] public int harvestPrice = 10;
    [Min(0)] public int toolSellPrice = 0;

    [Header("Pertumbuhan")]
    [Tooltip("Waktu (detik) tanaman untuk naik satu stage pertumbuhan")]
    public float growthDuration = 20f;

    [Range(0f, 1f)]
    [Tooltip("0 = tidak terpengaruh ISPU, 1 = paling terdampak polusi udara")]
    public float ispuSensitivity = 0.5f;

    [Header("Perubahan ISPU")]
    [Min(0)] public float ispuReductionWhenWatered = 2f;
    [Min(0)] public float ispuIncreaseWhenNotWatered = 3f;

    [Header("Ketahanan Tanpa Air")]
    [Min(0.01f)]
    [Tooltip("Lama tanaman dapat bertahan tanpa disiram sebelum mati. Waktu mengikuti jam dalam game.")]
    public float unwateredTimeLimit = 1f;
    public UnwateredTimeUnit unwateredTimeUnit = UnwateredTimeUnit.Days;
    [Min(1)]
    [Tooltip("Jumlah maksimal penyiraman manual untuk tanaman ini dalam satu hari game.")]
    public int maxWateringsPerDay = 3;

    [Header("Sprite per Stage (di atas tanah)")]
    public Sprite spriteStage1;  // bibit / baru ditanam
    public Sprite spriteStage2;
    public Sprite spriteStage3; // tumbuh
    public Sprite spriteHarvest; // siap panen (masih di tile)
    [FormerlySerializedAs("witheredSprite")]
    public Sprite deadSprite;

    [Header("Icon Inventory")]
    [Tooltip("Icon khusus bibit yang ditampilkan di inventory dan toolbar.")]
    [FormerlySerializedAs("inventoryIcon")]
    public Sprite seedInventoryIcon;
    [Tooltip("Icon khusus hasil panen yang ditampilkan di inventory dan toolbar.")]
    public Sprite harvestInventoryIcon;

    [Header("Icon Alat")]
    [Tooltip("Khusus CropData alat. Isi gambar cangkul/penyiram yang tampil di toolbar.")]
    public Sprite toolIcon;

    /// <summary>Total stage pertumbuhan: 4 (Stage1, Stage2, Stage3, Harvest).</summary>
    public const int TotalStages = 4;

    public string GetSeedName()
    {
        return string.IsNullOrWhiteSpace(seedName) ? plantName + " (Bibit)" : seedName;
    }

    public string GetHarvestName()
    {
        return string.IsNullOrWhiteSpace(harvestName) ? plantName : harvestName;
    }

    public Sprite GetSeedInventoryIcon()
    {
        return seedInventoryIcon != null
            ? seedInventoryIcon
            : spriteStage1 != null
                ? spriteStage1
                : spriteHarvest;
    }

    public Sprite GetHarvestInventoryIcon()
    {
        return harvestInventoryIcon != null
            ? harvestInventoryIcon
            : spriteHarvest != null
                ? spriteHarvest
                : spriteStage1;
    }

    public Sprite GetToolInventoryIcon()
    {
        return toolIcon != null ? toolIcon : harvestInventoryIcon;
    }

    /// <summary>Ambil sprite berdasarkan index stage (0=bibit, 1=stage2, 2=stage3, 3=siap panen).</summary>
    public Sprite GetSprite(int stage)
    {
        return stage switch
        {
            0 => spriteStage1,
            1 => spriteStage2,
            2 => spriteStage3,
            _ => spriteHarvest
        };
    }
}