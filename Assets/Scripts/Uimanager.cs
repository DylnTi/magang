using UnityEngine;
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
    [SerializeField] private TextMeshProUGUI textHari;
    [SerializeField] private TextMeshProUGUI textJam;
    [SerializeField] private TextMeshProUGUI textEnvironmentalEvent;
    [SerializeField] private TextMeshProUGUI textEnvironmentalEventDescription;

    private static readonly Color GoodStatusColor = new Color32(0, 184, 0, 255);
    private static readonly Color ModerateStatusColor = new Color32(0, 0, 184, 255);
    private static readonly Color UnhealthyStatusColor = new Color32(184, 184, 0, 255);
    private static readonly Color VeryUnhealthyStatusColor = new Color32(184, 0, 0, 255);
    private static readonly Color DangerousStatusColor = Color.black;

    private void OnEnable()
    {
        ISPUManager.OnISPUChanged += UpdateISPUUI;
        GameTimeManager.OnTimeChanged += UpdateGameTimeUI;
        EnvironmentalEventManager.OnEventStarted += UpdateEnvironmentalEventUI;
        EnvironmentalEventManager.OnChallengeFailed += UpdateChallengeFailedUI;

        // Sinkronkan langsung jika ISPUManager sudah aktif duluan
        if (ISPUManager.Instance != null)
        {
            float value = ISPUManager.Instance.CurrentISPU;
            UpdateISPUUI(value, ISPUManager.Instance.GetStatusText(value));
        }

        if (GameTimeManager.Instance != null)
        {
            GameTimeManager time = GameTimeManager.Instance;
            UpdateGameTimeUI(time.CurrentDay, time.CurrentHour, time.CurrentMinute);
        }

        if (EnvironmentalEventManager.Instance != null && EnvironmentalEventManager.Instance.CurrentEvent != null)
        {
            int day = GameTimeManager.Instance != null ? GameTimeManager.Instance.CurrentDay : 1;
            UpdateEnvironmentalEventUI(EnvironmentalEventManager.Instance.CurrentEvent, day);
        }

        if (EnvironmentalEventManager.Instance != null
            && EnvironmentalEventManager.Instance.IsChallengeFailed)
        {
            UpdateChallengeFailedUI(EnvironmentalEventManager.Instance.ChallengeFailureReason);
        }
    }

    private void OnDisable()
    {
        ISPUManager.OnISPUChanged -= UpdateISPUUI;
        GameTimeManager.OnTimeChanged -= UpdateGameTimeUI;
        EnvironmentalEventManager.OnEventStarted -= UpdateEnvironmentalEventUI;
        EnvironmentalEventManager.OnChallengeFailed -= UpdateChallengeFailedUI;
    }

    private void UpdateISPUUI(float newISPU, string statusText)
    {
        if (textISPUValue != null)
            textISPUValue.text = $"ISPU: {newISPU:0.0}";

        if (textISPUStatus != null)
        {
            textISPUStatus.text = statusText;
            textISPUStatus.color = GetColorForStatus(statusText);
        }

    }

    private void UpdateGameTimeUI(int day, int hour, int minute)
    {
        if (textHari != null)
            textHari.text = $"Hari {day}";

        if (textJam != null)
            textJam.text = $"{hour:00}:{minute:00}";
    }

    private void UpdateEnvironmentalEventUI(EnvironmentalEventData eventData, int day)
    {
        if (eventData == null) return;
        if (EnvironmentalEventManager.Instance != null && EnvironmentalEventManager.Instance.IsChallengeFailed)
            return;

        if (textEnvironmentalEvent != null)
            textEnvironmentalEvent.text = eventData.eventName;

        if (textEnvironmentalEventDescription != null)
            textEnvironmentalEventDescription.text = eventData.description;
    }

    private void UpdateChallengeFailedUI(string reason)
    {
        if (textEnvironmentalEvent != null)
            textEnvironmentalEvent.text = "Challenge Gagal";

        if (textEnvironmentalEventDescription != null)
            textEnvironmentalEventDescription.text = reason;
    }

    private Color GetColorForStatus(string status)
    {
        return status switch
        {
            "Baik" => GoodStatusColor,
            "Sedang" => ModerateStatusColor,
            "Tidak Sehat" => UnhealthyStatusColor,
            "Sangat Tidak Sehat" => VeryUnhealthyStatusColor,
            "Berbahaya" => DangerousStatusColor,
            _ => Color.black
        };
    }
}