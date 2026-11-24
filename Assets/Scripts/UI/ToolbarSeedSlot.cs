using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class ToolbarSeedSlot : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IBeginDragHandler
{
    [SerializeField] private CropData crop;
    private int suppressClickFrame = -1;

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
        if (Time.frameCount == suppressClickFrame)
            return;

        SelectSeed(true);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        suppressClickFrame = -1;
        SelectSeed(false);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        suppressClickFrame = Time.frameCount;
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        SelectSeed(false);
    }

    public void SelectThisSeedForDrag()
    {
        SelectSeed(false);
    }

    private void SelectSeed(bool toggleIfAlreadySelected)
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
            if (!toggleIfAlreadySelected)
                InventoryPanelUI.SelectEmptySlot(transform.GetSiblingIndex());
            return;
        }

        bool isAlreadySelected = GridTile.SelectedTool == ToolType.None
            && GridTile.SelectedCropToPlant == selectedCrop;
        if (isAlreadySelected && toggleIfAlreadySelected)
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