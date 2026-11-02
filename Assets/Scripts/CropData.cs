using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Data satu jenis tanaman TOGA. Buat lewat: klik kanan Project -> Create -> Berkebun TOGA -> Crop Data.
/// </summary>
[CreateAssetMenu(fileName = "NewCropData", menuName = "Berkebun TOGA/Crop Data")]
public class CropData : ScriptableObject
{
    [Header("Jenis Data")]
    [Tooltip("Pilih Pupuk untuk data pupuk, atau jenis alat jika asset ini dipakai sebagai alat.")]
    public ToolType toolType = ToolType.None;
    [Range(0, 3), Tooltip("Kualitas pupuk: 1, 2, atau 3. Gunakan 0 untuk crop biasa.")]
    public int fertilizerLevel;

    [Header("Info Tanaman")]
    public string plantName;
    public string seedName;
    public string harvestName;

    [Header("Ekonomi")]
    [Min(0)] public int seedPrice = 5;
    [Min(0)] public int harvestPrice = 10;
    [Min(0)] public int toolSellPrice = 0;
    [Min(0)] public int fertilizerBuyPrice = 0;
    [Min(0)] public int fertilizerSellPrice = 0;

    [Header("Pertumbuhan")]
    [Tooltip("Durasi tiap transisi dalam jam game. Growth berjalan selama tanah basah.")]
    [FormerlySerializedAs("stageDurations")]
    public int[] stageDurationsHours = { 1, 2, 2 };

    [Min(0f)]
    [Tooltip("Pengali ISPU efektif tanaman. Contoh: 0.5 berarti setengah dari ISPU global.")]
    public float ispuSensitivity = 0.5f;

    [Min(0)]
    [Tooltip("Tanaman mati saat ISPU efektif melewati toleransi ini.")]
    public int ispuTolerance = 300;

    [Header("Perubahan ISPU")]
    [Min(0), Tooltip("Pengurangan ISPU global sekali per hari jika tanaman disiram.")]
    [FormerlySerializedAs("ispuReductionWhenWatered")]
    public float ispuReductionPerWater = 1f;
    [Min(0), Tooltip("Kenaikan ISPU global sekali per hari jika tanaman tidak disiram.")]
    [FormerlySerializedAs("ispuIncreaseWhenNotWatered")]
    public float ispuIncreasePerDryDay = 3f;
    [Min(0), Tooltip("Pengurangan ISPU global ketika tanaman ini dipanen.")]
    public float ispuReductionPerHarvest;

    [Header("Ketahanan Tanpa Air")]
    [Min(1), Tooltip("Lama tanah tetap basah setelah disiram, dalam jam game.")]
    public int soilWetDurationHours = 2;
    [Min(0), FormerlySerializedAs("maxDryDays")]
    [Tooltip("Tanaman layu setelah tanah kering selama jumlah jam game ini.")]
    public int maxDryHours = 2;

    [Header("Sprite per Stage (di atas tanah)")]
    public Sprite spriteStage1;  // bibit / baru ditanam
    public Sprite spriteStage2;
    public Sprite spriteStage3; // tumbuh
    public Sprite spriteMature;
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

    public int StageCount => Mathf.Max(2, (stageDurationsHours != null ? stageDurationsHours.Length : 0) + 1);
    public int HarvestStage => StageCount - 1;

    public int GetStageDurationHours(int stage)
    {
        if (stageDurationsHours == null || stage < 0 || stage >= stageDurationsHours.Length)
            return 1;

        return Mathf.Max(1, stageDurationsHours[stage]);
    }

    public bool IsFertilizerProduct => toolType == ToolType.Pupuk;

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

    /// <summary>Ambil sprite berdasarkan index stage; stage terakhir selalu sprite panen.</summary>
    public Sprite GetSprite(int stage)
    {
        if (stage >= HarvestStage)
            return spriteHarvest;

        return stage switch
        {
            0 => spriteStage1,
            1 => spriteStage2,
            2 => spriteStage3,
            _ => spriteMature != null ? spriteMature : spriteStage3
        };
    }
}