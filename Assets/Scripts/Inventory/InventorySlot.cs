using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour, IPointerClickHandler
{
    private static readonly Color SelectedOutlineColor = new Color(1f, 0.85f, 0.2f, 1f);
    private static InventorySlot selectedSlot;
    private Outline outline;

    private void Awake()
    {
        outline = GetComponent<Outline>();
        if (outline != null)
            outline.enabled = false;

        Image slotBackground = GetComponent<Image>();
        if (slotBackground != null)
        {
            if (IsInsideMainInventory())
            {
                slotBackground.color = Color.white;
                slotBackground.raycastTarget = true;
            }
            else
            {
                slotBackground.raycastTarget = true;
            }
        }
    }

    public void SetSelected(bool selected)
    {
        if (!selected)
        {
            if (selectedSlot == this)
                selectedSlot = null;
            if (outline != null)
                outline.enabled = false;
            return;
        }

        if (selectedSlot != null && selectedSlot != this)
            selectedSlot.SetSelected(false);

        selectedSlot = this;

        if (outline == null)
        {
            outline = gameObject.AddComponent<Outline>();
        }

        outline.effectColor = SelectedOutlineColor;
        outline.effectDistance = new Vector2(3f, 3f);
        outline.enabled = true;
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

    public void OnPointerClick(PointerEventData eventData)
    {
        InventoryItem slotItem = GetComponentInChildren<InventoryItem>();
        if (slotItem == null || slotItem.item == null)
        {
            InventoryItem.ClearSelection();
            GridTile.SelectCrop(null);
            SetSelected(true);
            InventoryPanelUI.SelectEmptySlot(transform.GetSiblingIndex());
        }
    }
}