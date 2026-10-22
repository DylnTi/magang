using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AchievementManager : MonoBehaviour
{
    private const string HarvestCountKey = "Achievement_HarvestCount";
    private const string GoodAirDaysKey = "Achievement_GoodAirDays";
    private static readonly string[] AchievementIds =
    {
        "green_beginner", "herbal_farmer", "productive_villager", "healthy_village", "wanasari_hero"
    };
    private static readonly string[] AchievementTitles =
    {
        "Pemula Hijau", "Petani Herbal", "Warga Produktif", "Desa Sehat", "Pahlawan Wanasari"
    };
    private static readonly string[] AchievementRequirements =
    {
        "Panen 10 tanaman", "Membuka semua jenis tanaman", "Mengumpulkan 500 koin",
        "Menurunkan ISPU ke kategori Baik", "Menjaga ISPU Baik selama 30 hari"
    };

    [Header("UI Prestasi Manual")]
    [SerializeField] private Button togglePanelButton;
    [SerializeField] private GameObject achievementPanel;
    [SerializeField] private TMP_Text[] achievementStatusTexts = new TMP_Text[5];
    [SerializeField] private GameObject achievementToastPanel;
    [SerializeField] private TMP_Text achievementToastText;
    [SerializeField, Min(0.1f)] private float toastDuration = 4f;

    private readonly HashSet<CropData> unlockedCrops = new HashSet<CropData>();
    private CropData[] localCrops;
    private int harvestCount;
    private int goodAirDays;
    private float previousISPU;
    private bool hasObservedISPU;
    private Coroutine hideToastRoutine;
    private static AchievementManager Instance { get; set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        harvestCount = PlayerPrefs.GetInt(HarvestCountKey, 0);
        goodAirDays = PlayerPrefs.GetInt(GoodAirDaysKey, 0);
    }

    private void OnEnable()
    {
        InventoryManager.OnHarvestCollected += HandleHarvestCollected;
        InventoryManager.OnSeedCountChanged += HandleSeedCountChanged;
        CoinManager.OnCoinsChanged += HandleCoinsChanged;
        ISPUManager.OnISPUChanged += HandleISPUChanged;
        GameTimeManager.OnDayChanged += HandleDayChanged;
        if (togglePanelButton != null)
            togglePanelButton.onClick.AddListener(ToggleAchievementPanel);
    }

    private void Start()
    {
        ResolveAchievementStatusTexts();
        localCrops = Resources.FindObjectsOfTypeAll<CropData>();
        foreach (CropData crop in localCrops)
        {
            if (crop != null && crop.toolType == ToolType.None
                && PlayerPrefs.GetInt(GetCropUnlockKey(crop), 0) == 1)
                unlockedCrops.Add(crop);
        }

        if (InventoryManager.Instance != null)
        {
            foreach (KeyValuePair<CropData, int> seed in InventoryManager.Instance.AllSeeds)
            {
                if (seed.Value > 0)
                    HandleSeedCountChanged(seed.Key, seed.Value);
            }
        }

        if (harvestCount >= 10)
            Award("green_beginner", "Pemula Hijau", "Memanen 10 tanaman.");
        CheckAllCropsUnlocked();

        if (CoinManager.Instance != null)
            HandleCoinsChanged(CoinManager.Instance.Coins);
        if (ISPUManager.Instance != null)
        {
            previousISPU = ISPUManager.Instance.CurrentISPU;
            hasObservedISPU = true;
            HandleISPUChanged(ISPUManager.Instance.CurrentISPU, null);
        }

        RefreshAchievementPanel();
    }

    private void OnDisable()
    {
        InventoryManager.OnHarvestCollected -= HandleHarvestCollected;
        InventoryManager.OnSeedCountChanged -= HandleSeedCountChanged;
        CoinManager.OnCoinsChanged -= HandleCoinsChanged;
        ISPUManager.OnISPUChanged -= HandleISPUChanged;
        GameTimeManager.OnDayChanged -= HandleDayChanged;
        if (togglePanelButton != null)
            togglePanelButton.onClick.RemoveListener(ToggleAchievementPanel);
        if (hideToastRoutine != null)
        {
            StopCoroutine(hideToastRoutine);
            hideToastRoutine = null;
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void HandleHarvestCollected(CropData crop, int amount)
    {
        harvestCount += amount;
        PlayerPrefs.SetInt(HarvestCountKey, harvestCount);
        if (harvestCount >= 10)
            Award("green_beginner", "Pemula Hijau", "Memanen 10 tanaman.");
    }

    private void HandleSeedCountChanged(CropData crop, int amount)
    {
        if (crop == null || amount <= 0 || crop.toolType != ToolType.None)
            return;

        unlockedCrops.Add(crop);
        PlayerPrefs.SetInt(GetCropUnlockKey(crop), 1);
        CheckAllCropsUnlocked();
    }

    private void HandleCoinsChanged(int amount)
    {
        if (amount >= 500)
            Award("productive_villager", "Warga Produktif", "Mengumpulkan 500 koin.");
    }

    private void HandleISPUChanged(float value, string status)
    {
        if (hasObservedISPU && previousISPU > ISPUManager.GoodMaxISPU
            && value <= ISPUManager.GoodMaxISPU)
        {
            Award("healthy_village", "Desa Sehat", "Menurunkan ISPU ke kategori Baik.");
        }

        if (value > ISPUManager.GoodMaxISPU && goodAirDays > 0)
        {
            goodAirDays = 0;
            PlayerPrefs.SetInt(GoodAirDaysKey, goodAirDays);
        }

        previousISPU = value;
        hasObservedISPU = true;
    }

    private void HandleDayChanged(int day)
    {
        float ispu = ISPUManager.Instance != null ? ISPUManager.Instance.CurrentISPU : float.MaxValue;
        goodAirDays = ispu <= ISPUManager.GoodMaxISPU ? goodAirDays + 1 : 0;
        PlayerPrefs.SetInt(GoodAirDaysKey, goodAirDays);

        if (goodAirDays >= 30)
            Award("wanasari_hero", "Pahlawan Wanasari", "Menjaga ISPU kategori Baik selama 30 hari.");
    }

    private void CheckAllCropsUnlocked()
    {
        if (localCrops == null || localCrops.Length == 0)
            return;

        int requiredCount = 0;
        foreach (CropData crop in localCrops)
        {
            if (crop == null || crop.toolType != ToolType.None)
                continue;

            requiredCount++;
            if (!unlockedCrops.Contains(crop))
                return;
        }

        if (requiredCount > 0)
            Award("herbal_farmer", "Petani Herbal", "Membuka semua jenis tanaman lokal.");
    }

    private void Award(string id, string title, string description)
    {
        if (PlayerPrefs.GetInt($"Achievement_{id}", 0) == 1)
            return;

        PlayerPrefs.SetInt($"Achievement_{id}", 1);
        PlayerPrefs.Save();
        ShowToast(title, description);
        RefreshAchievementPanel();
        Debug.Log($"Prestasi diraih: {title} - {description}");
    }

    private static string GetCropUnlockKey(CropData crop)
    {
        return $"Achievement_Crop_{crop.name}";
    }

    public void ToggleAchievementPanel()
    {
        if (achievementPanel != null)
            achievementPanel.SetActive(!achievementPanel.activeSelf);
    }

    public void OpenAchievementPanel()
    {
        if (achievementPanel != null)
            achievementPanel.SetActive(true);
    }

    public void CloseAchievementPanel()
    {
        if (achievementPanel != null)
            achievementPanel.SetActive(false);
    }

    public void HideAchievementToast()
    {
        if (achievementToastPanel != null)
            achievementToastPanel.SetActive(false);
    }

    private void RefreshAchievementPanel()
    {
        if (achievementStatusTexts == null)
            return;

        for (int i = 0; i < achievementStatusTexts.Length && i < AchievementIds.Length; i++)
        {
            if (achievementStatusTexts[i] == null)
                continue;

            bool achieved = PlayerPrefs.GetInt($"Achievement_{AchievementIds[i]}", 0) == 1;
            achievementStatusTexts[i].text = $"{AchievementTitles[i]}  |  {(achieved ? "TERBUKA" : "TERKUNCI")}";
            achievementStatusTexts[i].color = achieved ? new Color(0.72f, 0.94f, 0.68f) : new Color(0.82f, 0.84f, 0.8f);
        }
    }

    private void ResolveAchievementStatusTexts()
    {
        bool hasAllReferences = achievementStatusTexts != null
            && achievementStatusTexts.Length >= AchievementIds.Length;
        if (hasAllReferences)
        {
            for (int i = 0; i < AchievementIds.Length; i++)
            {
                if (achievementStatusTexts[i] == null)
                {
                    hasAllReferences = false;
                    break;
                }
            }
        }

        if (hasAllReferences || achievementPanel == null)
            return;

        TMP_Text[] panelTexts = achievementPanel.GetComponentsInChildren<TMP_Text>(true);
        if (panelTexts.Length < AchievementIds.Length)
        {
            Debug.LogWarning("Panel prestasi membutuhkan 5 TMP Text untuk menampilkan daftar capaian.", this);
            return;
        }

        achievementStatusTexts = new TMP_Text[AchievementIds.Length];
        int firstStatusText = panelTexts.Length - AchievementIds.Length;
        for (int i = 0; i < AchievementIds.Length; i++)
            achievementStatusTexts[i] = panelTexts[firstStatusText + i];
    }

    private void ShowToast(string title, string description)
    {
        if (achievementToastPanel == null || achievementToastText == null)
            return;

        achievementToastText.text = $"PRESTASI DIRAIH\n{title}\n{description}";
        achievementToastPanel.SetActive(true);
        if (hideToastRoutine != null)
            StopCoroutine(hideToastRoutine);
        hideToastRoutine = StartCoroutine(HideToastAfterDelay());
    }

    private IEnumerator HideToastAfterDelay()
    {
        yield return new WaitForSecondsRealtime(toastDuration);
        if (achievementToastPanel != null)
            achievementToastPanel.SetActive(false);
        hideToastRoutine = null;
    }
}