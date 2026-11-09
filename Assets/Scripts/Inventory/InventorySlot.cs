using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour, IDropHandler, IPointerClickHandler
{
    private void Awake()
    {
        Image slotBackground = GetComponent<Image>();
        if (slotBackground != null)
        {
            if (IsInsideMainInventory())
            {
                slotBackground.color = Color.white;
                slotBackground.raycastTarget = true;

                Outline outline = GetComponent<Outline>();
                if (outline != null) outline.enabled = false;
            }
            else
            {
                slotBackground.raycastTarget = true;
            }
        }
    }

    public bool IsInsideMainInventory()
    {
        for (Transform current = transform.parent; current != null; current = current.parent)
        {
            if (current.name == "Main Inventory" ||
                current.name.StartsWith("Group-MainInventory") ||
                current.name.StartsWith("Grup-MainInventory") ||
                current.name.Contains("PanelBackground") ||
                current.name.Contains("InventoryMenu"))
                return true;
        }

        return false;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (IsInsideMainInventory() && InventoryTabManager.Instance != null && !InventoryTabManager.Instance.IsAllTabActive)
        {
            Debug.Log($"[Inventory] Tidak bisa menaruh item di tab '{InventoryTabManager.Instance.CurrentCategory}'! Silakan taruh di tab Semua (All).");
            return;
        }

        GameObject dropped = eventData.pointerDrag;
        InventoryItem draggableItem = dropped != null ? dropped.GetComponent<InventoryItem>() : null;
        InventoryItem existingItem = GetComponentInChildren<InventoryItem>();

        if (draggableItem != null && (existingItem == null || existingItem.item == null))
        {
            draggableItem.parentAfterDrag = transform;
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        InventoryItem slotItem = GetComponentInChildren<InventoryItem>();
        if (slotItem == null || slotItem.item == null)
        {
            InventoryItem.ClearSelection();
            GridTile.SelectCrop(null);
            InventoryPanelUI.SelectEmptySlot(transform.GetSiblingIndex());
        }
    }
}