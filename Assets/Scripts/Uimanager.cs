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

    [Header("Warna per Status (opsional)")]
    [SerializeField] private Color colorBaik = Color.green;
    [SerializeField] private Color colorSedang = Color.yellow;
    [SerializeField] private Color colorTidakSehat = new Color(1f, 0.5f, 0f);
    [SerializeField] private Color colorBerbahaya = Color.red;

    private void OnEnable()
    {
        ISPUManager.OnISPUChanged += UpdateISPUUI;
        GameTimeManager.OnTimeChanged += UpdateGameTimeUI;
        EnvironmentalEventManager.OnEventStarted += UpdateEnvironmentalEventUI;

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
    }

    private void OnDisable()
    {
        ISPUManager.OnISPUChanged -= UpdateISPUUI;
        GameTimeManager.OnTimeChanged -= UpdateGameTimeUI;
        EnvironmentalEventManager.OnEventStarted -= UpdateEnvironmentalEventUI;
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

        if (textEnvironmentalEvent != null)
            textEnvironmentalEvent.text = $"Hari {day}: {eventData.eventName}";

        if (textEnvironmentalEventDescription != null)
            textEnvironmentalEventDescription.text = eventData.description;
    }

    private Color GetColorForStatus(string status)
    {
        return status switch
        {
            "Baik" => colorBaik,
            "Sedang" => colorSedang,
            "Tidak Sehat" => colorTidakSehat,
            _ => colorBerbahaya // Berbahaya
        };
    }
}