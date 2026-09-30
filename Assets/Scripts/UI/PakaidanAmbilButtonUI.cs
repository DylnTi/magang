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
            button.onClick.RemoveAllListeners();
            button.onClick.AddListener(PickupNearbyItem);
        }
    }

    private void ConfigureUseButton()
    {
        if (pakaiButtonObject == null) return;

        Button button = pakaiButtonObject.GetComponent<Button>();
        if (button == null) return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(UseOnTargetTile);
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
            oldButton.onClick.RemoveAllListeners();
            oldButton.onClick.AddListener(PickupNearbyItem);
        }
    }

    private void OnEnable()
    {
        GridTile.OnSelectedCropChanged += HandleCropChanged;
        GridTile.OnSelectedToolChanged += HandleToolChanged;
    }

    private void Start()
    {
        AnchorButtonToCurrentRightEdge(pakaiButtonObject);
        AnchorButtonToCurrentRightEdge(ambilButtonObject);
        RefreshVisibility();
    }

    private void AnchorButtonToCurrentRightEdge(GameObject buttonObject)
    {
        if (buttonObject == null) return;

        RectTransform rect = buttonObject.GetComponent<RectTransform>();
        RectTransform parentRect = rect != null ? rect.parent as RectTransform : null;
        if (rect == null || parentRect == null || parentRect.rect.width <= 0f) return;

        float rightGap = parentRect.rect.width * (1f - rect.anchorMax.x)
            - rect.anchoredPosition.x
            - (1f - rect.pivot.x) * rect.rect.width;

        rect.anchorMin = new Vector2(1f, rect.anchorMin.y);
        rect.anchorMax = new Vector2(1f, rect.anchorMax.y);
        rect.anchoredPosition = new Vector2(-rightGap - (1f - rect.pivot.x) * rect.rect.width, rect.anchoredPosition.y);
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
    }

    private void HandleCropChanged(CropData crop) => RefreshVisibility();
    private void HandleToolChanged(ToolType tool) => RefreshVisibility();

    private void RefreshVisibility()
    {
        bool hasSelection = GridTile.SelectedCropToPlant != null || GridTile.SelectedTool != ToolType.None;
        WorldItem nearestPickup = WorldItem.FindNearestPickup();
        GridTile targetTile = tileCursor != null ? tileCursor.GetTargetTile() : null;
        bool hasNearbyPickup = nearestPickup != null || (targetTile != null && targetTile.IsFullyGrown);

        if (pakaiButtonObject != null)
            pakaiButtonObject.SetActive(hasSelection);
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

        GridTile targetTile = tileCursor != null ? tileCursor.GetTargetTile() : null;
        if (targetTile != null && targetTile.TryHarvestToInventory())
        {
            return;
        }

        if (nearestPickup == null)
        {
            Debug.Log("Tidak ada tanaman matang atau item yang bisa diambil.");
            return;
        }
    }

    private bool IsPointerOverUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}