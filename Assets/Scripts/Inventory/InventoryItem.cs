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
    [HideInInspector] public Transform parentAfterDrag;

    private int _count = 1;
    public int count
    {
        get => _count;
        set
        {
            _count = value;
            RefreshCount();   // teks otomatis update tiap count berubah
        }
    }

    private CanvasGroup canvasGroup;

    /// <summary>Item yang lagi di-hover mouse SEKARANG. Dibaca tombol UI "Hapus" buat tau item mana yang mau dihapus.</summary>
    public static InventoryItem Hovered { get; private set; }
    public static InventoryItem Selected { get; private set; }

    private Outline slotSelectionOutline;

    public static void ClearSelection()
    {
        if (Selected == null) return;

        if (Selected.slotSelectionOutline != null)
        {
            Selected.slotSelectionOutline.enabled = false;
            Selected.slotSelectionOutline = null;
        }

        Selected = null;
    }

    private void Awake()
    {
        if (image == null) image = GetComponent<Image>();
        EnsureIconLayout();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (countText == null) countText = CreateCountText();
    }

    private void EnsureIconLayout()
    {
        Image hitAreaImage = GetComponent<Image>();
        if (hitAreaImage == null)
            hitAreaImage = gameObject.AddComponent<Image>();

        if (image == null) image = hitAreaImage;

        if (image == hitAreaImage)
        {
            Transform existingIcon = transform.Find("ItemIcon");
            Image existingIconImage = existingIcon != null ? existingIcon.GetComponent<Image>() : null;

            if (existingIconImage != null)
            {
                image = existingIconImage;
            }
            else
            {
                GameObject iconObject = new GameObject("ItemIcon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
                iconObject.transform.SetParent(transform, false);

                Image iconImage = iconObject.GetComponent<Image>();
                iconImage.sprite = hitAreaImage.sprite;
                iconImage.color = hitAreaImage.color;
                iconImage.material = hitAreaImage.material;
                iconImage.type = hitAreaImage.type;
                iconImage.preserveAspect = hitAreaImage.preserveAspect;
                iconImage.raycastTarget = false;
                image = iconImage;
            }
        }

        if (image != hitAreaImage)
        {
            hitAreaImage.sprite = null;
            hitAreaImage.color = Color.clear;
            hitAreaImage.raycastTarget = true;
        }

        image.raycastTarget = false;
        UpdateIconRectTransform();
    }

    private void UpdateIconRectTransform()
    {
        if (image == null) return;

        RectTransform iconRect = image.rectTransform;
        if (IsTool)
        {
            iconRect.anchorMin = Vector2.zero;
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = Vector2.zero;
            iconRect.offsetMax = Vector2.zero;
        }
        else
        {
            iconRect.anchorMin = new Vector2(0f, 1f / 3f);
            iconRect.anchorMax = Vector2.one;
            iconRect.offsetMin = new Vector2(4f, 4f);
            iconRect.offsetMax = new Vector2(-4f, -4f);
        }

        iconRect.localScale = Vector3.one;
    }

    private void OnEnable() => RefreshCount();
    private void Start() => RefreshCount();

    private TextMeshProUGUI CreateCountText()
    {
        GameObject go = new GameObject("CountText", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.2f, 0f);
        rt.anchorMax = new Vector2(0.8f, 1f / 3f);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 10;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.enableWordWrapping = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        tmp.color = Color.black;
        tmp.raycastTarget = false;

        return tmp;
    }

    public void InitializeItem(Item newItem)
    {
        item = newItem;
        UpdateIconRectTransform();
        if (image != null)
        {
            if (newItem != null && newItem.image != null)
            {
                image.sprite = newItem.image;
                image.color = Color.white;
                image.preserveAspect = true;
                image.enabled = true;
            }
            else
            {
                image.enabled = false;
            }
        }

        // Pastikan RectTransform item memenuhi slot dengan rapi dan presisi
        RectTransform rt = GetComponent<RectTransform>();
        if (rt != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = new Vector2(4f, 4f);
            rt.offsetMax = new Vector2(-4f, -4f);
            rt.localPosition = Vector3.zero;
            rt.localScale = Vector3.one;
        }

        RefreshCount();
    }

    public void InitialiseItem(Item newItem) => InitializeItem(newItem);

    public void RefreshCount()
    {
        if (countText == null) return;

        if (countText.font == null)
            countText.font = TMP_Settings.defaultFontAsset;

        RectTransform textRect = countText.rectTransform;
        textRect.anchorMin = new Vector2(0.05f, 0f);
        textRect.anchorMax = new Vector2(0.95f, 1f / 3f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        textRect.localScale = Vector3.one;
        textRect.SetAsLastSibling();   // selalu render di atas gambar item

        countText.alignment = TextAlignmentOptions.Center;
        countText.enableWordWrapping = false;
        countText.overflowMode = TextOverflowModes.Overflow;
        countText.fontSize = 16;
        countText.fontStyle = FontStyles.Bold;
        countText.color = Color.black;
        countText.outlineWidth = 0.25f;
        countText.outlineColor = Color.black;
        countText.raycastTarget = false;

        bool showCount = !IsTool && count > 0;
        countText.text = showCount ? count.ToString() : "";
        countText.gameObject.SetActive(showCount);
    }

    // --- HOVER (biar tombol UI "Hapus" tau item mana yang lagi ditunjuk) ---
    public void OnPointerEnter(PointerEventData eventData) => Hovered = this;

    public void OnPointerExit(PointerEventData eventData)
    {
        // sengaja dikosongkan - supaya sempat pindah mouse ke tombol Delete
    }

    private void OnDestroy()
    {
        if (Hovered == this) Hovered = null;
        if (Selected == this) Selected = null;
        if (slotSelectionOutline != null) slotSelectionOutline.enabled = false;
    }

    // --- KLIK KIRI = pilih jadi bibit/alat aktif ---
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
    /// Dipanggil DeleteButtonUI.cs. Kurangi 1 dari stack, hapus GameObject kalau habis.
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
            Destroy(gameObject);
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
        InventorySlot targetSlot = eventData.pointerEnter != null
            ? eventData.pointerEnter.GetComponentInParent<InventorySlot>()
            : null;

        canvasGroup.blocksRaycasts = true;

        if (targetSlot == null)
        {
            transform.SetParent(parentAfterDrag);
            ResetAfterDrag();
            return;
        }

        if (targetSlot.IsInsideMainInventory() && InventoryTabManager.Instance != null && !InventoryTabManager.Instance.IsAllTabActive)
        {
            Debug.Log($"[Inventory] Tidak bisa menaruh item di tab '{InventoryTabManager.Instance.CurrentCategory}'! Silakan taruh di tab Semua (All).");
            transform.SetParent(parentAfterDrag);
            ResetAfterDrag();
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
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(4f, 4f);
            rect.offsetMax = new Vector2(-4f, -4f);
            rect.localPosition = Vector3.zero;
            rect.localScale = Vector3.one;
        }
    }
}