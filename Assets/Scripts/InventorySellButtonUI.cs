using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySellButtonUI : MonoBehaviour
{
    [SerializeField] private Button sellButton;
    [SerializeField] private GameObject sellDisplay;
    [SerializeField] private GameObject sellPanelDisplay;
    [SerializeField] private TMP_InputField amountInput;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text totalPriceText;
    [SerializeField, Min(0.1f)] private float messageDuration = 2f;
    [SerializeField] private KeyCode sellShortcut = KeyCode.Y;

    private Coroutine clearMessageRoutine;

    private void Awake()
    {
        if (amountInput != null)
            amountInput.contentType = TMP_InputField.ContentType.IntegerNumber;
    }

    public void CloseSellPanel()
    {
        GameObject panelToClose = sellPanelDisplay != null
            ? sellPanelDisplay
            : GameObject.Find("Jual");
        if (panelToClose == null)
        {
            Debug.LogError("[InventorySellButtonUI] Panel 'Jual' tidak ditemukan. Hubungkan Sell Panel Display di Inspector.", this);
            return;
        }

        panelToClose.SetActive(false);
    }

    private void OnEnable()
    {
        InventoryItem.OnSelectionChanged += HandleSelectionChanged;
        InventoryPanelUI.EmptySlotSelectionChanged += HandleEmptySlotSelectionChanged;
        GridTile.OnSelectedCropChanged += HandleCropSelectionChanged;
        GridTile.OnSelectedToolChanged += HandleToolSelectionChanged;
        if (amountInput != null)
            amountInput.onValueChanged.AddListener(HandleAmountChanged);
        if (messageText != null)
            messageText.text = string.Empty;
        RefreshPanelVisibility();
        RefreshTotalPrice();
    }

    private void OnDisable()
    {
        InventoryItem.OnSelectionChanged -= HandleSelectionChanged;
        InventoryPanelUI.EmptySlotSelectionChanged -= HandleEmptySlotSelectionChanged;
        GridTile.OnSelectedCropChanged -= HandleCropSelectionChanged;
        GridTile.OnSelectedToolChanged -= HandleToolSelectionChanged;
        if (amountInput != null)
            amountInput.onValueChanged.RemoveListener(HandleAmountChanged);

        if (clearMessageRoutine != null)
        {
            StopCoroutine(clearMessageRoutine);
            clearMessageRoutine = null;
        }
    }

    private void Update()
    {
        if (!InventoryPanelUI.IsMainInventoryOpen || (amountInput != null && amountInput.isFocused))
            return;

        if (Input.GetKeyDown(sellShortcut))
            SellSelectedItem();
    }

    public void SellSelectedItem()
    {
        InventoryItem selectedItem = InventoryItem.Selected;
        if (selectedItem == null || selectedItem.item == null)
        {
            SetMessage("Pilih hasil panen atau pupuk yang ingin dijual.");
            return;
        }

        if (selectedItem.IsTool)
        {
            SetMessage("Alat tidak bisa dijual.");
            return;
        }

        if (InventoryManager.Instance == null || CoinManager.Instance == null)
        {
            SetMessage("Manager inventory atau koin belum tersedia.");
            return;
        }

        if (!TryGetSelectedProduct(selectedItem, out CropData crop, out bool isSeed, out bool isTool, out bool isCompost))
        {
            SetMessage("Item ini tidak bisa dijual.");
            return;
        }

        int amount = GetAmount(selectedItem.count);
        int totalPrice = isSeed
            ? Mathf.Max(0, crop.seedPrice) * amount
            : isTool
                ? Mathf.Max(0, crop.toolSellPrice) * amount
                : isCompost
                    ? Mathf.Max(0, crop.fertilizerSellPrice) * amount
                    : InventoryManager.Instance.GetHarvestSellTotal(crop, amount);
        bool removed = amount > 0 && amount <= selectedItem.count
            && (isSeed
                ? InventoryManager.Instance.RemoveSeed(crop, amount, selectedItem)
                : isTool
                    ? amount == 1 && InventoryManager.Instance.RemoveTool(selectedItem.item, selectedItem)
                    : isCompost
                        ? InventoryManager.Instance.RemoveFertilizer(crop, amount)
                        : InventoryManager.Instance.RemoveHarvest(crop, amount, selectedItem));
        if (!removed)
        {
            SetMessage("Jumlah item tidak cukup.");
            return;
        }

        CoinManager.Instance.AddCoins(totalPrice);
        string itemName = isCompost
            ? crop.plantName
            : isTool
            ? crop.plantName
            : isSeed
                ? crop.GetSeedName()
                : crop.GetHarvestName();
        SetMessage($"Menjual {itemName} x{amount}.");

            bool noRemainingStock = isSeed
                ? InventoryManager.Instance.GetSeedCount(crop) <= 0
                : isCompost
                ? InventoryManager.Instance.GetFertilizerCount(crop) <= 0
                : InventoryManager.Instance.GetHarvestCount(crop) <= 0;
            if (noRemainingStock || selectedItem.count <= 0)
            {
                InventoryItem.ClearSelection();
                if (sellPanelDisplay != null)
                sellPanelDisplay.SetActive(false);
            }

            RefreshPanelVisibility();
        RefreshTotalPrice();
    }

    private int GetAmount(int selectedStackCount)
    {
        if (amountInput == null)
            return selectedStackCount;

        if (int.TryParse(amountInput.text, out int amount) && amount > 0)
            return amount;

        SetMessage("Masukkan jumlah jual yang valid.");
        return 0;
    }

    private void SetMessage(string message)
    {
        if (messageText == null)
            return;

        if (clearMessageRoutine != null)
            StopCoroutine(clearMessageRoutine);

        messageText.text = message;
        clearMessageRoutine = StartCoroutine(ClearMessageAfterDelay());
    }

    private IEnumerator ClearMessageAfterDelay()
    {
        yield return new WaitForSecondsRealtime(messageDuration);
        if (messageText != null)
            messageText.text = string.Empty;
        clearMessageRoutine = null;
    }

    private void HandleSelectionChanged(InventoryItem item)
    {
        RefreshPanelVisibility();
        RefreshTotalPrice();
    }

    private void HandleEmptySlotSelectionChanged(int index)
    {
        RefreshPanelVisibility();
        RefreshTotalPrice();
    }

    private void HandleCropSelectionChanged(CropData crop)
    {
        RefreshPanelVisibility();
        RefreshTotalPrice();
    }

    private void HandleToolSelectionChanged(ToolType tool)
    {
        RefreshPanelVisibility();
        RefreshTotalPrice();
    }

    private void HandleAmountChanged(string value)
    {
        RefreshTotalPrice();
    }

    private void RefreshTotalPrice()
    {
        if (totalPriceText == null)
            return;

        InventoryItem selectedItem = InventoryItem.Selected;
        if (!TryGetSelectedProduct(selectedItem, out CropData crop, out bool isSeed, out bool isTool, out bool isCompost))
        {
            totalPriceText.text = "Total jual: 0 koin";
            return;
        }

        int amount;
        if (amountInput == null)
            amount = selectedItem.count;
        else if (!int.TryParse(amountInput.text, out amount) || amount <= 0 || amount > selectedItem.count)
            amount = 0;

        long total = isSeed
            ? (long)Mathf.Max(0, crop.seedPrice) * amount
            : isTool
                ? (long)Mathf.Max(0, crop.toolSellPrice) * amount
                : isCompost
                    ? (long)Mathf.Max(0, crop.fertilizerSellPrice) * amount
                    : InventoryManager.Instance.GetHarvestSellTotal(crop, amount);
        totalPriceText.text = $"Total jual: {total:N0} koin";
    }

    private void RefreshPanelVisibility()
    {
        InventoryItem selectedItem = InventoryItem.Selected;
        bool hasSellableSelection = TryGetSelectedProduct(selectedItem, out _, out _, out _, out _);

        SetControlVisible(sellButton, hasSellableSelection);
        SetDisplayVisible(sellDisplay, hasSellableSelection);
        SetControlVisible(amountInput, hasSellableSelection);
        SetControlVisible(messageText, hasSellableSelection);
        SetControlVisible(totalPriceText, hasSellableSelection);
    }

    private static void SetControlVisible(Selectable control, bool visible)
    {
        if (control == null) return;

        CanvasGroup group = control.GetComponent<CanvasGroup>();
        if (group == null)
            group = control.gameObject.AddComponent<CanvasGroup>();

        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private static void SetControlVisible(TMP_Text control, bool visible)
    {
        if (control == null) return;

        CanvasGroup group = control.GetComponent<CanvasGroup>();
        if (group == null)
            group = control.gameObject.AddComponent<CanvasGroup>();

        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private static void SetDisplayVisible(GameObject display, bool visible)
    {
        if (display == null) return;

        CanvasGroup group = display.GetComponent<CanvasGroup>();
        if (group == null)
            group = display.AddComponent<CanvasGroup>();

        group.alpha = visible ? 1f : 0f;
        group.interactable = visible;
        group.blocksRaycasts = visible;
    }

    private bool TryGetSelectedProduct(InventoryItem selectedItem, out CropData crop, out bool isSeed, out bool isTool, out bool isCompost)
    {
        crop = null;
        isSeed = false;
        isTool = false;
        isCompost = false;
        if (selectedItem == null || selectedItem.item == null || selectedItem.count <= 0
            || InventoryManager.Instance == null)
            return false;

        isSeed = selectedItem.item.linkedCropData != null;
        if (isSeed)
        {
            crop = selectedItem.item.linkedCropData;
            return true;
        }

        isTool = selectedItem.IsTool;
        if (isTool)
            return false;

        isCompost = selectedItem.item.linkedFertilizerCropData != null
            && selectedItem.item.linkedFertilizerCropData.IsFertilizerProduct
            && selectedItem.item.linkedFertilizerCropData.fertilizerSellPrice > 0;
        if (isCompost)
        {
            crop = selectedItem.item.linkedFertilizerCropData;
            return true;
        }

        return InventoryManager.Instance.TryGetHarvestCrop(selectedItem.item, out crop);
    }
}