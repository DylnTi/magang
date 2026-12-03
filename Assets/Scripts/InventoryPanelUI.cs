using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using UnityEngine.EventSystems;

/// <summary>
/// Bikin seluruh tampilan slot inventory (Toolbar bibit ATAU Main Inventory hasil panen)
/// otomatis lewat kode, tanpa perlu setup Image/Button/Text manual satu-satu di Editor.
///
/// CARA PAKAI:
/// 1. Hapus semua GameObject "Box"/"InventorySlot" lama di dalam parent ini (harus kosong).
/// 2. Attach script ini ke parent (misal "Toolbar" atau "Main Inventory").
/// 3. Set "Mode" ke Seeds (buat Toolbar) atau Harvest (buat Main Inventory).
/// 4. Atur "Slot Count" sesuai jumlah kotak yang diinginkan.
/// 5. Tekan Play. Semua kotak, icon, dan angka jumlah dibuat sendiri oleh script ini.
/// </summary>
public class InventoryPanelUI : MonoBehaviour
{
    public static int SelectedEmptySlotIndex { get; private set; } = -1;
    public static event Action<int> EmptySlotSelectionChanged;

    public static bool IsMainInventoryOpen
    {
        get
        {
            GameObject mainInventory = GameObject.Find("Main Inventory");
            if (mainInventory != null)
                return mainInventory.activeInHierarchy;

            GameObject mainInventoryGroup = GameObject.Find("Group-MainInventory");
            return mainInventoryGroup != null && mainInventoryGroup.activeInHierarchy;
        }
    }

    public static bool IsTypingIntoInputField()
    {
        GameObject selectedObject = EventSystem.current != null
            ? EventSystem.current.currentSelectedGameObject
            : null;

        return selectedObject != null
            && (selectedObject.GetComponentInParent<TMP_InputField>() != null
                || selectedObject.GetComponentInParent<InputField>() != null);
    }

    public enum SlotMode { Seeds, Harvest }

    [Header("Mode Panel")]
    [Tooltip("Seeds = Toolbar (bibit, bisa diklik buat pilih tanam). Harvest = Main Inventory (hasil panen, cuma display)")]
    [SerializeField] private SlotMode mode = SlotMode.Seeds;

    [Header("Jumlah & Ukuran Slot")]
    [SerializeField] private int slotCount = 6;
    [SerializeField] private Vector2 slotSize = new Vector2(80f, 80f);
    [SerializeField] private float spacing = 8f;

    [Header("Layout")]
    [Tooltip("Centang untuk grid banyak baris (Main Inventory). Kosongkan untuk 1 baris memanjang (Toolbar)")]
    [SerializeField] private bool useGridLayout = false;
    [SerializeField] private int gridColumns = 6;

    [Header("Warna")]
    [Tooltip("Kalau diisi, pakai sprite ini sebagai frame/background tiap slot (lebih bagus, sesuai art style kamu). Kalau kosong, pakai warna polos di bawah sebagai fallback.")]
    [SerializeField] private Sprite slotBackgroundSprite;
    [SerializeField] private Color slotBackgroundColor = new Color(0.35f, 0.2f, 0.05f, 0.9f);
    [SerializeField] private Color emptySlotIconAlpha = new Color(1f, 1f, 1f, 0f);

    [Header("Seleksi Slot (khusus Mode: Seeds / Toolbar)")]
    [Tooltip("Tekan tombol angka 1,2,3... untuk pilih slot itu langsung (maks tombol 1-9)")]
    [SerializeField] private bool enableNumberKeySelection = true;
    [SerializeField] private Color selectedSlotColor = new Color(1f, 0.85f, 0.3f, 1f);

    private int selectedIndex = -1;
    private int selectedEmptyIndex = -1;

    private class SlotRefs
    {
        public Image background;
        public Image icon;
        public TextMeshProUGUI countText;
        public Button button;
        public CropData assignedCrop;
    }

    private readonly List<SlotRefs> slots = new List<SlotRefs>();

    private void Awake()
    {
        BuildLayout();
        BuildSlots();
    }

    private void OnEnable()
    {
        if (mode == SlotMode.Seeds) InventoryManager.OnSeedCountChanged += HandleChanged;
        else InventoryManager.OnHarvestCountChanged += HandleChanged;

        if (mode == SlotMode.Seeds)
        {
            GridTile.OnSelectedCropChanged += HandleSelectionChanged;
            GridTile.OnSelectedToolChanged += HandleSelectionChanged;
            SyncSelectedSlot();
        }
    }

    private void OnDisable()
    {
        if (mode == SlotMode.Seeds) InventoryManager.OnSeedCountChanged -= HandleChanged;
        else InventoryManager.OnHarvestCountChanged -= HandleChanged;

        if (mode == SlotMode.Seeds)
        {
            GridTile.OnSelectedCropChanged -= HandleSelectionChanged;
            GridTile.OnSelectedToolChanged -= HandleSelectionChanged;
        }
    }

    private void Start()
    {
        RefreshAll();
    }

    private void Update()
    {
        if (mode != SlotMode.Seeds || !enableNumberKeySelection || Time.timeScale == 0f
            || IsTypingIntoInputField())
            return;

        // Tombol 1-9 memilih slot toolbar.
        for (int i = 0; i < Mathf.Min(slotCount, 9); i++)
        {
            if (Input.GetKeyDown(KeyCode.Alpha1 + i))
            {
                SelectSlot(i);
                break;
            }
        }
    }

    private void HandleChanged(CropData cropData, int amount) => RefreshAll();

    // ---------------------------------------------------------------
    // BIKIN LAYOUT GROUP DI PARENT (biar kotak-kotak rapi otomatis)
    // ---------------------------------------------------------------

    private void BuildLayout()
    {
        // Bersihkan dulu Layout Group lain yang mungkin sudah nempel dari percobaan sebelumnya,
        // supaya tidak bentrok (1 GameObject cuma boleh punya 1 LayoutGroup)
        LayoutGroup existingLayout = GetComponent<LayoutGroup>();
        if (existingLayout != null) DestroyImmediate(existingLayout);

        if (useGridLayout)
        {
            GridLayoutGroup grid = GetComponent<GridLayoutGroup>();
            if (grid == null) grid = gameObject.AddComponent<GridLayoutGroup>();
            grid.cellSize = slotSize;
            grid.spacing = new Vector2(spacing, spacing);
            grid.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            grid.constraintCount = gridColumns;
        }
        else
        {
            HorizontalLayoutGroup h = GetComponent<HorizontalLayoutGroup>();
            if (h == null) h = gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.childForceExpandWidth = false;
            h.childForceExpandHeight = false;
            h.childControlWidth = false;
            h.childControlHeight = false;
        }
    }

    // ---------------------------------------------------------------
    // BIKIN SEMUA SLOT DARI KODE
    // ---------------------------------------------------------------

    private void BuildSlots()
    {
        // Bersihkan dulu kalau ada sisa child lama
        for (int i = transform.childCount - 1; i >= 0; i--)
            Destroy(transform.GetChild(i).gameObject);

        slots.Clear();

        for (int i = 0; i < slotCount; i++)
        {
            slots.Add(CreateSlot(i));
        }
    }

    private SlotRefs CreateSlot(int index)
    {
        // --- Root slot (background + Button) ---
        GameObject root = new GameObject($"Slot_{index}", typeof(RectTransform), typeof(Image), typeof(Button), typeof(LayoutElement));
        root.transform.SetParent(transform, false);

        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.sizeDelta = slotSize;

        LayoutElement layoutEl = root.GetComponent<LayoutElement>();
        layoutEl.preferredWidth = slotSize.x;
        layoutEl.preferredHeight = slotSize.y;

        Image bg = root.GetComponent<Image>();
        if (slotBackgroundSprite != null)
        {
            bg.sprite = slotBackgroundSprite;
            bg.color = Color.white;
        }
        else
        {
            bg.color = slotBackgroundColor;
        }

        // --- Child Icon ---
        GameObject iconGO = new GameObject("Icon", typeof(RectTransform), typeof(Image));
        iconGO.transform.SetParent(root.transform, false);
        RectTransform iconRt = iconGO.GetComponent<RectTransform>();
        iconRt.anchorMin = new Vector2(0.1f, 0.1f);
        iconRt.anchorMax = new Vector2(0.9f, 0.9f);
        iconRt.offsetMin = Vector2.zero;
        iconRt.offsetMax = Vector2.zero;
        Image icon = iconGO.GetComponent<Image>();
        icon.preserveAspect = true;

        // --- Child CountText ---
        GameObject textGO = new GameObject("CountText", typeof(RectTransform), typeof(TextMeshProUGUI));
        textGO.transform.SetParent(root.transform, false);
        RectTransform textRt = textGO.GetComponent<RectTransform>();
        textRt.anchorMin = new Vector2(0.5f, 0f);
        textRt.anchorMax = new Vector2(1f, 0.4f);
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;
        TextMeshProUGUI countText = textGO.GetComponent<TextMeshProUGUI>();
        countText.fontSize = 18;
        countText.alignment = TextAlignmentOptions.BottomRight;
        countText.color = Color.white;

        SlotRefs refs = new SlotRefs
        {
            background = bg,
            icon = icon,
            countText = countText,
            button = root.GetComponent<Button>()
        };

        int capturedIndex = index; // hindari closure bug
        refs.button.onClick.AddListener(() => OnSlotClicked(capturedIndex));

        return refs;
    }

    // ---------------------------------------------------------------
    // ISI DATA KE SLOT
    // ---------------------------------------------------------------

    private void RefreshAll()
    {
        if (InventoryManager.Instance == null) return;

        var source = mode == SlotMode.Seeds
            ? InventoryManager.Instance.AllSeeds
            : InventoryManager.Instance.AllHarvests;

        List<KeyValuePair<CropData, int>> list = new List<KeyValuePair<CropData, int>>(source);

        for (int i = 0; i < slots.Count; i++)
        {
            SlotRefs slot = slots[i];

            if (i < list.Count && list[i].Value > 0)
            {
                CropData crop = list[i].Key;
                slot.assignedCrop = crop;
                slot.icon.sprite = mode == SlotMode.Seeds
                    ? crop.GetSeedInventoryIcon()
                    : crop.GetHarvestInventoryIcon();
                slot.icon.color = Color.white;
                slot.countText.text = list[i].Value.ToString();
                slot.countText.gameObject.SetActive(true);
            }
            else
            {
                slot.assignedCrop = null;
                slot.icon.sprite = null;
                slot.icon.color = emptySlotIconAlpha;
                slot.countText.text = "";
                slot.countText.gameObject.SetActive(false);
            }
        }

        if (mode == SlotMode.Seeds && GridTile.SelectedCropToPlant != null
            && !list.Exists(item => item.Key == GridTile.SelectedCropToPlant && item.Value > 0))
        {
            GridTile.SelectCrop(null);
        }

        SyncSelectedSlot();
    }

    private void OnSlotClicked(int index)
    {
        SelectSlot(index);
    }

    public static void SelectEmptySlot(int index)
    {
        SelectedEmptySlotIndex = Mathf.Max(0, index);
        EmptySlotSelectionChanged?.Invoke(SelectedEmptySlotIndex);
    }

    public static void ClearEmptySlotSelection()
    {
        if (SelectedEmptySlotIndex < 0) return;

        SelectedEmptySlotIndex = -1;
        EmptySlotSelectionChanged?.Invoke(-1);
    }

    /// <summary>Pilih slot ke-index sebagai bibit aktif (dipanggil dari klik mouse ATAU tombol angka).</summary>
    private void SelectSlot(int index)
    {
        if (index < 0 || index >= slots.Count) return;

        CropData crop = slots[index].assignedCrop;
        if (crop == null)
        {
            BGMController.PlayInventorySelect();
            InventoryItem.ClearSelection();
            GridTile.SelectCrop(null);
            selectedEmptyIndex = index;
            SelectEmptySlot(index);
            SyncSelectedSlot();
            return;
        }

        if (mode != SlotMode.Seeds) return;

        selectedEmptyIndex = -1;
        ClearEmptySlotSelection();
        BGMController.PlayInventorySelect();

        if (GridTile.SelectedCropToPlant == crop && GridTile.SelectedTool == ToolType.None)
        {
            InventoryItem.ClearSelection();
            GridTile.SelectCrop(null);
        }
        else
        {
            InventoryItem.ClearSelection();
            GridTile.SelectCrop(crop);
        }

        SyncSelectedSlot();
    }

    private void HandleSelectionChanged(CropData crop) => SyncSelectedSlot();
    private void HandleSelectionChanged(ToolType tool) => SyncSelectedSlot();

    private void SyncSelectedSlot()
    {
        if (GridTile.SelectedTool != ToolType.None
            || GridTile.SelectedCropToPlant != null
            || InventoryItem.Selected != null)
            selectedEmptyIndex = -1;

        if (selectedEmptyIndex >= 0 && selectedEmptyIndex < slots.Count
            && slots[selectedEmptyIndex].assignedCrop != null)
        {
            selectedEmptyIndex = -1;
            ClearEmptySlotSelection();
        }

        selectedIndex = selectedEmptyIndex;
        CropData selectedCrop = GridTile.SelectedCropToPlant;

        if (mode == SlotMode.Seeds && selectedCrop != null)
        {
            for (int i = 0; i < slots.Count; i++)
            {
                if (slots[i].assignedCrop == selectedCrop)
                {
                    selectedIndex = i;
                    break;
                }
            }
        }

        for (int i = 0; i < slots.Count; i++)
        {
            bool isSelected = i == selectedIndex;
            slots[i].background.color = isSelected ? selectedSlotColor : slotBackgroundColor;
        }
    }
}