using TMPro;
using UnityEngine;

/// <summary>
/// Menampilkan nama bibit ATAU alat yang sedang aktif dipilih oleh player.
/// Dipasang di panel UI yang berisi TextMeshProUGUI.
/// </summary>
public class SelectedSeedUI : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI seedNameText;

    [Header("Display")]
    [SerializeField] private string noSeedText = "Tidak ada bibit dipilih";
    private string selectedHarvestName;

    private void Awake()
    {
        if (seedNameText == null)
        {
            seedNameText = GetComponentInChildren<TextMeshProUGUI>();
        }

        if (string.IsNullOrWhiteSpace(noSeedText))
            noSeedText = "Tidak ada bibit dipilih";

        seedNameText.enableWordWrapping = false;
        seedNameText.overflowMode = TextOverflowModes.Overflow;
        seedNameText.alignment = TextAlignmentOptions.Center;

        RefreshDisplay();
    }

    private void OnEnable()
    {
        GridTile.OnSelectedCropChanged += HandleCropChanged;
        GridTile.OnSelectedToolChanged += HandleToolChanged;
        InventoryItem.OnSelectedHarvestNameChanged += HandleHarvestNameChanged;
    }

    private void OnDisable()
    {
        GridTile.OnSelectedCropChanged -= HandleCropChanged;
        GridTile.OnSelectedToolChanged -= HandleToolChanged;
        InventoryItem.OnSelectedHarvestNameChanged -= HandleHarvestNameChanged;
    }

    private void HandleCropChanged(CropData crop)
    {
        selectedHarvestName = null;
        RefreshDisplay();
    }

    private void HandleToolChanged(ToolType tool)
    {
        selectedHarvestName = null;
        RefreshDisplay();
    }

    private void HandleHarvestNameChanged(string harvestName)
    {
        selectedHarvestName = harvestName;
        RefreshDisplay();
    }

    /// <summary>Cek CropData dulu, kalau kosong baru cek ToolType, kalau dua-duanya kosong tampilin teks default.</summary>
    private void RefreshDisplay()
    {
        if (seedNameText == null) return;

        if (!string.IsNullOrWhiteSpace(selectedHarvestName))
        {
            seedNameText.text = selectedHarvestName;
            return;
        }

        CropData crop = GridTile.SelectedCropToPlant;
        ToolType tool = GridTile.SelectedTool;

        if (crop != null)
        {
            seedNameText.text = crop.GetSeedName();
        }
        else if (tool != ToolType.None)
        {
            seedNameText.text = GridTile.GetToolDisplayName(tool);
        }
        else
        {
            seedNameText.text = noSeedText;
        }
    }
}