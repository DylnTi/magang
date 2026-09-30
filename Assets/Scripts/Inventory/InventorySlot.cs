using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public class InventorySlot : MonoBehaviour, IDropHandler
{
    private void Awake()
    {
        if (!IsInsideMainInventory()) return;

        Image slotBackground = GetComponent<Image>();
        if (slotBackground != null)
            slotBackground.color = new Color(1f, 1f, 1f, 0f);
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