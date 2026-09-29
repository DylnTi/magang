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

    [Header("Warna per Status (opsional)")]
    [SerializeField] private Color colorBaik = Color.green;
    [SerializeField] private Color colorSedang = Color.yellow;
    [SerializeField] private Color colorTidakSehat = new Color(1f, 0.5f, 0f);
    [SerializeField] private Color colorBerbahaya = Color.red;

    private void OnEnable()
    {
        ISPUManager.OnISPUChanged += UpdateISPUUI;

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