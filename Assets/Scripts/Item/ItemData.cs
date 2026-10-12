using UnityEngine;

public enum ItemCategory
{
    Bibit,
    HasilPanen,
    Tools
}

[CreateAssetMenu(fileName = "NewItemData", menuName = "Inventory/Item Data")]
public class ItemData : ScriptableObject
{
    public string itemID;
    public string itemName;
    public Sprite icon;
    public ItemCategory category;
    public bool isStackable = true;
    public int maxStackSize = 99;
}