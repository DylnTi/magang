using UnityEngine;

/// <summary>
/// Tempel di 1 tombol UI (misal ikon tempat sampah). Klik tombol ini akan menghapus
/// item yang SEDANG DI-HOVER mouse di Toolbar/Inventory. Kalau tidak ada yang
/// di-hover, tidak terjadi apa-apa (aman diklik kapan saja).
/// </summary>
public class DeleteButtonUI : MonoBehaviour
{
    private CanvasGroup canvasGroup;

    private void Awake()
    {
        Transform deleteButton = transform.Find("DeleteButton");
        if (deleteButton == null)
            deleteButton = transform.root.Find("UI/Samping/DeleteButton");

        if (deleteButton == null) return;

        canvasGroup = deleteButton.GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = deleteButton.gameObject.AddComponent<CanvasGroup>();
    }

    private void Update()
    {
        if (canvasGroup == null) return;

        InventoryItem target = InventoryItem.Selected != null
            ? InventoryItem.Selected
            : InventoryItem.Hovered;
        bool canDelete = target != null && !target.IsTool;

        canvasGroup.alpha = canDelete ? 1f : 0f;
        canvasGroup.interactable = canDelete;
        canvasGroup.blocksRaycasts = canDelete;
    }

    /// <summary>Dipanggil dari Button > On Click () di Inspector.</summary>
    public void DeleteHoveredItem()
    {
        InventoryItem target = InventoryItem.Selected != null
            ? InventoryItem.Selected
            : InventoryItem.Hovered;

        if (!TryDeleteItem(target))
        {
            Debug.Log("Arahkan mouse ke item yang mau dihapus dulu, baru klik tombol ini.");
        }
    }

    public bool TryDeleteItem(InventoryItem target)
    {
        if (target == null || target.IsTool) return false;

        target.Delete();
        return true;
    }
}