using System;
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
    public static event Action<InventoryItem> OnSelectionChanged;

    private Outline slotSelectionOutline;
    private InventorySlot selectedInventorySlot;

    public static void ClearSelection()
    {
        if (Selected == null) return;

        Selected.SetSlotSelected(false);

        Selected = null;
        OnSelectionChanged?.Invoke(null);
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

    private void OnEnable()
    {
        RefreshItemIcon();
        RefreshCount();
    }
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
        RefreshItemIcon();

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

    private void RefreshItemIcon()
    {
        if (image == null)
            return;

        Sprite icon = item != null ? item.image : null;
        if (item != null && item.linkedCropData != null)
        {
            CropData seedCrop = item.linkedCropData;
            icon = seedCrop.GetSeedInventoryIcon();
        }
        else if (item != null && item.toolType == ToolType.None
            && InventoryManager.Instance != null
            && InventoryManager.Instance.TryGetHarvestCrop(item, out CropData harvestCrop))
        {
            icon = harvestCrop.GetHarvestInventoryIcon();
        }

        image.sprite = icon;
        image.enabled = icon != null;
        if (icon != null)
        {
            image.color = Color.white;
            image.preserveAspect = true;
        }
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
        if (Selected == this)
        {
            SetSlotSelected(false);
            Selected = null;
            OnSelectionChanged?.Invoke(null);
        }
    }

    // --- KLIK KIRI = pilih jadi bibit/alat aktif ---
    public void OnPointerClick(PointerEventData eventData)
    {
        if (item == null) return;
        InventoryPanelUI.ClearEmptySlotSelection();
        BGMController.PlayInventorySelect();

        ToolbarToolSlot toolbarTool = GetComponentInParent<ToolbarToolSlot>();
        if (toolbarTool != null)
        {
            toolbarTool.SelectThisTool();
            return;
        }

        ToolbarSeedSlot toolbarSeed = GetComponentInParent<ToolbarSeedSlot>();
        if (toolbarSeed != null)
        {
            toolbarSeed.SelectThisSeed();
            return;
        }

        ToolType itemTool = item.toolType.IsTool()
            ? item.toolType
            : item.linkedToolCropData != null && item.linkedToolCropData.toolType.IsTool()
                ? item.linkedToolCropData.toolType
                : ToolType.None;
        if (itemTool != ToolType.None)
        {
            if (GridTile.SelectedTool == itemTool)
            {
                ClearSelection();
                GridTile.SelectTool(ToolType.None);
            }
            else
            {
                SelectForDelete();
                GridTile.SelectTool(itemTool);
            }
            return;
        }

        if (item.linkedCropData == null)
        {
            if (Selected == this)
                ClearSelection();
            else
                SelectForDelete();
            GridTile.SelectCrop(null);
            return;
        }

        bool isAlreadySelected = GridTile.SelectedTool == ToolType.None
            && GridTile.SelectedCropToPlant == item.linkedCropData;
        if (isAlreadySelected)
        {
            ClearSelection();
            GridTile.SelectCrop(null);
        }
        else
        {
            SelectForDelete();
            GridTile.SelectCrop(item.linkedCropData);
        }
    }

    public void SelectForDelete()
    {
        if (Selected != null && Selected != this)
            Selected.SetSlotSelected(false);

        Selected = this;
        OnSelectionChanged?.Invoke(this);

        SetSlotSelected(true);
    }

    private void SetSlotSelected(bool selected)
    {
        if (selected)
        {
            InventorySlot slot = GetComponentInParent<InventorySlot>();
            if (slot == null) return;

            selectedInventorySlot = slot;
            slot.SetSelected(selected);
            slotSelectionOutline = slot.GetComponent<Outline>();
        }
        else
        {
            InventorySlot slot = selectedInventorySlot != null
                ? selectedInventorySlot
                : GetComponentInParent<InventorySlot>();
            if (slot != null)
                slot.SetSelected(false);
            else if (slotSelectionOutline != null)
                slotSelectionOutline.enabled = false;

            selectedInventorySlot = null;
            slotSelectionOutline = null;
        }
    }

    public bool IsTool => item != null
        && (item.toolType.IsTool()
            || (item.linkedToolCropData != null && item.linkedToolCropData.toolType.IsTool()));

    public bool IsToolsCategoryItem => IsTool
        || (item != null && item.linkedFertilizerCropData != null
            && item.linkedFertilizerCropData.IsFertilizerProduct);

    /// <summary>
    /// Dipanggil DeleteButtonUI.cs. Kurangi 1 dari stack, hapus GameObject kalau habis.
    /// </summary>
    public void Delete()
    {
        DeleteAmount(1);
    }

    public void DeleteStack()
    {
        DeleteAmount(count);
    }

    private void DeleteAmount(int amount)
    {
        if (IsTool)
        {
            Debug.Log("[Inventory] Alat tidak bisa dihapus dari inventory.");
            return;
        }

        count = Mathf.Max(0, count - Mathf.Max(0, amount));
        if (count > 0)
        {
            RefreshCount();
            return;
        }

        if (Hovered == this)
            Hovered = null;
        if (Selected == this)
        {
            SetSlotSelected(false);
            Selected = null;
            OnSelectionChanged?.Invoke(null);
        }

        if (count <= 0)
            Destroy(gameObject);
    }

    // --- DRAG AND DROP LOGIC ---
    public void OnBeginDrag(PointerEventData eventData)
    {
        ToolbarToolSlot toolbarTool = GetComponentInParent<ToolbarToolSlot>();
        if (toolbarTool != null)
        {
            toolbarTool.SelectThisToolForDrag();
        }
        else
        {
            ToolbarSeedSlot toolbarSeed = GetComponentInParent<ToolbarSeedSlot>();
            if (toolbarSeed != null)
                toolbarSeed.SelectThisSeedForDrag();
        }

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
        bool wasSelected = this == Selected;
        DeleteButtonUI trashTarget = eventData.pointerEnter != null
            ? eventData.pointerEnter.GetComponentInParent<DeleteButtonUI>()
            : null;

        canvasGroup.blocksRaycasts = true;

        if (trashTarget != null)
        {
            transform.SetParent(parentAfterDrag, false);
            ResetAfterDrag();
            trashTarget.DeleteStack(this);
            return;
        }

        InventorySlot targetSlot = eventData.pointerEnter != null
            ? eventData.pointerEnter.GetComponentInParent<InventorySlot>()
            : null;

        InventorySlot sourceSlot = parentAfterDrag != null
            ? parentAfterDrag.GetComponent<InventorySlot>()
            : null;

        if (targetSlot == null || targetSlot == sourceSlot)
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
            else if (sourceSlot == null)
            {
                transform.SetParent(parentAfterDrag);
                ResetAfterDrag();
                return;
            }
            else
            {
                existingItem.PrepareForMove();
                existingItem.transform.SetParent(sourceSlot.transform, false);
                existingItem.parentAfterDrag = sourceSlot.transform;
                existingItem.ResetAfterDrag();

                if (existingItem == Selected)
                    existingItem.SelectForDelete();
            }
        }

        PrepareForMove();
        transform.SetParent(targetSlot.transform);
        parentAfterDrag = targetSlot.transform;
        ResetAfterDrag();
        BGMController.PlayItemPlace();
        if (wasSelected)
            SelectForDelete();
    }

    private void PrepareForMove()
    {
        if (this == Selected)
            SetSlotSelected(false);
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