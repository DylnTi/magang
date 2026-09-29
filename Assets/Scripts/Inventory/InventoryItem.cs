using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

public class InventoryItem : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    [Header("UI References")]
    public Image image;
    public TextMeshProUGUI countText;

    [HideInInspector] public Item item;
    [HideInInspector] public int count = 1;
    [HideInInspector] public Transform parentAfterDrag;

    private CanvasGroup canvasGroup;

    /// <summary>Item yang lagi di-hover mouse SEKARANG. Dibaca tombol UI "Hapus" buat tau item mana yang mau dihapus.</summary>
    public static InventoryItem Hovered { get; private set; }
    public static InventoryItem Selected { get; private set; }

    private Outline slotSelectionOutline;

    private void Awake()
    {
        if (image == null) image = GetComponent<Image>();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (countText == null) countText = CreateCountText();
    }

    private TextMeshProUGUI CreateCountText()
{
    GameObject go = new GameObject("CountText", typeof(RectTransform), typeof(TextMeshProUGUI));
    go.transform.SetParent(transform, false);

    RectTransform rt = go.GetComponent<RectTransform>();
    // Anchor diposisikan di BAWAH TENGAH slot
    rt.anchorMin = new Vector2(0.2f, 0f);
    rt.anchorMax = new Vector2(0.8f, 0.4f);
    rt.offsetMin = Vector2.zero;
    rt.offsetMax = Vector2.zero;

    TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
    tmp.fontSize = 10;
    tmp.alignment = TextAlignmentOptions.Bottom; // Rata bawah-tengah
    tmp.enableWordWrapping = false;              // Cegah angka 10 jadi menurun/terpotong
    tmp.overflowMode = TextOverflowModes.Overflow; // Bebas melebar sejajar
    tmp.color = Color.white;
    tmp.raycastTarget = false;

    return tmp;
}

public void InitializeItem(Item newItem)
{
    item = newItem;
    if (image != null && newItem != null) image.sprite = newItem.image;
    RefreshCount();
}

public void InitialiseItem(Item newItem) => InitializeItem(newItem);

    public void RefreshCount()
    {
        if (countText == null) return;

        RectTransform textRect = countText.rectTransform;
        // Area bawah-tengah selebar slot agar angka tidak melebar keluar.
        textRect.anchorMin = new Vector2(0.4f, -0.1f);
        textRect.anchorMax = new Vector2(0.6f, 0f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        countText.alignment = TextAlignmentOptions.Bottom;
        countText.enableWordWrapping = false;
        countText.overflowMode = TextOverflowModes.Overflow;
        countText.fontSize = 12;
        countText.fontStyle = FontStyles.Bold;
        countText.color = Color.black;
        countText.outlineWidth = 0.1f;
        countText.outlineColor = Color.white;
        countText.raycastTarget = false;
        countText.text = count.ToString();
        countText.gameObject.SetActive(count > 0);
    }

    // --- HOVER (biar tombol UI "Hapus" tau item mana yang lagi ditunjuk) ---
    // Sengaja TIDAK di-reset ke null saat OnPointerExit, supaya kamu sempat pindah mouse
    // ke tombol Delete tanpa kehilangan "item yang lagi ditunjuk".
    public void OnPointerEnter(PointerEventData eventData) => Hovered = this;

    public void OnPointerExit(PointerEventData eventData)
    {
        // sengaja dikosongkan - lihat komentar di atas
    }

    private void OnDestroy()
    {
        // Jaga-jaga: kalau item ini hilang lewat cara lain (misal habis kepake buat nanam),
        // pastikan Hovered gak nunjuk ke objek yang udah gak ada.
        if (Hovered == this) Hovered = null;
        if (Selected == this) Selected = null;
        if (slotSelectionOutline != null) slotSelectionOutline.enabled = false;
    }

    // --- KLIK KIRI = pilih jadi bibit/alat aktif (kalau item ini memang bibit) ---
    public void OnPointerClick(PointerEventData eventData)
    {
        if (item == null) return;

        SelectForDelete();

        if (item.toolType != ToolType.None)
        {
            GridTile.SelectTool(item.toolType);
            return;
        }

        if (item.linkedCropData == null) return;

        GridTile.SelectCrop(item.linkedCropData);
    }

    public void SelectForDelete()
    {
        if (Selected != null && Selected != this && Selected.slotSelectionOutline != null)
            Selected.slotSelectionOutline.enabled = false;

        Selected = this;

        InventorySlot slot = GetComponentInParent<InventorySlot>();
        if (slot == null) return;

        Image slotImage = slot.GetComponent<Image>();
        if (slotImage == null) return;

        slotSelectionOutline = slot.GetComponent<Outline>();
        if (slotSelectionOutline == null) slotSelectionOutline = slot.gameObject.AddComponent<Outline>();
        slotSelectionOutline.effectColor = new Color(1f, 0.85f, 0.2f, 1f);
        slotSelectionOutline.effectDistance = new Vector2(3f, 3f);
        slotSelectionOutline.enabled = true;
    }

    public bool IsTool => item != null && item.toolType != ToolType.None;

    /// <summary>
    /// Dipanggil DeleteButtonUI.cs (tombol UI khusus hapus) - bukan dari klik kanan atau keyboard.
    /// Kurangi 1 dari stack, hapus GameObject total kalau habis.
    /// </summary>
    public void Delete()
    {
        if (IsTool)
        {
            Debug.Log("[Inventory] Alat tidak bisa dihapus dari inventory.");
            return;
        }

        count--;
        if (Hovered == this) Hovered = null;
        if (Selected == this) Selected = null;
        if (slotSelectionOutline != null) slotSelectionOutline.enabled = false;

        if (count <= 0)
        {
            Destroy(gameObject);
        }
        else
        {
            RefreshCount();
        }
    }

    // --- DRAG AND DROP LOGIC ---
    public void OnBeginDrag(PointerEventData eventData)
    {
        canvasGroup.blocksRaycasts = false;

        parentAfterDrag = transform.parent;
        transform.SetParent(transform.root, true);
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        transform.position = Input.mousePosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // Cari target saat item masih tidak memblokir raycast.
        InventorySlot targetSlot = eventData.pointerEnter != null
            ? eventData.pointerEnter.GetComponentInParent<InventorySlot>()
            : null;

        canvasGroup.blocksRaycasts = true;

        if (targetSlot == null)
        {
            // Item selalu kembali ke slot asal. Item tidak boleh keluar inventory
            // lewat drag; penghapusan hanya melalui tombol Delete.
            transform.SetParent(parentAfterDrag);

            RectTransform returnedRect = GetComponent<RectTransform>();
            if (returnedRect != null)
            {
                returnedRect.anchoredPosition = Vector2.zero;
                returnedRect.localScale = Vector3.one;
            }

            return;
        }

        InventoryItem existingItem = targetSlot.GetComponentInChildren<InventoryItem>();
        if (existingItem != null && existingItem != this)
        {
            if (existingItem.item == null)
                Destroy(existingItem.gameObject);
            else
            {
                transform.SetParent(parentAfterDrag);
                ResetAfterDrag();
                return;
            }
        }

        transform.SetParent(targetSlot.transform);
        parentAfterDrag = targetSlot.transform;
        ResetAfterDrag();
    }

    private void ResetAfterDrag()
    {
        RectTransform rect = GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchoredPosition = Vector2.zero;
            rect.localScale = Vector3.one;
        }
    }
}