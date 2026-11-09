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
    [SerializeField] private string noSeedText = "Tidak ada dipilih";

    private void Awake()
    {
        if (seedNameText == null)
        {
            seedNameText = GetComponentInChildren<TextMeshProUGUI>();
        }

        if (string.IsNullOrWhiteSpace(noSeedText) || noSeedText == "Tidak ada bibit dipilih")
            noSeedText = "Tidak ada dipilih";

        if (seedNameText != null)
        {
            seedNameText.enableWordWrapping = false;
            seedNameText.overflowMode = TextOverflowModes.Overflow;
            seedNameText.alignment = TextAlignmentOptions.Center;
        }

        RefreshDisplay();
    }

    private void OnEnable()
    {
        GridTile.OnSelectedCropChanged += HandleCropChanged;
        GridTile.OnSelectedToolChanged += HandleToolChanged;
        InventoryItem.OnSelectionChanged += HandleInventorySelectionChanged;
        InventoryPanelUI.EmptySlotSelectionChanged += HandleEmptySlotSelectionChanged;
        RefreshDisplay();
    }

    private void OnDisable()
    {
        GridTile.OnSelectedCropChanged -= HandleCropChanged;
        GridTile.OnSelectedToolChanged -= HandleToolChanged;
        InventoryItem.OnSelectionChanged -= HandleInventorySelectionChanged;
        InventoryPanelUI.EmptySlotSelectionChanged -= HandleEmptySlotSelectionChanged;
    }

    private void HandleCropChanged(CropData crop) => RefreshDisplay();
    private void HandleToolChanged(ToolType tool) => RefreshDisplay();
    private void HandleInventorySelectionChanged(InventoryItem item) => RefreshDisplay();
    private void HandleEmptySlotSelectionChanged(int index) => RefreshDisplay();

    /// <summary>Cek CropData dulu, kalau kosong baru cek ToolType, kalau dua-duanya kosong tampilin teks default.</summary>
    private void RefreshDisplay()
    {
        if (seedNameText == null) return;

        if (InventoryPanelUI.SelectedEmptySlotIndex >= 0)
        {
            seedNameText.text = "Slot kosong dipilih";
            return;
        }

        ToolType tool = GridTile.SelectedTool;
        if (tool != ToolType.None)
        {
            seedNameText.text = GridTile.GetToolDisplayName(tool);
            return;
        }

        InventoryItem selectedItem = InventoryItem.Selected;
        if (selectedItem != null && selectedItem.item != null)
        {
            seedNameText.text = selectedItem.item.itemName;
            return;
        }

        CropData crop = GridTile.SelectedCropToPlant;
        if (crop != null)
        {
            seedNameText.text = crop.GetSeedName();
        }
        else
        {
            seedNameText.text = noSeedText;
        }
    }
}