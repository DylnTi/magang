using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

/// <summary>
/// Tempel di tiap slot Toolbar (bareng ToolbarSeedSlot ATAU ToolbarToolSlot).
/// Drag 1 slot ke slot lain buat NUKER posisi & isinya (bukan pindah stok/jumlah,
/// karena slot di sini sifatnya 1 slot = 1 jenis tetap, bukan tumpukan item).
/// </summary>
[RequireComponent(typeof(Image))]
public class ToolbarSlotDrag : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IDropHandler
{
    private Image icon;
    private CanvasGroup canvasGroup;

    // Nyimpen slot mana yang lagi di-drag, dibaca slot TUJUAN saat OnDrop
    private static ToolbarSlotDrag currentlyDragged;

    private void Awake()
    {
        icon = GetComponent<Image>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        currentlyDragged = this;
        InventoryPanelUI.ClearEmptySlotSelection();

        ToolbarToolSlot toolSlot = GetComponent<ToolbarToolSlot>();
        if (toolSlot != null)
        {
            toolSlot.SelectThisToolForDrag();
        }
        else
        {
            ToolbarSeedSlot seedSlot = GetComponent<ToolbarSeedSlot>();
            if (seedSlot != null)
                seedSlot.SelectThisSeedForDrag();
        }

        canvasGroup.blocksRaycasts = false; // biar OnDrop di slot lain kedeteksi
        canvasGroup.alpha = 0.5f; // efek visual lagi di-drag
    }

    public void OnDrag(PointerEventData eventData)
    {
        // Sengaja dibiarkan kosong: slot TIDAK ikut nempel ke kursor (beda dari drag item biasa),
        // cuma butuh feedback transparan tadi biar kelihatan "lagi dipegang".
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = true;
        canvasGroup.alpha = 1f;
        currentlyDragged = null;
    }

    public void OnDrop(PointerEventData eventData)
    {
        if (currentlyDragged == null || currentlyDragged == this) return;
        SwapWith(currentlyDragged);
    }

    private void SwapWith(ToolbarSlotDrag other)
    {
        // Tukar tampilan icon dulu (berlaku buat semua kombinasi slot)
        (icon.sprite, other.icon.sprite) = (other.icon.sprite, icon.sprite);

        // Tukar data CropData kalau dua-duanya slot bibit
        ToolbarSeedSlot mySeed = GetComponent<ToolbarSeedSlot>();
        ToolbarSeedSlot otherSeed = other.GetComponent<ToolbarSeedSlot>();
        if (mySeed != null && otherSeed != null)
        {
            (mySeed.Crop, otherSeed.Crop) = (otherSeed.Crop, mySeed.Crop);
            return;
        }

        // Tukar data ToolType kalau dua-duanya slot alat
        ToolbarToolSlot myTool = GetComponent<ToolbarToolSlot>();
        ToolbarToolSlot otherTool = other.GetComponent<ToolbarToolSlot>();
        if (myTool != null && otherTool != null)
        {
            (myTool.Tool, otherTool.Tool) = (otherTool.Tool, myTool.Tool);
        }

        // Kalau 1 slot bibit & 1 slot alat ketuker, icon-nya tetap ketuker (di atas),
        // tapi fungsinya TIDAK ikut ketuker (sengaja disederhanakan, jarang kepake kasus ini).
    }
}