using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Mendengarkan ISPUManager.OnISPUChanged dan memperbarui Text_ISPUValue & Text_ISPUStatus
/// di Canvas UI. Pasang di GameObject "UIManager" pada grup Managers.
/// </summary>
public class UIManager : MonoBehaviour
{
    [Header("Referensi UI (drag dari Canvas)")]
    [SerializeField] private TextMeshProUGUI textISPUValue;   // Text_ISPUValue
    [SerializeField] private TextMeshProUGUI textISPUStatus;  // Text_ISPUStatus

    [Header("Warna per Status (opsional)")]
    [SerializeField] private Color colorBaik = Color.green;
    [SerializeField] private Color colorSedang = Color.yellow;
    [SerializeField] private Color colorTidakSehat = new Color(1f, 0.5f, 0f);
    [SerializeField] private Color colorSangatTidakSehat = new Color(0.8f, 0.25f, 0.1f);
    [SerializeField] private Color colorBerbahaya = Color.red;

    private TextMeshProUGUI farmStatsText;
    private TextMeshProUGUI eventText;
    private TextMeshProUGUI achievementText;
    private TextMeshProUGUI sellButtonLabel;
    private Image achievementBackground;
    private Button sellButton;
    private Button shopToggleButton;
    private Image shopPanel;
    private string latestEvent = "Cerah";
    private string latestAchievement;
    private float achievementDisplayTimer;
    private float refreshTimer;

    private void Awake() => CreateFarmHud();

    private void OnEnable()
    {
        ISPUManager.OnISPUChanged += UpdateISPUUI;
        ISPUManager.OnEnvironmentEvent += HandleEnvironmentEvent;
        InventoryManager.OnCoinsChanged += HandleCoinsChanged;
        InventoryManager.OnVillageRecoveryChanged += HandleVillageRecoveryChanged;
        InventoryManager.OnAchievementUnlocked += HandleAchievementUnlocked;

        // Sinkronkan langsung jika ISPUManager sudah aktif duluan
        if (ISPUManager.Instance != null)
        {
            int value = ISPUManager.Instance.CurrentISPU;
            UpdateISPUUI(value, ISPUManager.Instance.GetStatusText(value));
        }
    }

    private void OnDisable()
    {
        ISPUManager.OnISPUChanged -= UpdateISPUUI;
        ISPUManager.OnEnvironmentEvent -= HandleEnvironmentEvent;
        InventoryManager.OnCoinsChanged -= HandleCoinsChanged;
        InventoryManager.OnVillageRecoveryChanged -= HandleVillageRecoveryChanged;
        InventoryManager.OnAchievementUnlocked -= HandleAchievementUnlocked;
    }

    private void Start()
    {
        RefreshFarmHud();
    }

    private void Update()
    {
        refreshTimer += Time.unscaledDeltaTime;
        if (refreshTimer >= 0.2f)
        {
            refreshTimer = 0f;
            RefreshFarmHud();
        }

        if (achievementDisplayTimer > 0f)
        {
            achievementDisplayTimer -= Time.unscaledDeltaTime;
            if (achievementDisplayTimer <= 0f && achievementText != null)
            {
                achievementText.text = "";
                if (achievementBackground != null)
                    achievementBackground.color = new Color(0.62f, 0.45f, 0.1f, 0f);
            }
        }
    }

    private void CreateFarmHud()
    {
        GameObject canvasObject = new GameObject("Farm Runtime HUD", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObject.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        CanvasScaler scaler = canvasObject.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280f, 720f);

        Image statsBackground = CreatePanel(canvas.transform, "FarmStatsPanel", new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -16f), new Vector2(300f, 126f));
        statsBackground.color = new Color(0.08f, 0.12f, 0.08f, 0.82f);
        farmStatsText = CreateText(statsBackground.transform, "FarmStats", Vector2.zero, new Vector2(280f, 106f), 20, TextAlignmentOptions.TopLeft);
        farmStatsText.rectTransform.anchorMin = new Vector2(0f, 1f);
        farmStatsText.rectTransform.anchorMax = new Vector2(0f, 1f);
        farmStatsText.rectTransform.pivot = new Vector2(0f, 1f);
        farmStatsText.rectTransform.anchoredPosition = new Vector2(10f, -10f);

        Image eventBackground = CreatePanel(canvas.transform, "EnvironmentEventPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -16f), new Vector2(260f, 46f));
        eventBackground.color = new Color(0.08f, 0.12f, 0.08f, 0.82f);
        eventText = CreateText(eventBackground.transform, "EnvironmentEvent", Vector2.zero, new Vector2(240f, 34f), 18, TextAlignmentOptions.Center);
        eventText.rectTransform.anchoredPosition = new Vector2(0f, -6f);

        Image sellBackground = CreatePanel(canvas.transform, "SellHarvestButton", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -72f), new Vector2(190f, 42f));
        sellBackground.color = new Color(0.18f, 0.48f, 0.25f, 0.96f);
        sellButton = sellBackground.gameObject.AddComponent<Button>();
        sellButton.targetGraphic = sellBackground;
        sellButton.onClick.AddListener(SellSelectedHarvest);
        sellButtonLabel = CreateText(sellBackground.transform, "SellLabel", Vector2.zero, new Vector2(180f, 36f), 16, TextAlignmentOptions.Center);
        sellButtonLabel.rectTransform.anchoredPosition = Vector2.zero;

        achievementBackground = CreatePanel(canvas.transform, "AchievementNotice", new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -16f), new Vector2(420f, 42f));
        achievementBackground.color = new Color(0.62f, 0.45f, 0.1f, 0f);
        achievementText = CreateText(achievementBackground.transform, "AchievementText", Vector2.zero, new Vector2(400f, 36f), 17, TextAlignmentOptions.Center);
        achievementText.rectTransform.anchoredPosition = Vector2.zero;

        Image shopToggleBackground = CreatePanel(canvas.transform, "SeedShopToggle", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -126f), new Vector2(150f, 40f));
        shopToggleBackground.color = new Color(0.2f, 0.42f, 0.24f, 0.96f);
        shopToggleButton = shopToggleBackground.gameObject.AddComponent<Button>();
        shopToggleButton.targetGraphic = shopToggleBackground;
        shopToggleButton.onClick.AddListener(ToggleShop);
        TextMeshProUGUI shopToggleLabel = CreateText(shopToggleBackground.transform, "SeedShopToggleLabel", Vector2.zero, new Vector2(140f, 34f), 16, TextAlignmentOptions.Center);
        shopToggleLabel.text = "Toko Tanaman";

        shopPanel = CreatePanel(canvas.transform, "SeedShopPanel", new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -174f), new Vector2(300f, 292f));
        shopPanel.color = new Color(0.08f, 0.12f, 0.08f, 0.94f);
        shopPanel.gameObject.SetActive(false);
        RefreshShopPanel();
    }

    private Image CreatePanel(Transform parent, string objectName, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
    {
        GameObject panel = new GameObject(objectName, typeof(RectTransform), typeof(Image));
        panel.transform.SetParent(parent, false);
        RectTransform rect = panel.GetComponent<RectTransform>();
        rect.anchorMin = anchorMin;
        rect.anchorMax = anchorMax;
        rect.pivot = new Vector2(anchorMin.x, anchorMin.y);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return panel.GetComponent<Image>();
    }

    private TextMeshProUGUI CreateText(Transform parent, string objectName, Vector2 position, Vector2 size, float fontSize, TextAlignmentOptions alignment)
    {
        GameObject textObject = new GameObject(objectName, typeof(RectTransform), typeof(TextMeshProUGUI));
        textObject.transform.SetParent(parent, false);
        RectTransform rect = textObject.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        TextMeshProUGUI text = textObject.GetComponent<TextMeshProUGUI>();
        text.font = TMP_Settings.defaultFontAsset;
        text.fontSize = fontSize;
        text.color = Color.white;
        text.alignment = alignment;
        text.enableWordWrapping = true;
        text.raycastTarget = false;
        return text;
    }

    private void RefreshFarmHud()
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null) return;

        int ispu = ISPUManager.Instance != null ? ISPUManager.Instance.CurrentISPU : 0;
        string status = ISPUManager.Instance != null ? ISPUManager.Instance.GetStatusText(ispu) : "Belum tersedia";
        if (farmStatsText != null)
            farmStatsText.text = $"Saldo: {inventory.Coins} koin\nKualitas Udara: {ispu} ({status})\nProgress Desa: {inventory.VillageRecoveryProgress}%\nJumlah Tanaman: {inventory.ActivePlantCount}";
        if (eventText != null)
            eventText.text = $"Event: {latestEvent}";

        InventoryItem selected = InventoryItem.Selected;
        CropData selectedHarvest = selected != null && selected.item != null ? selected.item.linkedHarvestCropData : null;
        bool canSell = selectedHarvest != null && inventory.GetHarvestCount(selectedHarvest) > 0;
        if (sellButton != null) sellButton.gameObject.SetActive(canSell);
        if (canSell && sellButtonLabel != null)
            sellButtonLabel.text = $"Jual {selected.count}x ({selectedHarvest.sellPrice * selected.count})";
    }

    private void SellSelectedHarvest()
    {
        InventoryItem selected = InventoryItem.Selected;
        CropData crop = selected != null && selected.item != null ? selected.item.linkedHarvestCropData : null;
        if (crop == null || InventoryManager.Instance == null) return;

        InventoryManager.Instance.TrySellHarvest(crop, selected.count);
        RefreshFarmHud();
    }

    private void ToggleShop()
    {
        if (shopPanel == null) return;
        shopPanel.gameObject.SetActive(!shopPanel.gameObject.activeSelf);
        RefreshShopPanel();
    }

    private void RefreshShopPanel()
    {
        if (shopPanel == null || InventoryManager.Instance == null) return;

        for (int i = shopPanel.transform.childCount - 1; i >= 0; i--)
            Destroy(shopPanel.transform.GetChild(i).gameObject);

        List<CropData> crops = InventoryManager.Instance.GetCropCatalog();
        for (int i = 0; i < crops.Count; i++)
        {
            CropData crop = crops[i];
            bool isUnlocked = InventoryManager.Instance.IsCropUnlocked(crop);
            float rowY = -8f - i * 52f;
            Image rowBackground = CreatePanel(shopPanel.transform, $"CropShopRow_{i}", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(8f, rowY), new Vector2(-16f, 44f));
            rowBackground.color = new Color(0.2f, 0.24f, 0.18f, 1f);

            TextMeshProUGUI nameLabel = CreateText(rowBackground.transform, "CropName", Vector2.zero, new Vector2(115f, 36f), 14, TextAlignmentOptions.Left);
            nameLabel.rectTransform.anchorMin = new Vector2(0f, 0.5f);
            nameLabel.rectTransform.anchorMax = new Vector2(0f, 0.5f);
            nameLabel.rectTransform.pivot = new Vector2(0f, 0.5f);
            nameLabel.rectTransform.anchoredPosition = new Vector2(8f, 0f);
            nameLabel.text = crop.plantName;

            Image actionBackground = CreatePanel(rowBackground.transform, "CropAction", new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-6f, 0f), new Vector2(145f, 34f));
            actionBackground.color = new Color(0.28f, 0.52f, 0.25f, 1f);
            Button actionButton = actionBackground.gameObject.AddComponent<Button>();
            actionButton.targetGraphic = actionBackground;
            CropData selectedCrop = crop;
            actionButton.onClick.AddListener(() => PurchaseCropAction(selectedCrop));

            TextMeshProUGUI actionLabel = CreateText(actionBackground.transform, "ActionLabel", Vector2.zero, new Vector2(137f, 30f), 12, TextAlignmentOptions.Center);
            actionLabel.text = isUnlocked
                ? $"Bibit {crop.seedPrice} koin"
                : $"Buka {crop.unlockPrice} koin";
        }
    }

    private void PurchaseCropAction(CropData crop)
    {
        InventoryManager inventory = InventoryManager.Instance;
        if (inventory == null || crop == null) return;

        if (!inventory.IsCropUnlocked(crop))
            inventory.TryUnlockCrop(crop);
        else
            inventory.TryBuySeeds(crop, 1);

        RefreshShopPanel();
        RefreshFarmHud();
    }

    private void HandleEnvironmentEvent(string eventName)
    {
        latestEvent = eventName;
        RefreshFarmHud();
    }

    private void HandleCoinsChanged(int value) => RefreshFarmHud();
    private void HandleVillageRecoveryChanged(int value) => RefreshFarmHud();

    private void HandleAchievementUnlocked(string achievementName)
    {
        latestAchievement = achievementName;
        achievementDisplayTimer = 4f;
        if (achievementText != null)
            achievementText.text = $"Achievement: {latestAchievement}";
        if (achievementBackground != null)
            achievementBackground.color = new Color(0.62f, 0.45f, 0.1f, 0.95f);
    }

    private void UpdateISPUUI(int newISPU, string statusText)
    {
        if (textISPUValue != null)
            textISPUValue.text = $"ISPU: {newISPU}";

        if (textISPUStatus != null)
        {
            textISPUStatus.text = statusText;
            textISPUStatus.color = GetColorForStatus(statusText);
        }

        RefreshFarmHud();
    }

    private Color GetColorForStatus(string status)
    {
        return status switch
        {
            "Baik" => colorBaik,
            "Sedang" => colorSedang,
            "Tidak Sehat" => colorTidakSehat,
            "Sangat Tidak Sehat" => colorSangatTidakSehat,
            _ => colorBerbahaya // Berbahaya
        };
    }
}