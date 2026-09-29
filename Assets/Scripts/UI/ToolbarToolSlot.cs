using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Slot Toolbar untuk ALAT (Cangkul = ToolType.Hoe, Penyiram = ToolType.WateringCan),
/// beda dari ToolbarSeedSlot yang khusus buat bibit tanaman (CropData).
/// Pasang di slot Toolbar yang mewakili alat, bukan tanaman.
/// </summary>
public class ToolbarToolSlot : MonoBehaviour
{
    [Tooltip("Pilih alat apa yang diwakili slot ini: Hoe = Cangkul, WateringCan = penyiram")]
    [SerializeField] private ToolType tool;

    /// <summary>Akses publik ke tool slot ini, dipakai ToolbarSlotDrag buat nuker isi slot.</summary>
    public ToolType Tool
    {
        get => tool;
        set => tool = value;
    }

    private void OnMouseDown()
    {
        SelectThisTool();
    }

    private void Awake()
    {
        Button button = GetComponent<Button>();
        if (button != null)
            button.onClick.AddListener(SelectThisTool);
    }

    /// <summary>Dipanggil dari Button OnClick() di Inspector.</summary>
    public void SelectThisTool()
    {
        GridTile.SelectTool(tool);
    }
}