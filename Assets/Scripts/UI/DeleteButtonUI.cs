using UnityEngine.EventSystems;
using UnityEngine;

/// <summary>
/// Tempel di 1 tombol UI (misal ikon tempat sampah). Klik tombol ini akan menghapus
/// item yang SEDANG DI-HOVER mouse di Toolbar/Inventory. Kalau tidak ada yang
/// di-hover, tidak terjadi apa-apa (aman diklik kapan saja).
/// </summary>
public class DeleteButtonUI : MonoBehaviour
{
    [SerializeField] private KeyCode deleteShortcut = KeyCode.Delete;
    [SerializeField] private KeyCode alternateDeleteShortcut = KeyCode.Backspace;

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
        if (InventoryPanelUI.IsMainInventoryOpen
            && !IsTypingIntoInputField()
            && (Input.GetKeyDown(deleteShortcut) || Input.GetKeyDown(alternateDeleteShortcut)))
        {
            DeleteHoveredItem();
        }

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

        DeleteItem(target);
    }

    public void DeleteItem(InventoryItem item)
    {
        if (item != null && !item.IsTool)
        {
            item.Delete();
            return;
        }

        Debug.Log("Pilih atau arahkan item yang mau dihapus. Alat tidak bisa dihapus.");
    }

    public void DeleteStack(InventoryItem item)
    {
        if (item != null && !item.IsTool)
        {
            item.DeleteStack();
            return;
        }

        Debug.Log("Alat tidak bisa dihapus.");
    }

    private static bool IsTypingIntoInputField()
    {
        GameObject selectedObject = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;
        return selectedObject != null
            && (selectedObject.GetComponent<TMPro.TMP_InputField>() != null
                || selectedObject.GetComponent<UnityEngine.UI.InputField>() != null);
    }
}