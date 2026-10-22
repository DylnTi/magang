using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Ngatur tombol "Pakai" dan "Ambil", termasuk aksi keyboard F dan I.
///
/// PENTING soal penempatan: script ini HARUS ditempel di GameObject yang SELALU AKTIF
/// (misal "TopBar"), BUKAN di GameObject tombol "Pakai" itu sendiri - karena tombol
/// "Pakai" defaultnya nonaktif (uncheck), dan GameObject nonaktif gak bisa jalanin script.
/// </summary>
public class PakaiButtonUI : MonoBehaviour
{
    private static PakaiButtonUI activeController;

    [Header("Referensi")]
    [Tooltip("GameObject tombol 'Pakai' itu sendiri. Biarkan UNCHECK (nonaktif) di Hierarchy dari awal.")]
    [SerializeField] private GameObject pakaiButtonObject;

    [Tooltip("GameObject tombol 'Ambil'. Biarkan UNCHECK (nonaktif) di Hierarchy dari awal.")]
    [SerializeField] private GameObject ambilButtonObject;

    [Tooltip("Kosongkan biar dicari otomatis lewat FindAnyObjectByType")]
    [SerializeField] private TileTargetCursor tileCursor;

    [Header("Kontrol Keyboard")]
    [SerializeField] private KeyCode useKey = KeyCode.F;
    [SerializeField] private KeyCode pickupKey = KeyCode.I;

    private void Awake()
    {
        if (activeController != null && activeController != this)
        {
            enabled = false;
            return;
        }
        activeController = this;

        if (pakaiButtonObject == gameObject)
        {
            enabled = false;
            return;
        }

        // Tombol Ambil punya controller sendiri di scene, tetapi visibilitasnya
        // harus dikendalikan oleh controller TopBar yang selalu aktif.
        if (pakaiButtonObject == null && ambilButtonObject == gameObject)
        {
            enabled = false;
            return;
        }

        if (pakaiButtonObject == null || pakaiButtonObject.name != "Pakai")
            pakaiButtonObject = FindButtonByName("Pakai");
        if (ambilButtonObject == null || ambilButtonObject.name != "Ambil")
            ambilButtonObject = FindButtonByName("Ambil");

        if (tileCursor == null) tileCursor = FindAnyObjectByType<TileTargetCursor>();
        if (ambilButtonObject == null && transform.parent != null)
            ambilButtonObject = transform.parent.Find("Ambil")?.gameObject;
        if (ambilButtonObject == null)
            ambilButtonObject = GameObject.Find("Ambil");
        if (ambilButtonObject == null)
            ambilButtonObject = FindPickupButtonInScene();
        CreatePickupButtonIfMissing();
        ConfigureUseButton();
        ConfigurePickupButton();
        if (pakaiButtonObject != null) pakaiButtonObject.SetActive(false);
        if (ambilButtonObject != null) ambilButtonObject.SetActive(false);
    }

    private GameObject FindButtonByName(string objectName)
    {
        GameObject[] objects = FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (GameObject candidate in objects)
        {
            if (candidate.name == objectName && candidate.GetComponent<Button>() != null)
                return candidate;
        }

        return null;
    }

    private GameObject FindPickupButtonInScene()
    {
        PakaiButtonUI[] controllers = FindObjectsByType<PakaiButtonUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (PakaiButtonUI controller in controllers)
        {
            if (controller != this && controller.ambilButtonObject != null)
                return controller.ambilButtonObject;

            if (controller != this && controller.gameObject.name == "Ambil")
                return controller.gameObject;
        }

        return null;
    }

    private void ConfigurePickupButton()
    {
        if (ambilButtonObject == null) return;

        TextMeshProUGUI label = ambilButtonObject.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = "Ambil (I)";

        Button button = ambilButtonObject.GetComponent<Button>();
        if (button != null)
        {
            DisablePersistentControllerCallbacks(button);
            button.onClick.RemoveListener(PickupNearbyItem);
            button.onClick.AddListener(PickupNearbyItem);
        }
    }

    private void ConfigureUseButton()
    {
        if (pakaiButtonObject == null) return;

        Button button = pakaiButtonObject.GetComponent<Button>();
        if (button == null) return;

        DisablePersistentControllerCallbacks(button);
        button.onClick.RemoveListener(UseOnTargetTile);
        button.onClick.AddListener(UseOnTargetTile);
    }

    private static void DisablePersistentControllerCallbacks(Button button)
    {
        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
        {
            if (button.onClick.GetPersistentTarget(i) is PakaiButtonUI)
                button.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
        }
    }

    private void CreatePickupButtonIfMissing()
    {
        if (ambilButtonObject != null || pakaiButtonObject == null) return;

        bool wasActive = pakaiButtonObject.activeSelf;
        pakaiButtonObject.SetActive(false);
        ambilButtonObject = Instantiate(pakaiButtonObject, pakaiButtonObject.transform.parent);
        pakaiButtonObject.SetActive(wasActive);
        ambilButtonObject.name = "Ambil";

        RectTransform rect = ambilButtonObject.GetComponent<RectTransform>();
        if (rect != null) rect.anchoredPosition += Vector2.up * 40f;

        PakaiButtonUI clonedController = ambilButtonObject.GetComponent<PakaiButtonUI>();
        if (clonedController != null) DestroyImmediate(clonedController);

        TextMeshProUGUI label = ambilButtonObject.GetComponentInChildren<TextMeshProUGUI>(true);
        if (label != null) label.text = "Ambil (I)";

        Button oldButton = ambilButtonObject.GetComponent<Button>();
        if (oldButton != null)
        {
            DisablePersistentControllerCallbacks(oldButton);
            oldButton.onClick.RemoveListener(PickupNearbyItem);
            oldButton.onClick.AddListener(PickupNearbyItem);
        }
    }

    private void OnEnable()
    {
        GridTile.OnSelectedCropChanged += HandleCropChanged;
        GridTile.OnSelectedToolChanged += HandleToolChanged;
        InventoryItem.OnSelectionChanged += HandleInventorySelectionChanged;
    }

    private void Update()
    {
        RefreshVisibility();

        if (Input.GetKeyDown(useKey))
            UseOnTargetTile();

        if (Input.GetKeyDown(pickupKey))
            PickupNearbyItem();
    }

    private void OnDisable()
    {
        GridTile.OnSelectedCropChanged -= HandleCropChanged;
        GridTile.OnSelectedToolChanged -= HandleToolChanged;
        InventoryItem.OnSelectionChanged -= HandleInventorySelectionChanged;
    }

    private void OnDestroy()
    {
        if (activeController == this)
            activeController = null;
    }

    private void HandleCropChanged(CropData crop) => RefreshVisibility();
    private void HandleToolChanged(ToolType tool) => RefreshVisibility();
    private void HandleInventorySelectionChanged(InventoryItem item) => RefreshVisibility();

    private void RefreshVisibility()
    {
        InventoryItem selectedItem = InventoryItem.Selected;
        bool hasSelectedSeed = GridTile.SelectedCropToPlant != null
            || (selectedItem != null && selectedItem.item != null && selectedItem.item.linkedCropData != null);
        bool hasSelectedTool = GridTile.SelectedTool != ToolType.None
            || (selectedItem != null && selectedItem.IsTool);
        WorldItem nearestPickup = WorldItem.FindNearestPickup();
        GridTile nearbyHarvestable = Player.Instance != null
            ? GridTile.FindNearestHarvestable(Player.Instance.transform.position)
            : null;
        bool hasNearbyCompostOutput = false;
        if (Player.Instance != null && CompostBin.Instance != null && CompostBin.Instance.ReadyOutputCount > 0)
        {
            float dist = Vector2.Distance(Player.Instance.transform.position, CompostBin.Instance.transform.position);
            if (dist <= 3.5f) hasNearbyCompostOutput = true;
        }

        bool hasNearbyPickup = nearestPickup != null || nearbyHarvestable != null || hasNearbyCompostOutput;

        if (pakaiButtonObject != null)
            pakaiButtonObject.SetActive(hasSelectedSeed || hasSelectedTool);
        if (ambilButtonObject != null)
            ambilButtonObject.SetActive(hasNearbyPickup);
    }

    /// <summary>
    /// Dipanggil dari Button "Pakai" sendiri (On Click di Inspector) atau tombol F.
    /// Eksekusi aksi (tanam/siram/cangkul/panen) di GridTile yang lagi ditunjuk kotak merah.
    /// </summary>
    public void UseOnTargetTile()
    {
        if (InventoryPanelUI.IsMainInventoryOpen)
        {
            Debug.Log("[Pakai] Tutup bag terlebih dahulu untuk memakai alat.");
            return;
        }

        if (tileCursor != null)
        {
            GridTile targetTile = tileCursor.GetTargetTile();
            if (targetTile != null)
            {
                targetTile.Interact(false);
                return;
            }
        }

        Debug.Log("Gak ada petak tanah di posisi yang disorot.");
    }

    /// <summary>Dipanggil dari Button "Ambil" atau tombol I untuk mengambil item terdekat.</summary>
    public void PickupNearbyItem()
    {
        WorldItem nearestPickup = WorldItem.FindNearestPickup();
        if (nearestPickup != null)
        {
            nearestPickup.TryPickUp();
            return;
        }

        if (Player.Instance != null)
        {
            GridTile nearbyHarvestable = GridTile.FindNearestHarvestable(Player.Instance.transform.position);
            if (nearbyHarvestable != null && nearbyHarvestable.TryHarvestToInventory())
                return;
        }

        if (Player.Instance != null && CompostBin.Instance != null && CompostBin.Instance.ReadyOutputCount > 0)
        {
            float dist = Vector2.Distance(Player.Instance.transform.position, CompostBin.Instance.transform.position);
            if (dist <= 3.5f)
            {
                CompostBin.Instance.TakeCraftedOutput();
                return;
            }
        }

        Debug.Log("Tidak ada tanaman matang/mati atau item yang bisa diambil dalam jangkauan.");
    }

    public void RefreshButtons()
    {
        RefreshVisibility();
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}