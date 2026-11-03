using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class AchievementManager : MonoBehaviour
{
    private const string HarvestCountKey = "Achievement_HarvestCount";
    private const string PlantedCountKey = "Achievement_PlantedCount";
    private static readonly string[] AchievementIds =
    {
        "green_beginner", "herbal_farmer", "productive_villager", "healthy_village", "wanasari_hero"
    };
    private static readonly string[] AchievementTitles =
    {
        "Pemula Hijau", "Hasil Panen Semua", "Warga Produktif", "Desa Sehat", "Pahlawan Wanasari"
    };
    [SerializeField, TextArea] private string[] achievementRequirements =
    {
        "Tanam 50 tanaman (semua jenis)", "Panen hasil (semua jenis)", "Panen 500 hasil (semua jenis)",
        "Turunkan ISPU ke bawah 80", "Turunkan ISPU ke bawah 100"
    };

    [Header("Target Pencapaian")]
    [SerializeField, Min(1)] private int plantsRequired = 50;
    [SerializeField, Min(1)] private int harvestRequiredForFirst = 100;
    [SerializeField, Min(1)] private int harvestRequiredForSecond = 500;
    [SerializeField, Min(0f)] private float healthyVillageISPUTarget = 80f;
    [SerializeField, Min(0f)] private float wanasariHeroISPUTarget = 100f;

    [Header("UI Prestasi Manual")]
    [SerializeField] private Button togglePanelButton;
    [SerializeField] private GameObject achievementPanel;
    [SerializeField] private Slider[] achievementProgressSliders = new Slider[5];
    [SerializeField] private TMP_Text[] achievementStatusTexts = new TMP_Text[5];
    [SerializeField] private TMP_Text[] achievementDescriptionTexts = new TMP_Text[5];
    [SerializeField] private GameObject[] unlockedIndicators = new GameObject[5];
    [SerializeField] private GameObject[] lockedIndicators = new GameObject[5];

    private int plantedCount;
    private int harvestCount;
    private float previousISPU = float.NaN;
    private static AchievementManager Instance { get; set; }

    private void Awake()
    {
        NormalizeAchievementRequirements();

        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        harvestCount = PlayerPrefs.GetInt(HarvestCountKey, 0);
        plantedCount = PlayerPrefs.GetInt(PlantedCountKey, 0);
        previousISPU = ISPUManager.Instance != null ? ISPUManager.Instance.CurrentISPU : float.NaN;
    }

    private void OnValidate()
    {
        NormalizeAchievementRequirements();
    }

    private void NormalizeAchievementRequirements()
    {
        plantsRequired = Mathf.Max(1, plantsRequired);
        harvestRequiredForFirst = Mathf.Max(1, harvestRequiredForFirst);
        harvestRequiredForSecond = Mathf.Max(1, harvestRequiredForSecond);
        healthyVillageISPUTarget = Mathf.Clamp(healthyVillageISPUTarget, 0f, 499.99f);
        wanasariHeroISPUTarget = Mathf.Clamp(wanasariHeroISPUTarget, 0f, 499.99f);

        if (achievementRequirements == null || achievementRequirements.Length < AchievementIds.Length)
        {
            achievementRequirements = new[]
            {
                "Tanam 50 tanaman (semua jenis)",
                "Panen hasil (semua jenis)",
                "Panen 500 hasil (semua jenis)",
                "Turunkan ISPU ke bawah 80",
                "Turunkan ISPU ke bawah 100"
            };
            return;
        }

        achievementRequirements[0] = $"Tanam {plantsRequired} tanaman (semua jenis)";
        achievementRequirements[1] = $"Panen {harvestRequiredForFirst} hasil (semua jenis)";
        achievementRequirements[2] = $"Panen {harvestRequiredForSecond} hasil (semua jenis)";
        achievementRequirements[3] = $"Turunkan ISPU ke bawah {healthyVillageISPUTarget:0.##}";
        achievementRequirements[4] = $"Turunkan ISPU ke bawah {wanasariHeroISPUTarget:0.##}";
    }

    private void OnEnable()
    {
        InventoryManager.OnHarvestCollected += HandleHarvestCollected;
        GridTile.OnCropPlanted += HandleCropPlanted;
        ISPUManager.OnISPUChanged += HandleISPUChanged;
        GameTimeManager.OnDayChanged += HandleDayChanged;
        if (togglePanelButton != null)
            togglePanelButton.onClick.AddListener(ToggleAchievementPanel);
    }

    private void Start()
    {
        CheckPlantingAchievement();
        CheckHundredHarvestAchievement();
        CheckHarvestAchievement();
        if (ISPUManager.Instance != null)
            HandleISPUChanged(ISPUManager.Instance.CurrentISPU, null);

        RefreshAchievementProgressSliders();
        RefreshAchievementPanel();
    }

    private void OnDisable()
    {
        InventoryManager.OnHarvestCollected -= HandleHarvestCollected;
        GridTile.OnCropPlanted -= HandleCropPlanted;
        ISPUManager.OnISPUChanged -= HandleISPUChanged;
        GameTimeManager.OnDayChanged -= HandleDayChanged;
        if (togglePanelButton != null)
            togglePanelButton.onClick.RemoveListener(ToggleAchievementPanel);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void HandleHarvestCollected(CropData crop, int amount)
    {
        if (crop == null || amount <= 0)
            return;

        harvestCount += amount;
        PlayerPrefs.SetInt(HarvestCountKey, harvestCount);
        RefreshAchievementProgressSliders();
        CheckHundredHarvestAchievement();
        CheckHarvestAchievement();
    }

    private void HandleCropPlanted(CropData crop)
    {
        if (crop == null)
            return;

        plantedCount++;
        PlayerPrefs.SetInt(PlantedCountKey, plantedCount);
        RefreshAchievementProgressSliders();
        CheckPlantingAchievement();
    }

    private void HandleDayChanged(int day)
    {
        ResetAchievementProgress();
    }

    private void HandleISPUChanged(float value, string status)
    {
        if (!float.IsNaN(previousISPU) && !Mathf.Approximately(value, previousISPU))
        {
            if (value < wanasariHeroISPUTarget)
                Award("wanasari_hero", "Pahlawan Wanasari", "Menurunkan ISPU ke bawah 100.");

            if (value < healthyVillageISPUTarget)
                Award("healthy_village", "Desa Sehat", "Menurunkan ISPU ke bawah 80.");
        }

        previousISPU = value;
        RefreshAchievementProgressSliders(value);
    }

    private void CheckPlantingAchievement()
    {
        if (plantedCount >= plantsRequired)
            Award("green_beginner", "Pemula Hijau", "Menanam 50 tanaman.");
    }

    private void CheckHundredHarvestAchievement()
    {
        if (harvestCount >= harvestRequiredForFirst)
            Award("herbal_farmer", AchievementTitles[1], "Memanen 100 hasil dari semua jenis tanaman.");
    }

    private void CheckHarvestAchievement()
    {
        if (harvestCount >= harvestRequiredForSecond)
            Award("productive_villager", "Warga Produktif", "Memanen 500 hasil.");
    }

    private void Award(string id, string title, string description)
    {
        if (PlayerPrefs.GetInt($"Achievement_{id}", 0) == 1)
            return;

        PlayerPrefs.SetInt($"Achievement_{id}", 1);
        PlayerPrefs.Save();
        RefreshAchievementProgressSliders();
        RefreshAchievementPanel();
        Debug.Log($"Prestasi diraih: {title} - {description}");
    }

    [ContextMenu("Reset Achievement Progress")]
    public void ResetAchievementProgress()
    {
        ResetSavedProgress();
    }

    public static void ResetSavedProgress()
    {
        ClearAchievementProgressData();
        PlayerPrefs.Save();
        if (Instance == null)
            return;

        Instance.harvestCount = 0;
        Instance.plantedCount = 0;
        Instance.RefreshAchievementProgressSliders();
        Instance.RefreshAchievementPanel();
    }

    private static void ClearAchievementProgressData()
    {
        PlayerPrefs.DeleteKey(HarvestCountKey);
        PlayerPrefs.DeleteKey(PlantedCountKey);
        foreach (string achievementId in AchievementIds)
            PlayerPrefs.DeleteKey($"Achievement_{achievementId}");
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

    private void RefreshAchievementPanel()
    {
        for (int i = 0; i < AchievementIds.Length; i++)
        {
            bool achieved = PlayerPrefs.GetInt($"Achievement_{AchievementIds[i]}", 0) == 1;
            if (achievementStatusTexts != null && i < achievementStatusTexts.Length && achievementStatusTexts[i] != null)
                achievementStatusTexts[i].text = AchievementTitles[i];

            if (achievementDescriptionTexts != null
                && i < achievementDescriptionTexts.Length
                && achievementDescriptionTexts[i] != null
                && achievementRequirements != null
                && i < achievementRequirements.Length)
                achievementDescriptionTexts[i].text = achievementRequirements[i];

            if (unlockedIndicators != null && i < unlockedIndicators.Length && unlockedIndicators[i] != null)
                unlockedIndicators[i].SetActive(achieved);
            if (lockedIndicators != null && i < lockedIndicators.Length && lockedIndicators[i] != null)
                lockedIndicators[i].SetActive(!achieved);
        }
    }

    private void RefreshAchievementProgressSliders(float currentISPU = float.NaN)
    {
        if (achievementProgressSliders == null)
            return;

        if (float.IsNaN(currentISPU))
            currentISPU = ISPUManager.Instance != null ? ISPUManager.Instance.CurrentISPU : 0f;

        float[] progress =
        {
            Mathf.Clamp01((float)plantedCount / plantsRequired),
            Mathf.Clamp01((float)harvestCount / harvestRequiredForFirst),
            Mathf.Clamp01((float)harvestCount / harvestRequiredForSecond),
            GetISPUProgress(currentISPU, healthyVillageISPUTarget),
            GetISPUProgress(currentISPU, wanasariHeroISPUTarget)
        };

        for (int i = 0; i < achievementProgressSliders.Length && i < progress.Length; i++)
        {
            Slider slider = achievementProgressSliders[i];
            if (slider == null)
                continue;

            slider.minValue = 0f;
            slider.maxValue = 1f;
            slider.wholeNumbers = false;
            slider.interactable = false;
            float value = PlayerPrefs.GetInt($"Achievement_{AchievementIds[i]}", 0) == 1
                ? 1f
                : progress[i];
            slider.SetValueWithoutNotify(value);
        }
    }

    private static float GetISPUProgress(float currentValue, float targetValue)
    {
        return Mathf.Clamp01((500f - currentValue) / Mathf.Max(0.01f, 500f - targetValue));
    }

}