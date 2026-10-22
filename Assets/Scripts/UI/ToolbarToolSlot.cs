using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Slot Toolbar untuk ALAT (Cangkul = ToolType.Hoe, Penyiram = ToolType.WateringCan),
/// beda dari ToolbarSeedSlot yang khusus buat bibit tanaman (CropData).
/// Pasang di slot Toolbar yang mewakili alat, bukan tanaman.
/// </summary>
public class ToolbarToolSlot : MonoBehaviour
{
    [Tooltip("Pilih alat apa yang diwakili slot ini: Hoe = Cangkul, WateringCan = penyiram")]
    [SerializeField] private ToolType tool;

    /// <summary>Akses publik ke tool slot ini, dipakai ToolbarSlotDrag buat nuker isi slot.</summary>
    public ToolType Tool
    {
        get => tool;
        set => tool = value;
    }

    private void Awake()
    {
        Button button = GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(SelectThisTool);
    }

    /// <summary>Dipanggil dari Button OnClick() di Inspector.</summary>
    public void SelectThisTool()
    {
        InventoryItem inventoryItem = GetComponentInChildren<InventoryItem>();
        ToolType selectedTool = tool;
        if (inventoryItem != null && inventoryItem.item != null)
        {
            Item item = inventoryItem.item;
            if (item.linkedToolCropData != null)
                selectedTool = item.linkedToolCropData.toolType;
            else if (item.toolType != ToolType.None)
                selectedTool = item.toolType;
        }

        if (GridTile.SelectedTool == selectedTool)
        {
            InventoryItem.ClearSelection();
            GridTile.SelectTool(ToolType.None);
            return;
        }

        if (inventoryItem != null && inventoryItem.item != null)
            inventoryItem.SelectForDelete();
        else
            InventoryItem.ClearSelection();

        GridTile.SelectTool(selectedTool);
    }
}