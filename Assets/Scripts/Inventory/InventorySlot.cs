using UnityEngine;
using UnityEngine.EventSystems;
using TMPro;

public class InventorySlot : MonoBehaviour, IDropHandler
{
    [Header("UI Component (Opsional untuk Tab System)")]
    [SerializeField] private Image itemIcon;
    [SerializeField] private TextMeshProUGUI countText;

    private ItemData currentItemData;
    private int currentQuantity;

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
            if (current.name == "Main Inventory" || current.name.StartsWith("Group-MainInventory") || current.name.StartsWith("Grup-MainInventory"))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Update tampilan slot dengan data item & jumlah (Support Tab System)
    /// </summary>
    public void UpdateSlot(ItemData item, int amount)
    {
        currentItemData = item;
        currentQuantity = amount;

        if (itemIcon == null)
            itemIcon = transform.Find("ItemIcon")?.GetComponent<Image>();

        if (countText == null)
            countText = transform.Find("CountText")?.GetComponent<TextMeshProUGUI>();

        if (item != null && amount > 0)
        {
            if (itemIcon != null)
            {
                itemIcon.sprite = item.icon;
                itemIcon.enabled = true;
                itemIcon.preserveAspect = true;
            }

            if (countText != null)
            {
                countText.text = amount > 1 ? amount.ToString() : "";
                countText.enabled = amount > 1;
            }
        }
        else
        {
            ClearSlotData();
        }
    }

    public void ClearSlotData()
    {
        currentItemData = null;
        currentQuantity = 0;

        if (itemIcon != null)
        {
            itemIcon.sprite = null;
            itemIcon.enabled = false;
        }

        if (countText != null)
        {
            countText.text = "";
            countText.enabled = false;
        }
    }

    public void OnDrop(PointerEventData eventData)
    {
        GameObject dropped = eventData.pointerDrag;
        InventoryItem draggableItem = dropped?.GetComponent<InventoryItem>();

        // Lepas item ke slot jika slot masih kosong
        if (transform.childCount == 0 && draggableItem != null)
        {
            draggableItem.parentAfterDrag = transform;
        }
    }
}