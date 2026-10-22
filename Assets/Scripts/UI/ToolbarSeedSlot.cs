using UnityEngine;
using UnityEngine.UI;

public class ToolbarSeedSlot : MonoBehaviour
{
    [SerializeField] private CropData crop;

    /// <summary>Akses publik ke crop slot ini, dipakai ToolbarSlotDrag buat nuker isi slot.</summary>
    public CropData Crop
    {
        get => crop;
        set => crop = value;
    }

    private void Awake()
    {
        if (GetComponent<ToolbarToolSlot>() != null)
            return;

        Button button = GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(SelectThisSeed);
    }

    public void SelectThisSeed()
    {
        if (GetComponent<ToolbarToolSlot>() != null)
            return;

        InventoryItem inventoryItem = GetComponentInChildren<InventoryItem>();
        CropData selectedCrop = inventoryItem != null && inventoryItem.item != null
            ? inventoryItem.item.linkedCropData
            : crop;

        if (selectedCrop == null)
        {
            InventoryItem.ClearSelection();
            GridTile.SelectCrop(null);
            return;
        }

        bool isAlreadySelected = GridTile.SelectedTool == ToolType.None
            && GridTile.SelectedCropToPlant == selectedCrop;
        if (isAlreadySelected)
        {
            InventoryItem.ClearSelection();
            GridTile.SelectCrop(null);
        }
        else
        {
            if (inventoryItem != null && inventoryItem.item != null)
                inventoryItem.SelectForDelete();
            else
                InventoryItem.ClearSelection();
            GridTile.SelectCrop(selectedCrop);
        }
    }
}