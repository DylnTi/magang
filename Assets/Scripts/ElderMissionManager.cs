using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class ElderMissionManager : MonoBehaviour
{
    private const string MissionStageKey = "ElderMission_Stage";
    private const string IntroNotificationShownKey = "ElderMission_IntroNotificationShown";
    private const int FinalStage = 4;

    private static readonly string[] MissionTitles =
    {
        "Tanam bibit pertama",
        "Rawat tanaman pertama",
        "Kumpulkan panen pertama",
        "Pulihkan Desa Wanasari"
    };

    private static readonly string[] ElderMessages =
    {
        "Cangkul kebun Nenek dan tanam bibit pertamamu.",
        "Bibit itu perlu dirawat. Siram tanaman pertamamu.",
        "Tanamanmu sudah tumbuh. Kumpulkan hasil panen pertamamu.",
        "Terus hijaukan desa dan pulihkan kualitas udaranya."
    };

    [Header("Panel Misi dan Pencapaian")]
    [SerializeField] private GameObject journalPanel;
    [SerializeField] private GameObject elderMissionPanel;
    [SerializeField] private GameObject achievementPanel;
    [SerializeField] private Button openJournalButton;
    [SerializeField] private Button elderMissionTabButton;
    [SerializeField] private Button achievementTabButton;
    [SerializeField] private Button closeJournalButton;

    [Header("Teks Misi Tetua")]
    [SerializeField] private TMP_Text missionTitleText;
    [SerializeField] private TMP_Text elderMessageText;
    [SerializeField] private TMP_Text objectiveText;
    [SerializeField] private TMP_Text missionProgressText;
    [SerializeField] private TMP_Text nextMissionText;
    [SerializeField] private Slider missionProgressSlider;
    [SerializeField] private VillageProgressUI villageProgress;

    [Header("Notifikasi Misi")]
    [SerializeField] private GameObject notificationPanel;
    [SerializeField] private TMP_Text notificationText;
    [SerializeField, Min(0.1f)] private float notificationDuration = 3f;

    public static bool IsNotificationPausing { get; private set; }

    private int currentStage;
    private Coroutine notificationRoutine;
    private float timeScaleBeforeNotification = 1f;
    private float lastDisplayedVillageProgress = float.NaN;

    private void Awake()
    {
        currentStage = Mathf.Clamp(PlayerPrefs.GetInt(MissionStageKey, 0), 0, FinalStage);

        if (journalPanel != null)
            journalPanel.SetActive(false);
        if (notificationPanel != null)
            notificationPanel.SetActive(false);
    }

    private void OnEnable()
    {
        GridTile.OnCropPlanted += HandleCropPlanted;
        GridTile.OnCropWatered += HandleCropWatered;
        InventoryManager.OnHarvestCollected += HandleHarvestCollected;

        if (openJournalButton != null)
            openJournalButton.onClick.AddListener(OpenJournal);
        if (elderMissionTabButton != null)
            elderMissionTabButton.onClick.AddListener(ShowElderMissionTab);
        if (achievementTabButton != null)
            achievementTabButton.onClick.AddListener(ShowAchievementTab);
        if (closeJournalButton != null)
            closeJournalButton.onClick.AddListener(CloseJournal);
    }

    private void Start()
    {
        RefreshMissionUI();

        if (currentStage == 0 && PlayerPrefs.GetInt(IntroNotificationShownKey, 0) == 0)
            StartCoroutine(ShowIntroNotificationAfterGameplayGuide());
    }

    private IEnumerator ShowIntroNotificationAfterGameplayGuide()
    {
        while (IntroDialogueController.IsGameplayGuideActive)
            yield return null;

        if (currentStage != 0 || PlayerPrefs.GetInt(IntroNotificationShownKey, 0) != 0)
            yield break;

        PlayerPrefs.SetInt(IntroNotificationShownKey, 1);
        PlayerPrefs.Save();
        ShowNotification($"Tetua Desa: {ElderMessages[0]}");
    }

    private void Update()
    {
        if (currentStage != 3 || villageProgress == null)
            return;

        if (villageProgress.IsCompleted)
        {
            CompleteCurrentStage();
            return;
        }

        if (float.IsNaN(lastDisplayedVillageProgress)
            || !Mathf.Approximately(lastDisplayedVillageProgress, villageProgress.OverallProgress))
            RefreshMissionUI();
    }

    private void OnDisable()
    {
        GridTile.OnCropPlanted -= HandleCropPlanted;
        GridTile.OnCropWatered -= HandleCropWatered;
        InventoryManager.OnHarvestCollected -= HandleHarvestCollected;

        if (openJournalButton != null)
            openJournalButton.onClick.RemoveListener(OpenJournal);
        if (elderMissionTabButton != null)
            elderMissionTabButton.onClick.RemoveListener(ShowElderMissionTab);
        if (achievementTabButton != null)
            achievementTabButton.onClick.RemoveListener(ShowAchievementTab);
        if (closeJournalButton != null)
            closeJournalButton.onClick.RemoveListener(CloseJournal);

        StopNotificationAndRestoreTime();
    }

    public void OpenJournal()
    {
        if (journalPanel == null)
        {
            Debug.LogError("[ElderMission] Journal Panel belum dihubungkan.", this);
            return;
        }

        ShowElderMissionTab();
    }

    public void ShowElderMissionTab()
    {
        if (journalPanel != null)
            journalPanel.SetActive(true);
        if (elderMissionPanel != null)
            elderMissionPanel.SetActive(true);
        if (achievementPanel != null)
            achievementPanel.SetActive(false);
    }

    public void ShowAchievementTab()
    {
        if (journalPanel != null)
            journalPanel.SetActive(true);
        if (elderMissionPanel != null)
            elderMissionPanel.SetActive(false);
        if (achievementPanel != null)
            achievementPanel.SetActive(true);
    }

    public void CloseJournal()
    {
        if (journalPanel != null)
        {
            journalPanel.SetActive(false);
            return;
        }

        if (elderMissionPanel != null)
            elderMissionPanel.SetActive(false);
        if (achievementPanel != null)
            achievementPanel.SetActive(false);
    }

    public static void ResetSavedProgress()
    {
        PlayerPrefs.DeleteKey(MissionStageKey);
        PlayerPrefs.DeleteKey(IntroNotificationShownKey);
        PlayerPrefs.Save();
    }

    private void HandleCropPlanted(CropData crop)
    {
        if (currentStage == 0 && crop != null)
            CompleteCurrentStage();
    }

    private void HandleCropWatered(CropData crop)
    {
        if (currentStage == 1 && crop != null)
            CompleteCurrentStage();
    }

    private void HandleHarvestCollected(CropData crop, int amount)
    {
        if (currentStage == 2 && crop != null && amount > 0)
            CompleteCurrentStage();
    }

    private void CompleteCurrentStage()
    {
        if (currentStage >= FinalStage)
            return;

        currentStage++;
        PlayerPrefs.SetInt(MissionStageKey, currentStage);
        PlayerPrefs.Save();
        RefreshMissionUI();

        string message = currentStage < FinalStage
            ? $"Misi baru dari Tetua: {ElderMessages[currentStage]}"
            : "Tetua Desa: Berkat kerja kerasmu, Wanasari kini pulih. Terima kasih!";
        ShowNotification(message);
    }

    private void RefreshMissionUI()
    {
        bool missionComplete = currentStage >= FinalStage;
        int displayStage = Mathf.Clamp(currentStage, 0, FinalStage - 1);

        if (missionTitleText != null)
            missionTitleText.text = missionComplete ? "Misi Tetua selesai" : MissionTitles[displayStage];
        if (elderMessageText != null)
            elderMessageText.text = missionComplete
                ? "Tetua Desa bangga atas usahamu membantu Wanasari."
                : ElderMessages[displayStage];
        if (objectiveText != null)
            objectiveText.text = missionComplete
                ? "Semua misi utama telah diselesaikan."
                : GetObjectiveText(displayStage);
        if (missionProgressText != null)
            missionProgressText.text = missionComplete
                ? "Selesai"
                : displayStage == 3
                    ? GetVillageProgressText()
                    : "0/1";
        if (nextMissionText != null)
            nextMissionText.text = missionComplete
                ? "Semua misi utama selesai."
                : currentStage < FinalStage - 1
                    ? $"Berikutnya: {MissionTitles[currentStage + 1]}"
                    : "Ini misi utama terakhir.";
        if (missionProgressSlider != null)
        {
            missionProgressSlider.minValue = 0f;
            missionProgressSlider.maxValue = 1f;
            missionProgressSlider.interactable = false;
            float progress = missionComplete
                ? 1f
                : displayStage == 3 && villageProgress != null
                    ? villageProgress.OverallProgress * 1f
                    : 0f;
            missionProgressSlider.SetValueWithoutNotify(progress);
        }

        lastDisplayedVillageProgress = displayStage == 3 && villageProgress != null
            ? villageProgress.OverallProgress
            : float.NaN;
    }

    private string GetObjectiveText(int stage)
    {
        return stage switch
        {
            0 => "Tanam satu bibit di kebun.",
            1 => "Siram tanaman yang sudah kamu tanam.",
            2 => "Ambil hasil panen pertama dari kebun.",
            3 => "Selesaikan semua target pada Progress Desa.",
            _ => string.Empty
        };
    }

    private string GetVillageProgressText()
    {
        if (villageProgress == null)
            return "Lihat panel Progress Desa.";

        return villageProgress.OverallProgress.ToString("P0");
    }

    private void ShowNotification(string message)
    {
        if (notificationPanel == null || notificationText == null)
        {
            Debug.LogWarning("[ElderMission] Hubungkan Notification Panel dan Notification Text di Inspector.", this);
            return;
        }

        if (notificationRoutine != null)
            StopCoroutine(notificationRoutine);

        notificationText.text = message;
        notificationPanel.SetActive(true);
        timeScaleBeforeNotification = Time.timeScale;
        IsNotificationPausing = true;
        Time.timeScale = 0f;
        notificationRoutine = StartCoroutine(HideNotificationAfterDelay());
    }

    private IEnumerator HideNotificationAfterDelay()
    {
        yield return new WaitForSecondsRealtime(notificationDuration);
        StopNotificationAndRestoreTime();
    }

    private void StopNotificationAndRestoreTime()
    {
        if (notificationRoutine != null)
        {
            StopCoroutine(notificationRoutine);
            notificationRoutine = null;
        }

        if (notificationPanel != null)
            notificationPanel.SetActive(false);

        if (IsNotificationPausing)
        {
            Time.timeScale = timeScaleBeforeNotification;
            IsNotificationPausing = false;
        }
    }
}
