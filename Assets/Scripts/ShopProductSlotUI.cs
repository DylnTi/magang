using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ShopProductSlotUI : MonoBehaviour
{
    [Header("Produk")]
    [SerializeField] private CropData product;
    [SerializeField] private ShopUI shop;

    [Header("UI Slot")]
    [SerializeField] private Image productIcon;
    [SerializeField] private TMP_Text productNameText;
    [SerializeField] private TMP_Text buyPriceText;
    [SerializeField] private TMP_Text sellPriceText;
    [SerializeField] private TMP_Text stockText;
    [SerializeField] private Button selectButton;

    private void Awake()
    {
        if (GetComponent<ShopUI>() != null)
        {
            enabled = false;
            return;
        }

        Transform iconTransform = transform.Find("ProductIcon");
        if (iconTransform != null)
            productIcon = iconTransform.GetComponent<Image>();
        else if (productIcon == null || productIcon.transform == transform || productIcon.name == "Image")
            productIcon = FindProductIcon();

        if (productNameText == null)
            productNameText = GetComponentInChildren<TMP_Text>(true);
        if (selectButton == null)
            selectButton = GetComponent<Button>();
        if (selectButton == null)
        {
            selectButton = gameObject.AddComponent<Button>();
            selectButton.targetGraphic = GetComponent<Image>();
        }
        else if (selectButton.targetGraphic == null)
            selectButton.targetGraphic = GetComponent<Image>();

        RefreshProductDisplay();
    }

    private Image FindProductIcon()
    {
        Image[] images = GetComponentsInChildren<Image>(true);
        foreach (Image candidate in images)
        {
            if (candidate.transform == transform || candidate.name == "Image")
                continue;

            return candidate;
        }

        return null;
    }

    private void OnEnable()
    {
        InventoryManager.OnSeedCountChanged += HandleSeedCountChanged;
        InventoryManager.OnHarvestCountChanged += HandleHarvestCountChanged;
        InventoryManager.OnFertilizerCountChanged += HandleFertilizerCountChanged;

        if (selectButton != null)
            selectButton.onClick.AddListener(SelectProduct);

        RefreshStock();
    }

    private void OnDisable()
    {
        InventoryManager.OnSeedCountChanged -= HandleSeedCountChanged;
        InventoryManager.OnHarvestCountChanged -= HandleHarvestCountChanged;
        InventoryManager.OnFertilizerCountChanged -= HandleFertilizerCountChanged;

        if (selectButton != null)
            selectButton.onClick.RemoveListener(SelectProduct);
    }

    public void Configure(CropData newProduct, ShopUI shopUI)
    {
        product = newProduct;
        shop = shopUI;
        RefreshProductDisplay();
        RefreshStock();
    }

    private void RefreshProductDisplay()
    {
        if (product == null)
        {
            if (productIcon != null)
            {
                productIcon.sprite = null;
                productIcon.color = Color.clear;
            }
            if (productNameText != null) productNameText.text = string.Empty;
            if (buyPriceText != null) buyPriceText.text = string.Empty;
            if (sellPriceText != null) sellPriceText.text = string.Empty;
            if (stockText != null) stockText.text = string.Empty;
            if (selectButton != null) selectButton.interactable = false;
            return;
        }

        if (selectButton != null)
            selectButton.interactable = true;

        if (productIcon != null)
        {
            productIcon.sprite = product.IsFertilizerProduct
                ? product.GetHarvestInventoryIcon()
                : product.GetSeedInventoryIcon();
            productIcon.color = productIcon.sprite != null ? Color.white : Color.clear;
            productIcon.preserveAspect = true;
        }

        if (productNameText != null)
            productNameText.text = product.IsFertilizerProduct ? product.plantName : product.GetSeedName();
        if (buyPriceText != null)
            buyPriceText.text = product.IsFertilizerProduct
                ? $"Beli: {product.fertilizerBuyPrice} koin"
                : $"Beli: {product.seedPrice} koin";
        if (sellPriceText != null)
            sellPriceText.text = product.IsFertilizerProduct
                ? $"Jual: {product.fertilizerSellPrice} koin"
                : $"Jual: {product.harvestPrice} koin";
    }

    private void RefreshStock()
    {
        if (product == null)
        {
            if (stockText != null) stockText.text = string.Empty;
            return;
        }
        if (stockText == null)
            return;

        if (product.IsFertilizerProduct)
        {
            int fertilizerCount = InventoryManager.Instance != null
                ? InventoryManager.Instance.GetFertilizerCount(product)
                : 0;
            stockText.text = $"Pupuk: {fertilizerCount}";
            return;
        }

        int seedCount = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetSeedCount(product)
            : 0;
        int harvestCount = InventoryManager.Instance != null
            ? InventoryManager.Instance.GetHarvestCount(product)
            : 0;
        stockText.text = $"Bibit: {seedCount} | Panen: {harvestCount}";
    }

    private void HandleSeedCountChanged(CropData crop, int amount)
    {
        if (crop == product)
            RefreshStock();
    }

    private void HandleHarvestCountChanged(CropData crop, int amount)
    {
        if (crop == product)
            RefreshStock();
    }

    private void HandleFertilizerCountChanged(CropData crop, int amount)
    {
        if (crop == product)
            RefreshStock();
    }

    private void SelectProduct()
    {
        if (shop != null)
            shop.SelectProduct(product);
    }
}
