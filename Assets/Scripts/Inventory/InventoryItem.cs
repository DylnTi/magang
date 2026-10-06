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

    public static event Action<string> OnSelectedHarvestNameChanged;

    [HideInInspector] public Item item;
    [HideInInspector] public int count = 1;
    [HideInInspector] public Transform parentAfterDrag;

    private CanvasGroup canvasGroup;
    private Vector2 dragSize;

    /// <summary>Item yang lagi di-hover mouse SEKARANG. Dibaca tombol UI "Hapus" buat tau item mana yang mau dihapus.</summary>
    public static InventoryItem Hovered { get; private set; }
    public static InventoryItem Selected { get; private set; }

    private Outline slotSelectionOutline;
    private Image selectionImage;
    private Color selectionImageOriginalColor;

    private void Awake()
    {
        if (image == null) image = GetComponent<Image>();
        ConfigureIconRect();
        canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();

        if (countText == null) countText = GetComponentInChildren<TextMeshProUGUI>(true);
        if (countText == null) countText = CreateCountText();
        else ApplyCountTextStyle(countText);

        RefreshCount();
    }

    private TextMeshProUGUI CreateCountText()
    {
        GameObject go = new GameObject("CountText", typeof(RectTransform), typeof(TextMeshProUGUI));
        go.transform.SetParent(transform, false);

        TextMeshProUGUI tmp = go.GetComponent<TextMeshProUGUI>();
        ApplyCountTextStyle(tmp);
        return tmp;
    }

    private void ApplyCountTextStyle(TextMeshProUGUI targetText)
    {
        if (targetText == null) return;

        if (targetText.font == null)
            targetText.font = TMP_Settings.defaultFontAsset;

        RectTransform textRect = targetText.rectTransform;
        // Sepertiga bawah seluruh slot disediakan untuk jumlah item.
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = new Vector2(1f, 1f / 6f);
        textRect.pivot = new Vector2(0.5f, 0f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        textRect.localScale = new Vector3(0.8f, 2f, 1f);

        targetText.alignment = TextAlignmentOptions.Center;
        targetText.enableWordWrapping = false;
        targetText.overflowMode = TextOverflowModes.Overflow;
        targetText.fontSize = GetCountFontSize();
        targetText.fontStyle = FontStyles.Bold;
        targetText.color = Color.black;
        targetText.outlineWidth = 0.1f;
        targetText.outlineColor = Color.white;
        targetText.raycastTarget = false;
    }

public void InitializeItem(Item newItem)
{
    item = newItem;
        if (image == null) image = GetComponent<Image>();
        ConfigureIconRect();
        if (image != null && newItem != null)
            image.sprite = ResolveItemSprite(newItem);
    RefreshCount();
}

    private void ConfigureIconRect()
    {
        if (image == null) return;

        RectTransform itemRect = transform as RectTransform;
        if (itemRect != null)
        {
            itemRect.anchorMin = Vector2.zero;
            itemRect.anchorMax = Vector2.one;
            itemRect.offsetMin = Vector2.zero;
            itemRect.offsetMax = Vector2.zero;
        }

        if (image.transform == transform)
        {
            Image hitTarget = image;
            GameObject iconObject = new GameObject("ItemIcon", typeof(RectTransform), typeof(Image));
            iconObject.transform.SetParent(transform, false);
            image = iconObject.GetComponent<Image>();
            image.sprite = hitTarget.sprite;
            image.color = hitTarget.color;

            hitTarget.sprite = null;
            hitTarget.color = new Color(1f, 1f, 1f, 0f);
            hitTarget.raycastTarget = true;
        }

        RectTransform iconRect = image.rectTransform;
        iconRect.anchorMin = IsTool ? Vector2.zero : new Vector2(0f, 1f / 3f);
        iconRect.anchorMax = Vector2.one;
        iconRect.offsetMin = Vector2.zero;
        iconRect.offsetMax = Vector2.zero;
        image.preserveAspect = false;
        image.type = Image.Type.Simple;
        image.raycastTarget = false;
    }

    private Sprite ResolveItemSprite(Item sourceItem)
    {
        if (sourceItem.image != null) return sourceItem.image;

        CropData[] crops = Resources.FindObjectsOfTypeAll<CropData>();
        foreach (CropData crop in crops)
        {
            if (crop == null) continue;

            if (sourceItem.toolType != ToolType.None && crop.toolType == sourceItem.toolType)
                return crop.toolIcon != null ? crop.toolIcon : crop.inventoryIcon;

            bool isMatchingCrop = sourceItem.linkedCropData == crop
                || sourceItem.itemName == crop.plantName
                || sourceItem.itemName == crop.GetHarvestName()
                || sourceItem.itemName == crop.GetSeedName();
            if (!isMatchingCrop) continue;

            if (sourceItem.linkedCropData == crop)
                return crop.spriteStage1 != null ? crop.spriteStage1 : crop.inventoryIcon;

            return crop.inventoryIcon != null ? crop.inventoryIcon : crop.spriteHarvest;
        }

        return null;
    }

public void InitialiseItem(Item newItem) => InitializeItem(newItem);

    public void RefreshCount()
    {
        if (countText == null) return;

        RectTransform textRect = countText.rectTransform;
        // Sepertiga bawah seluruh slot disediakan untuk jumlah item.
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = new Vector2(1f, 1f / 6f);
        textRect.pivot = new Vector2(0.5f, 0f);
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;
        textRect.localScale = new Vector3(0.8f, 2f, 1f);

        countText.alignment = TextAlignmentOptions.Center;
        countText.enableWordWrapping = false;
        countText.overflowMode = TextOverflowModes.Overflow;
        countText.fontSize = GetCountFontSize();
        countText.fontStyle = FontStyles.Bold;
        countText.color = Color.black;
        countText.outlineWidth = 0.1f;
        countText.outlineColor = Color.white;
        countText.raycastTarget = false;
        bool showCount = item != null && count > 0 && !IsTool;
        countText.text = showCount ? count.ToString() : string.Empty;
        countText.gameObject.SetActive(showCount);
    }

    private float GetCountFontSize()
    {
        for (Transform current = transform.parent; current != null; current = current.parent)
        {
            if (current.name == "Main Inventory" || current.name.StartsWith("Group-MainInventory"))
                return 12f;
        }

        return 18f;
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
        if (Selected == this)
            ClearSelection();
    }

    // --- KLIK KIRI = pilih jadi bibit/alat aktif (kalau item ini memang bibit) ---
    public void OnPointerClick(PointerEventData eventData)
    {
        if (item == null)
        {
            ClearSelection();
            return;
        }

        if (Selected == this)
        {
            ClearSelection();
            return;
        }

        SelectForDelete();
        string harvestName = item.linkedHarvestCropData != null
            ? item.linkedHarvestCropData.GetHarvestName()
            : string.Empty;
        OnSelectedHarvestNameChanged?.Invoke(harvestName);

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
        if (Selected != null && Selected != this)
            Selected.SetSelectionVisual(false);

        Selected = this;
        SetSelectionVisual(true);
    }

    public static void ClearSelection()
    {
        if (Selected != null)
            Selected.SetSelectionVisual(false);

        Selected = null;
        OnSelectedHarvestNameChanged?.Invoke(string.Empty);
        GridTile.SelectCrop(null);
    }

    private void SetSelectionVisual(bool selected)
    {
        InventorySlot slot = GetComponentInParent<InventorySlot>();
        if (slot == null) return;

        if (selected)
        {
            selectionImage = slot.GetComponent<Image>();
            if (selectionImage != null)
            {
                selectionImageOriginalColor = selectionImage.color;
                selectionImage.color = Color.Lerp(selectionImageOriginalColor, new Color(1f, 0.75f, 0.1f, 1f), 0.4f);
            }

            slotSelectionOutline = slot.GetComponent<Outline>();
            if (slotSelectionOutline == null) slotSelectionOutline = slot.gameObject.AddComponent<Outline>();
            slotSelectionOutline.effectColor = new Color(1f, 0.8f, 0.1f, 1f);
            slotSelectionOutline.effectDistance = new Vector2(4f, 4f);
            slotSelectionOutline.enabled = true;
            return;
        }

        if (slotSelectionOutline != null)
            slotSelectionOutline.enabled = false;
        if (selectionImage != null)
            selectionImage.color = selectionImageOriginalColor;
        selectionImage = null;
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
        if (Selected == this)
            ClearSelection();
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
        ClearSelection();
        canvasGroup.blocksRaycasts = false;

        parentAfterDrag = transform.parent;
        RectTransform rect = GetComponent<RectTransform>();
        dragSize = rect.rect.size;
        transform.SetParent(transform.root, true);
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.sizeDelta = dragSize;
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        transform.position = Input.mousePosition;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        DeleteButtonUI deleteTarget = eventData.pointerEnter != null
            ? eventData.pointerEnter.GetComponentInParent<DeleteButtonUI>()
            : null;
        canvasGroup.blocksRaycasts = true;

        if (deleteTarget != null && deleteTarget.TryDeleteItem(this))
        {
            if (this != null)
            {
                transform.SetParent(parentAfterDrag, false);
                ResetAfterDrag();
            }

            return;
        }

        // Cari target saat item masih tidak memblokir raycast.
        InventorySlot targetSlot = eventData.pointerEnter != null
            ? eventData.pointerEnter.GetComponentInParent<InventorySlot>()
            : null;

        if (targetSlot == null)
        {
            // Item selalu kembali ke slot asal. Item tidak boleh keluar inventory
            // lewat drag; penghapusan hanya melalui tombol Delete.
            transform.SetParent(parentAfterDrag, false);
            ResetAfterDrag();
            return;
        }

        InventoryItem existingItem = targetSlot.GetComponentInChildren<InventoryItem>();
        if (existingItem != null && existingItem != this)
        {
            if (existingItem.item == null)
            {
                Destroy(existingItem.gameObject);
            }
            else if (CanMergeWith(existingItem))
            {
                int availableSpace = existingItem.item.maxStack - existingItem.count;
                int movedCount = Mathf.Min(count, Mathf.Max(0, availableSpace));
                existingItem.count += movedCount;
                existingItem.RefreshCount();
                count -= movedCount;

                if (count <= 0)
                {
                    Destroy(gameObject);
                    return;
                }

                transform.SetParent(parentAfterDrag, false);
                ResetAfterDrag();
                return;
            }
            else
            {
                Transform sourceSlot = parentAfterDrag;
                existingItem.transform.SetParent(sourceSlot);
                existingItem.parentAfterDrag = sourceSlot;
                existingItem.ResetAfterDrag();
            }
        }

        transform.SetParent(targetSlot.transform, false);
        parentAfterDrag = targetSlot.transform;
        ResetAfterDrag();
    }

    private bool CanMergeWith(InventoryItem other)
    {
        if (other == null || item == null || other.item == null)
            return false;
        if (!item.isStackable || !other.item.isStackable)
            return false;

        bool thisIsSeed = item.linkedCropData != null;
        bool otherIsSeed = other.item.linkedCropData != null;
        bool thisIsHarvest = item.linkedHarvestCropData != null;
        bool otherIsHarvest = other.item.linkedHarvestCropData != null;

        if (thisIsSeed != otherIsSeed || thisIsHarvest != otherIsHarvest)
            return false;

        if (thisIsSeed)
            return AreSameCrop(item.linkedCropData, other.item.linkedCropData);
        if (thisIsHarvest)
            return AreSameCrop(item.linkedHarvestCropData, other.item.linkedHarvestCropData);

        return item == other.item;
    }

    private bool AreSameCrop(CropData left, CropData right)
    {
        if (left == null || right == null) return false;

        return string.Equals(left.GetHarvestName(), right.GetHarvestName(), System.StringComparison.OrdinalIgnoreCase)
            || string.Equals(left.plantName, right.plantName, System.StringComparison.OrdinalIgnoreCase);
    }

    private void ResetAfterDrag()
    {
        RectTransform rect = GetComponent<RectTransform>();
        if (rect != null)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.localScale = Vector3.one;
        }

        RefreshCount();
    }
}