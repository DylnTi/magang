using UnityEngine;

[System.Serializable]
public enum ToolType
{
    None,
    Hoe,
    WateringCan,
    Pupuk
}

public static class ToolTypeExtensions
{
    public static bool IsTool(this ToolType type)
    {
        return type == ToolType.Hoe || type == ToolType.WateringCan;
    }
}

[CreateAssetMenu(fileName = "New Item", menuName = "Scriptable Objects/Item")]
public class Item : ScriptableObject
{
    [Header("Item Info")]
    public string itemName;
    public Sprite image;
    public bool isStackable;
    public int maxStack = 64;

    [Header("Alat")]
    public ToolType toolType = ToolType.None;

    [Header("Khusus Bibit (kosongkan kalau bukan bibit)")]
    [Tooltip("Kalau diisi, item ini adalah bibit. Diklik (bukan di-drag) buat pilih jadi bibit aktif ditanam.")]
    public CropData linkedCropData;

    [Header("Khusus Pupuk dari CropData")]
    public CropData linkedFertilizerCropData;

    [Header("Khusus Alat dari CropData")]
    public CropData linkedToolCropData;

    [Header("Khusus Pupuk")]
    [Min(0), Tooltip("0 untuk item biasa, 1-3 untuk level pupuk.")]
    public int fertilizerLevel;
    [Min(1f), Tooltip("Pengali kecepatan tumbuh tanaman saat pupuk ini dipakai.")]
    public float fertilizerGrowthMultiplier = 1f;

}