using UnityEngine;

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
    [Min(1)] public int sellPrice = 10;
    [Min(0)] public int seedPrice = 5;
    [Min(0)] public int unlockPrice = 100;

    [Header("Dampak Lingkungan")]
    [Min(0)] public int ispuReductionOnPlant = 1;

    [Header("Pertumbuhan")]
    [Tooltip("Waktu (detik) tanaman untuk naik satu stage pertumbuhan")]
    public float growthDuration = 20f;

    [Range(0f, 1f)]
    [Tooltip("0 = tidak terpengaruh ISPU, 1 = paling terdampak polusi udara")]
    public float ispuSensitivity = 0.5f;

    [Header("Sprite per Stage (di atas tanah)")]
    public Sprite spriteStage1;  // bibit / baru ditanam
    public Sprite spriteStage2;
    public Sprite spriteStage3; // tumbuh
    public Sprite spriteHarvest; // siap panen (masih di tile)

    [Header("Icon Hasil Panen (buat di Inventory/Toolbar)")]
    [Tooltip("Sprite kecil TANPA background tanah, dipakai buat tampilan icon di kotak inventory. Beda dari spriteHarvest (yang masih nempel di tile).")]
    public Sprite inventoryIcon;

    [Header("Icon Inventory Bibit")]
    [Tooltip("Icon bibit khusus untuk slot inventory benih. Jika kosong, gunakan Sprite Stage 1.")]
    public Sprite seedInventoryIcon;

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