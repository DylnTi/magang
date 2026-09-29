using UnityEngine;

[System.Serializable]
public enum ToolType
{
    None,
    Hoe,
    WateringCan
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

    [HideInInspector] public CropData linkedHarvestCropData;
}