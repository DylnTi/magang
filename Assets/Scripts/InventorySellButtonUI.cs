using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class InventorySellButtonUI : MonoBehaviour
{
    [SerializeField] private Button sellButton;
    [SerializeField] private TMP_InputField amountInput;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private TMP_Text totalPriceText;
    [SerializeField] private CanvasGroup sellPanelGroup;
    [SerializeField, Min(0.1f)] private float messageDuration = 2f;
    [SerializeField] private KeyCode sellShortcut = KeyCode.Y;

    private Coroutine clearMessageRoutine;

    private void Awake()
    {
        if (sellButton == null)
            sellButton = GetComponent<Button>();

        if (amountInput != null)
            amountInput.contentType = TMP_InputField.ContentType.IntegerNumber;

        if (sellPanelGroup == null)
            sellPanelGroup = GetComponent<CanvasGroup>();
        if (sellPanelGroup == null && transform.parent != null)
        {
            sellPanelGroup = transform.parent.GetComponent<CanvasGroup>();
            if (sellPanelGroup == null)
                sellPanelGroup = transform.parent.gameObject.AddComponent<CanvasGroup>();
        }
    }

    private void OnEnable()
    {
        InventoryItem.OnSelectionChanged += HandleSelectionChanged;
        if (sellButton != null)
            sellButton.onClick.AddListener(SellSelectedItem);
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
        if (sellButton != null)
            sellButton.onClick.RemoveListener(SellSelectedItem);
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

    private void SellSelectedItem()
    {
        InventoryItem selectedItem = InventoryItem.Selected;
        if (selectedItem == null || selectedItem.item == null)
        {
            SetMessage("Pilih bibit, hasil panen, atau alat yang ingin dijual.");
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
        if (sellPanelGroup != null)
        {
            sellPanelGroup.alpha = hasSellableSelection ? 1f : 0f;
            sellPanelGroup.interactable = hasSellableSelection;
            sellPanelGroup.blocksRaycasts = hasSellableSelection;
        }

        if (sellButton != null)
            sellButton.interactable = hasSellableSelection;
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
        {
            crop = selectedItem.item.linkedToolCropData;
            return crop != null && crop.toolSellPrice > 0;
        }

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