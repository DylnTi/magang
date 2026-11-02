using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopUI : MonoBehaviour
{
    [SerializeField, Min(1)] private int transactionAmount = 1;

    [Header("Katalog")]
    [SerializeField] private CropData[] products;
    [SerializeField] private ShopProductSlotUI[] productSlots;
    [SerializeField] private Transform productSlotsParent;

    [Header("Referensi UI (opsional)")]
    [SerializeField] private TMP_Text coinText;
    [SerializeField] private TMP_Text messageText;
    [SerializeField] private GameObject shopPanel;
    [SerializeField] private Image selectedProductIcon;
    [SerializeField] private TMP_Text selectedProductNameText;
    [SerializeField] private TMP_Text selectedProductBuyPriceText;
    [SerializeField] private TMP_Text selectedProductSellPriceText;
    [SerializeField] private TMP_Text selectedProductBuyTotalText;
    [SerializeField] private TMP_Text selectedProductSellTotalText;
    [SerializeField] private TMP_Text selectedProductStockText;
    [SerializeField] private TMP_InputField amountInput;
    [SerializeField] private Button buySelectedButton;

    private CropData selectedProduct;

    private void OnEnable()
    {
        CoinManager.OnCoinsChanged += UpdateCoinText;
        InventoryManager.OnSeedCountChanged += HandleStockChanged;
        InventoryManager.OnHarvestCountChanged += HandleStockChanged;
        InventoryManager.OnFertilizerCountChanged += HandleFertilizerCountChanged;
        if (amountInput != null)
            amountInput.onValueChanged.AddListener(HandleAmountChanged);
        if (buySelectedButton != null)
            buySelectedButton.onClick.AddListener(BuySelectedProduct);
        RefreshCoinText();
    }

    private void OnDisable()
    {
        CoinManager.OnCoinsChanged -= UpdateCoinText;
        InventoryManager.OnSeedCountChanged -= HandleStockChanged;
        InventoryManager.OnHarvestCountChanged -= HandleStockChanged;
        InventoryManager.OnFertilizerCountChanged -= HandleFertilizerCountChanged;
        if (amountInput != null)
            amountInput.onValueChanged.RemoveListener(HandleAmountChanged);
        if (buySelectedButton != null)
            buySelectedButton.onClick.RemoveListener(BuySelectedProduct);
    }

    private void Start()
    {
        if (amountInput != null)
        {
            amountInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            amountInput.text = Mathf.Max(1, transactionAmount).ToString();
        }

        BindProductSlots();
        if (products == null)
            return;

        foreach (CropData crop in products)
        {
            if (crop != null)
            {
                SelectProduct(crop);
                break;
            }
        }
    }

    public void ShowShop()
    {
        if (shopPanel != null)
            shopPanel.SetActive(true);

        SetMessage(string.Empty);
        RefreshCoinText();
    }

    public void HideShop()
    {
        if (shopPanel != null)
            shopPanel.SetActive(false);
    }

    public void ToggleShop()
    {
        if (shopPanel != null)
            shopPanel.SetActive(!shopPanel.activeSelf);
    }

    public void SelectProduct(CropData crop)
    {
        if (crop == null)
            return;

        selectedProduct = crop;
        if (selectedProductIcon != null)
        {
            selectedProductIcon.sprite = crop.IsFertilizerProduct
                ? crop.GetHarvestInventoryIcon()
                : crop.GetSeedInventoryIcon();
            selectedProductIcon.color = selectedProductIcon.sprite != null ? Color.white : Color.clear;
            selectedProductIcon.preserveAspect = true;
        }

        if (selectedProductNameText != null)
            selectedProductNameText.text = crop.IsFertilizerProduct ? crop.plantName : crop.GetSeedName();
        if (selectedProductBuyPriceText != null)
            selectedProductBuyPriceText.text = crop.IsFertilizerProduct
                ? $"Beli: {crop.fertilizerBuyPrice} koin"
                : $"Beli: {crop.seedPrice} koin";
        if (selectedProductSellPriceText != null)
            selectedProductSellPriceText.text = crop.IsFertilizerProduct
                ? $"Jual: {crop.fertilizerSellPrice} koin"
                : $"Jual: {crop.harvestPrice} koin";

        if (buySelectedButton != null)
            buySelectedButton.interactable = crop.IsFertilizerProduct
                ? crop.fertilizerBuyPrice > 0
                : crop.toolType == ToolType.None;

        RefreshPriceTotals();
        RefreshSelectedStock();
    }

    public void BuySeeds(CropData crop)
    {
        if (crop == null)
        {
            SetMessage("Produk tidak valid.");
            return;
        }

        if (crop.IsFertilizerProduct)
        {
            BuyFertilizer(crop);
            return;
        }

        if (crop.toolType != ToolType.None)
        {
            SetMessage("Produk bibit tidak valid.");
            return;
        }

        if (InventoryManager.Instance == null || CoinManager.Instance == null)
        {
            SetMessage("Manager inventory atau koin belum tersedia.");
            return;
        }

        int amount = GetTransactionAmount();
        int price = Mathf.Max(0, crop.seedPrice) * amount;
        if (!CoinManager.Instance.TrySpend(price))
        {
            SetMessage("Koin tidak cukup.");
            return;
        }

        InventoryManager.Instance.AddSeed(crop, amount);
        SetMessage($"Membeli {crop.GetSeedName()} x{amount}.");
    }

    private void BuyFertilizer(CropData crop)
    {
        if (InventoryManager.Instance == null || CoinManager.Instance == null || CompostBin.Instance == null)
        {
            SetMessage("Manager inventory, koin, atau kompos belum tersedia.");
            return;
        }

        Item fertilizerItem = CompostBin.Instance.GetFertilizerItemForProduct(crop);
        if (fertilizerItem == null)
        {
            SetMessage("Hubungkan CropData pupuk pada CompostBin.");
            return;
        }

        int amount = GetTransactionAmount();
        long totalPrice = (long)Mathf.Max(0, crop.fertilizerBuyPrice) * amount;
        if (totalPrice > int.MaxValue)
        {
            SetMessage("Total harga terlalu besar.");
            return;
        }

        int price = (int)totalPrice;
        if (!CoinManager.Instance.TrySpend(price))
        {
            SetMessage("Koin tidak cukup.");
            return;
        }

        int added = 0;
        while (added < amount && InventoryManager.Instance.AddItemToSlot(fertilizerItem))
            added++;

        if (added != amount)
        {
            if (added > 0)
                InventoryManager.Instance.TryConsumeItem(fertilizerItem, added);
            CoinManager.Instance.AddCoins(price);
            SetMessage("Inventory penuh.");
            return;
        }

        SetMessage($"Membeli {crop.plantName} x{amount}.");
    }

    public void SellHarvest(CropData crop)
    {
        if (crop == null || InventoryManager.Instance == null || CoinManager.Instance == null)
        {
            SetMessage("Produk atau manager tidak tersedia.");
            return;
        }

        int amount = GetTransactionAmount();
        bool isFertilizer = crop.IsFertilizerProduct;
        int earnings = isFertilizer
            ? Mathf.Max(0, crop.fertilizerSellPrice) * amount
            : InventoryManager.Instance.GetHarvestSellTotal(crop, amount);
        bool removed = isFertilizer
            ? InventoryManager.Instance.RemoveFertilizer(crop, amount)
            : InventoryManager.Instance.RemoveHarvest(crop, amount);
        if (!removed)
        {
            SetMessage(isFertilizer ? "Stok pupuk tidak cukup untuk dijual." : "Hasil panen tidak cukup untuk dijual.");
            return;
        }

        CoinManager.Instance.AddCoins(earnings);
        SetMessage(isFertilizer
            ? $"Menjual {crop.plantName} x{amount}."
            : $"Menjual {crop.GetHarvestName()} x{amount}.");
    }

    private void BuySelectedProduct()
    {
        BuySeeds(selectedProduct);
    }

    private void BindProductSlots()
    {
        if (productSlots == null || productSlots.Length == 0)
        {
            if (productSlotsParent != null)
            {
                productSlots = new ShopProductSlotUI[productSlotsParent.childCount];
                for (int i = 0; i < productSlotsParent.childCount; i++)
                {
                    Transform slotTransform = productSlotsParent.GetChild(i);
                    ShopProductSlotUI slot = slotTransform.GetComponent<ShopProductSlotUI>();
                    if (slot == null)
                        slot = slotTransform.gameObject.AddComponent<ShopProductSlotUI>();
                    productSlots[i] = slot;
                }
            }
            else
            {
                productSlots = GetComponentsInChildren<ShopProductSlotUI>(true);
            }
        }

        if (productSlots == null)
            return;

        for (int i = 0; i < productSlots.Length; i++)
        {
            if (productSlots[i] != null)
            {
                CropData crop = products != null && i < products.Length ? products[i] : null;
                productSlots[i].Configure(crop, this);
            }
        }
    }

    private int GetTransactionAmount()
    {
        if (amountInput == null)
            return Mathf.Max(1, transactionAmount);

        if (int.TryParse(amountInput.text, out int amount) && amount > 0)
            return amount;

        amountInput.text = "1";
        return 1;
    }

    private void HandleStockChanged(CropData crop, int amount)
    {
        if (crop == selectedProduct)
            RefreshSelectedStock();
    }

    private void HandleAmountChanged(string value)
    {
        RefreshPriceTotals();
    }

    private void RefreshPriceTotals()
    {
        if (selectedProduct == null)
            return;

        int amount = GetPreviewAmount();
        long buyPrice = selectedProduct.IsFertilizerProduct
            ? selectedProduct.fertilizerBuyPrice
            : selectedProduct.seedPrice;
        string total = amount > 0
            ? (buyPrice * amount).ToString("N0")
            : "-";

        if (selectedProductBuyTotalText != null)
            selectedProductBuyTotalText.text = $"Total beli: {total} koin";

        total = amount > 0
            ? (selectedProduct.IsFertilizerProduct
                ? (long)amount * Mathf.Max(0, selectedProduct.fertilizerSellPrice)
                : InventoryManager.Instance != null
                ? InventoryManager.Instance.GetHarvestSellTotal(selectedProduct, amount)
                : (long)amount * Mathf.Max(0, selectedProduct.harvestPrice)).ToString("N0")
            : "-";
        if (selectedProductSellTotalText != null)
            selectedProductSellTotalText.text = $"Total jual: {total} koin";
    }

    private int GetPreviewAmount()
    {
        if (amountInput == null)
            return Mathf.Max(1, transactionAmount);

        return int.TryParse(amountInput.text, out int amount) && amount > 0 ? amount : 0;
    }

    private void HandleFertilizerCountChanged(CropData crop, int amount)
    {
        if (crop == selectedProduct)
            RefreshSelectedStock();
    }

    private void RefreshSelectedStock()
    {
        if (selectedProductStockText == null || selectedProduct == null)
            return;

        if (selectedProduct.IsFertilizerProduct)
        {
            int fertilizerCount = InventoryManager.Instance != null
                ? InventoryManager.Instance.GetFertilizerCount(selectedProduct)
                : 0;
            selectedProductStockText.text = $"Pupuk: {fertilizerCount}";
            return;
        }

        int seeds = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetSeedCount(selectedProduct)
            : 0;
        int harvests = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetHarvestCount(selectedProduct)
            : 0;
        selectedProductStockText.text = $"Bibit: {seeds} | Panen: {harvests}";
    }

    private void RefreshCoinText()
    {
        if (CoinManager.Instance != null)
            UpdateCoinText(CoinManager.Instance.Coins);
    }

    private void UpdateCoinText(int amount)
    {
        if (coinText != null)
            coinText.text = $"Koin: {amount:N0}";
    }

    private void SetMessage(string message)
    {
        if (messageText != null)
            messageText.text = message;
    }
}