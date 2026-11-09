using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Pengelola Sistem Tab UI Main Inventory (All, Bibit, Hasil Panen, Tools).
/// Memfilter, mengurutkan item, dan memberi highlight warna pada tab aktif.
/// </summary>
public class InventoryTabManager : MonoBehaviour
{
    public enum TabCategory { All, Bibit, HasilPanen, Tools }

    [Header("UI Grid Container")]
    [Tooltip("Transform Main Inventory tempat slot-slot berada.")]
    [SerializeField] private Transform slotGridContainer;

    [Header("Tombol Tab UI")]
    [SerializeField] private Button btnAll;
    [SerializeField] private Button btnBibit;
    [SerializeField] private Button btnHasilPanen;
    [SerializeField] private Button btnTools;

    [Header("Warna Highlight Tab")]
    [SerializeField] private Color activeTabColor = new Color(1f, 1f, 1f, 1f);
    [SerializeField] private Color inactiveTabColor = new Color(0.7f, 0.7f, 0.7f, 0.6f);

    public static InventoryTabManager Instance { get; private set; }

    private TabCategory activeCategory = TabCategory.All;
    public TabCategory CurrentCategory => activeCategory;
    public bool IsAllTabActive => activeCategory == TabCategory.All;
    private InventorySlot[] allSlots;

    private void Awake()
    {
        Instance = this;
        FindGridContainerIfNull();
        FindTabButtonsIfNull();
    }

    private void Start()
    {
        FindGridContainerIfNull();
        FindTabButtonsIfNull();

        if (btnAll != null) btnAll.onClick.AddListener(() => SwitchTab(TabCategory.All));
        if (btnBibit != null) btnBibit.onClick.AddListener(() => SwitchTab(TabCategory.Bibit));
        if (btnHasilPanen != null) btnHasilPanen.onClick.AddListener(() => SwitchTab(TabCategory.HasilPanen));
        if (btnTools != null) btnTools.onClick.AddListener(() => SwitchTab(TabCategory.Tools));

        // Saat game pertama mulai, buka tab All secara otomatis
        SwitchTab(TabCategory.All);
    }

    private void OnEnable()
    {
        // Setiap kali tas/panel dibuka, otomatis reset ke tab All & highlight
        SwitchTab(TabCategory.All);
    }

    public void SwitchTab(TabCategory category)
    {
        if (activeCategory != category)
            BGMController.PlayInventorySelect();

        activeCategory = category;
        UpdateTabHighlights();
        RefreshInventoryUI();
    }

    /// <summary>
    /// Memfilter item di dalam Main Inventory berdasarkan kategori tab aktif
    /// dan menyusunnya dengan rapi urut dari slot awal tanpa celah kosong.
    /// </summary>
    public void RefreshInventoryUI()
    {
        FindGridContainerIfNull();
        if (slotGridContainer == null) return;

        allSlots = slotGridContainer.GetComponentsInChildren<InventorySlot>(true);
        if (allSlots == null || allSlots.Length == 0) return;

        List<InventoryItem> allItems = new List<InventoryItem>(slotGridContainer.GetComponentsInChildren<InventoryItem>(true));
        List<InventoryItem> matchingItems = new List<InventoryItem>();

        foreach (InventoryItem itemUI in allItems)
        {
            if (itemUI == null || itemUI.item == null) continue;

            bool matches = IsItemInCategory(itemUI.item, activeCategory);
            if (matches)
            {
                matchingItems.Add(itemUI);
                itemUI.gameObject.SetActive(true);
            }
            else
            {
                itemUI.gameObject.SetActive(false);
            }
        }

        // Susun item yang cocok secara rapi dari slot pertama (0) dan seterusnya
        for (int i = 0; i < matchingItems.Count && i < allSlots.Length; i++)
        {
            InventoryItem itemUI = matchingItems[i];
            InventorySlot slot = allSlots[i];

            if (itemUI.transform.parent != slot.transform)
            {
                itemUI.transform.SetParent(slot.transform, false);
            }

            RectTransform rt = itemUI.GetComponent<RectTransform>();
            if (rt != null)
            {
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = new Vector2(4f, 4f);
                rt.offsetMax = new Vector2(-4f, -4f);
                rt.localPosition = Vector3.zero;
                rt.localScale = Vector3.one;
            }
        }
    }

    /// <summary>
    /// Memeriksa jenis item (All, Bibit, Hasil Panen, atau Alat)
    /// </summary>
    private bool IsItemInCategory(Item item, TabCategory category)
    {
        if (item == null) return false;

        bool isBibit = item.linkedCropData != null || (item.itemName != null && item.itemName.ToLower().Contains("bibit"));
        bool isTool = item.toolType.IsTool()
            || (item.linkedToolCropData != null && item.linkedToolCropData.toolType.IsTool())
            || (item.linkedFertilizerCropData != null && item.linkedFertilizerCropData.IsFertilizerProduct);

        switch (category)
        {
            case TabCategory.All:
                // Tab All menampilkan SEMUA item
                return true;

            case TabCategory.Bibit:
                return isBibit;

            case TabCategory.HasilPanen:
                return !isBibit && !isTool;

            case TabCategory.Tools:
                return isTool;

            default:
                return false;
        }
    }

    /// <summary>
    /// Memperbarui visual warna/highlight tombol tab aktif & non-aktif
    /// </summary>
    private void UpdateTabHighlights()
    {
        SetButtonHighlight(btnAll, activeCategory == TabCategory.All);
        SetButtonHighlight(btnBibit, activeCategory == TabCategory.Bibit);
        SetButtonHighlight(btnHasilPanen, activeCategory == TabCategory.HasilPanen);
        SetButtonHighlight(btnTools, activeCategory == TabCategory.Tools);
    }

    private void SetButtonHighlight(Button btn, bool isActive)
    {
        if (btn == null) return;

        Image btnImg = btn.GetComponent<Image>();
        if (btnImg != null)
        {
            btnImg.color = isActive ? activeTabColor : inactiveTabColor;
        }
    }

    private void FindGridContainerIfNull()
    {
        if (slotGridContainer != null) return;

        GameObject mainInv = GameObject.Find("Main Inventory");
        if (mainInv == null) mainInv = GameObject.Find("Group-MainInventory");
        if (mainInv == null) mainInv = GameObject.Find("Grup-MainInventory");

        if (mainInv != null) slotGridContainer = mainInv.transform;
    }

    private void FindTabButtonsIfNull()
    {
        GameObject tabWadah = GameObject.Find("Tab_button");
        if (tabWadah == null) return;

        if (btnAll == null)
        {
            Transform tAll = tabWadah.transform.Find("All") ?? tabWadah.transform.Find("Semua");
            if (tAll != null) btnAll = tAll.GetComponent<Button>();
        }
        if (btnBibit == null)
        {
            Transform tBibit = tabWadah.transform.Find("Bibit");
            if (tBibit != null) btnBibit = tBibit.GetComponent<Button>();
        }
        if (btnHasilPanen == null)
        {
            Transform tHP = tabWadah.transform.Find("Hasil Panen") ?? tabWadah.transform.Find("HasilPanen");
            if (tHP != null) btnHasilPanen = tHP.GetComponent<Button>();
        }
        if (btnTools == null)
        {
            Transform tTools = tabWadah.transform.Find("Tools") ?? tabWadah.transform.Find("Alat");
            if (tTools != null) btnTools = tTools.GetComponent<Button>();
        }
    }
}
