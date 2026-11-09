using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class VillageProgressUI : MonoBehaviour
{
    [Header("Syarat Tanaman Hidup")]
    [SerializeField, Min(1)] private int targetLivingPlants = 100;

    [SerializeField, TextArea(2, 3)]
    private string plantRequirementDescription = "Pertahankan minimal 100 tanaman tetap hidup.";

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

    public bool IsCompleted { get; private set; }
    public float OverallProgress { get; private set; }

    private const float MaximumISPU = 500f;

    private void Awake()
    {
        LockSlider(overallProgressBar);
        LockSlider(plantProgressBar);
        LockSlider(ispuProgressBar);
    }

    private void OnEnable()
    {
        GridTile.OnPlantPopulationChanged += RefreshProgress;
        ISPUManager.OnISPUChanged += HandleISPUChanged;
        EnvironmentalEventManager.OnChallengeFailed += HandleChallengeFailed;
        RefreshProgress();
    }

    private void OnDisable()
    {
        GridTile.OnPlantPopulationChanged -= RefreshProgress;
        ISPUManager.OnISPUChanged -= HandleISPUChanged;
        EnvironmentalEventManager.OnChallengeFailed -= HandleChallengeFailed;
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
        int livingPlants = GridTile.CountLivingPlants();
        float currentISPU = ISPUManager.Instance != null
            ? ISPUManager.Instance.CurrentISPU
            : MaximumISPU;
        float plantProgress = Mathf.Clamp01((float)livingPlants / Mathf.Max(1, targetLivingPlants));
        float ispuProgress = targetISPU >= MaximumISPU
            ? (currentISPU <= targetISPU ? 1f : 0f)
            : Mathf.Clamp01((MaximumISPU - currentISPU) / (MaximumISPU - targetISPU));
        float overallProgress = Mathf.Min(plantProgress, ispuProgress);
        OverallProgress = overallProgress;

        bool challengeFailed = EnvironmentalEventManager.Instance != null
            && EnvironmentalEventManager.Instance.IsChallengeFailed;
        IsCompleted = !challengeFailed
            && livingPlants >= targetLivingPlants
            && currentISPU <= targetISPU + 0.001f;

        SetSlider(overallProgressBar, overallProgress);
        SetSlider(plantProgressBar, plantProgress);
        SetSlider(ispuProgressBar, ispuProgress);

        if (overallProgressText != null)
            overallProgressText.text = $"Progress Desa: {overallProgress:P0}";

        if (plantProgressText != null)
            plantProgressText.text = $"Tanaman hidup: {livingPlants}/{targetLivingPlants}";

        if (ispuProgressText != null)
            ispuProgressText.text = $"ISPU: {currentISPU:0.0}/{targetISPU:0.0}";

        if (plantRequirementText != null)
            plantRequirementText.text = plantRequirementDescription;

        if (ispuRequirementText != null)
            ispuRequirementText.text = ispuRequirementDescription;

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
