using TMPro;
using UnityEngine;
using UnityEngine.Serialization;
using UnityEngine.UI;

public class VillageProgressUI : MonoBehaviour
{
    [Header("Target Tanaman yang Ditanam")]
    [SerializeField, Min(1), FormerlySerializedAs("targetLivingPlants")]
    private int targetPlantedPlants = 100;

    [SerializeField, TextArea(2, 3)]
    private string plantRequirementDescription = "Tanam total minimal 100 tanaman.";

    [Header("Syarat Kualitas Udara")]
    [SerializeField, Range(0f, 500f)] private float targetISPU = 0f;

    [SerializeField, TextArea(2, 3)]
    private string ispuRequirementDescription = "Turunkan ISPU hingga 0 atau lebih rendah.";

    [Header("UI (opsional)")]
    [SerializeField] private Slider overallProgressBar;
    [SerializeField] private Slider plantProgressBar;
    [SerializeField] private Slider ispuProgressBar;
    [SerializeField] private TMP_Text overallProgressText;
    [SerializeField] private TMP_Text plantProgressText;
    [SerializeField] private TMP_Text ispuProgressText;
    [SerializeField] private TMP_Text plantRequirementText;
    [SerializeField] private TMP_Text ispuRequirementText;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text residentHealthText;

    [Header("Tutup Panel")]
    [SerializeField, Tooltip("Opsional. Jika kosong, mencari GameObject bernama 'UI PROGRESS DESA'.")]
    private GameObject progressPanel;

    public bool IsCompleted { get; private set; }
    public float OverallProgress { get; private set; }

    private const float MaximumISPU = 500f;
    private const string ProgressPanelObjectName = "UI PROGRESS DESA";

    public void CloseProgressPanel()
    {
        GameObject panelToClose = progressPanel;
        if (panelToClose == null)
        {
            foreach (GameObject candidate in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (candidate.scene.IsValid()
                    && candidate.scene.isLoaded
                    && candidate.name == ProgressPanelObjectName)
                {
                    panelToClose = candidate;
                    break;
                }
            }
        }

        if (panelToClose == null)
        {
            Debug.LogError(
                $"[VillageProgressUI] Panel '{ProgressPanelObjectName}' tidak ditemukan. Hubungkan Progress Panel di Inspector.",
                this);
            return;
        }

        panelToClose.SetActive(false);
    }

    private void Awake()
    {
        LockSlider(overallProgressBar);
        LockSlider(plantProgressBar);
        LockSlider(ispuProgressBar);
        EnsureResidentHealthText();
    }

    private void OnEnable()
    {
        AchievementManager.OnPlantedCountChanged += HandlePlantedCountChanged;
        ISPUManager.OnISPUChanged += HandleISPUChanged;
        EnvironmentalEventManager.OnChallengeFailed += HandleChallengeFailed;
        RefreshProgress();
    }

    private void OnDisable()
    {
        AchievementManager.OnPlantedCountChanged -= HandlePlantedCountChanged;
        ISPUManager.OnISPUChanged -= HandleISPUChanged;
        EnvironmentalEventManager.OnChallengeFailed -= HandleChallengeFailed;
    }

    private void HandlePlantedCountChanged(int count)
    {
        RefreshProgress();
    }

    private void HandleISPUChanged(float value, string status)
    {
        RefreshProgress();
    }

    private void HandleChallengeFailed(string reason)
    {
        RefreshProgress();
    }

    private void RefreshProgress()
    {
        int plantedPlants = AchievementManager.TotalPlantedCount;
        float currentISPU = ISPUManager.Instance != null
            ? ISPUManager.Instance.CurrentISPU
            : MaximumISPU;
        float plantProgress = Mathf.Clamp01((float)plantedPlants / Mathf.Max(1, targetPlantedPlants));
        float ispuProgress = targetISPU >= MaximumISPU
            ? (currentISPU <= targetISPU ? 1f : 0f)
            : Mathf.Clamp01((MaximumISPU - currentISPU) / (MaximumISPU - targetISPU));
        float overallProgress = Mathf.Min(plantProgress, ispuProgress);
        OverallProgress = overallProgress;

        bool challengeFailed = EnvironmentalEventManager.Instance != null
            && EnvironmentalEventManager.Instance.IsChallengeFailed;
        IsCompleted = !challengeFailed
            && plantedPlants >= targetPlantedPlants
            && currentISPU <= targetISPU + 0.001f;

        SetSlider(overallProgressBar, overallProgress);
        SetSlider(plantProgressBar, plantProgress);
        SetSlider(ispuProgressBar, ispuProgress);

        if (overallProgressText != null)
            overallProgressText.text = $"Progress Desa: {overallProgress:P0}";

        if (plantProgressText != null)
            plantProgressText.text = $"Tanaman ditanam: {plantedPlants}/{targetPlantedPlants}";

        if (ispuProgressText != null)
            ispuProgressText.text = $"ISPU: {currentISPU:0.0}/{targetISPU:0.0}";

        plantRequirementDescription = $"Tanam total minimal {targetPlantedPlants} tanaman.";
        if (plantRequirementText != null)
            plantRequirementText.text = plantRequirementDescription;

        if (ispuRequirementText != null)
            ispuRequirementText.text = ispuRequirementDescription;

        if (residentHealthText != null)
            residentHealthText.text = $"Dampak Warga: {GetResidentImpact(currentISPU)}";

        if (statusText != null)
        {
            if (challengeFailed)
                statusText.text = "Challenge Gagal";
            else if (IsCompleted)
                statusText.text = "Desa Berhasil";
            else
                statusText.text = "Desa dalam Proses";
        }
    }

    private void EnsureResidentHealthText()
    {
        if (residentHealthText != null || statusText == null || statusText.transform.parent == null)
            return;

        GameObject labelObject = new GameObject(
            "Resident Environmental Status",
            typeof(RectTransform),
            typeof(CanvasRenderer),
            typeof(LayoutElement));
        labelObject.transform.SetParent(statusText.transform.parent, false);
        labelObject.transform.SetSiblingIndex(statusText.transform.GetSiblingIndex() + 1);

        RectTransform labelRect = labelObject.GetComponent<RectTransform>();
        RectTransform statusRect = statusText.rectTransform;
        labelRect.anchorMin = statusRect.anchorMin;
        labelRect.anchorMax = statusRect.anchorMax;
        labelRect.pivot = statusRect.pivot;
        labelRect.sizeDelta = new Vector2(statusRect.sizeDelta.x, 20f);
        labelRect.anchoredPosition = statusRect.anchoredPosition
            + Vector2.down * (statusRect.sizeDelta.y * 0.5f + 11f);

        LayoutElement layoutElement = labelObject.GetComponent<LayoutElement>();
        layoutElement.ignoreLayout = true;

        residentHealthText = labelObject.AddComponent<TextMeshProUGUI>();
        residentHealthText.font = statusText.font;
        residentHealthText.fontSharedMaterial = statusText.fontSharedMaterial;
        residentHealthText.fontSize = Mathf.Min(statusText.fontSize, 12f);
        residentHealthText.color = statusText.color;
        residentHealthText.alignment = statusText.alignment;
        residentHealthText.enableWordWrapping = false;
        residentHealthText.overflowMode = TextOverflowModes.Ellipsis;
        residentHealthText.raycastTarget = false;
    }

    private static string GetResidentImpact(float ispu)
    {
        if (ispu <= ISPUManager.GoodMaxISPU)
            return "udara kondusif.";
        if (ispu <= ISPUManager.ModerateMaxISPU)
            return "warga sensitif perlu waspada.";
        if (ispu <= ISPUManager.UnhealthyMaxISPU)
            return "kualitas udara kurang sehat.";
        if (ispu <= ISPUManager.VeryUnhealthyMaxISPU)
            return "kurangi aktivitas di luar.";
        return "hindari paparan udara luar.";
    }

    private static void LockSlider(Slider slider)
    {
        if (slider == null)
            return;

        slider.transition = Selectable.Transition.None;
        slider.interactable = false;
    }

    private static void SetSlider(Slider slider, float value)
    {
        if (slider != null)
        {
            LockSlider(slider);
            slider.value = value;
        }
    }
}
