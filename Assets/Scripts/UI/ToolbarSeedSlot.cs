using UnityEngine;

public class ToolbarSeedSlot : MonoBehaviour
{
    [SerializeField] private CropData crop;

    /// <summary>Akses publik ke crop slot ini, dipakai ToolbarSlotDrag buat nuker isi slot.</summary>
    public CropData Crop
    {
        get => crop;
        set => crop = value;
    }

    private void OnMouseDown()
    {
        if (crop == null) return;
        GridTile.SelectCrop(crop);
    }

    public void SelectThisSeed()
    {
        if (crop == null) return;
        GridTile.SelectCrop(crop);
    }
}