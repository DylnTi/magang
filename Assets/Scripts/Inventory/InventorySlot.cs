using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour, IDropHandler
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

    private bool IsInsideMainInventory()
    {
        for (Transform current = transform.parent; current != null; current = current.parent)
        {
            if (current.name == "Main Inventory" || current.name.StartsWith("Group-MainInventory"))
                return true;
        }

        return false;
    }

    public void OnDrop(PointerEventData eventData)
    {
        GameObject dropped = eventData.pointerDrag;
        InventoryItem draggableItem = dropped.GetComponent<InventoryItem>();

        // Lepas item ke slot jika slot masih kosong
        if (transform.childCount == 0 && draggableItem != null)
        {
            draggableItem.parentAfterDrag = transform;
        }
    }
}