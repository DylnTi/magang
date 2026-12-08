using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Serialization;
using UnityEngine.EventSystems;
using TMPro;

/// <summary>
/// Mesin Kompos: Mengubah 1 bahan (tanaman layu) menjadi pupuk kualitas 1, 2, atau 3.
/// Mengambil gambar bahan dan pupuk langsung dari project folder (Sprite atau Item).
/// </summary>
public class CompostBin : MonoBehaviour
{
    private static CompostBin instance;
    public static CompostBin Instance
    {
        get
        {
            if (instance == null)
                instance = FindFirstObjectByType<CompostBin>(FindObjectsInactive.Include);
            return instance;
        }
        private set => instance = value;
    }

    [Serializable]
    public class RecipeSlotUI
    {
        [Tooltip("Drag GameObject 'Slot Kompos' dari panel kiri.")]
        public GameObject slotObject;
        public Image icon;
        public TMP_Text nameText;
    }

    [Header("Panel UI")]
    [SerializeField] private GameObject compostPanel;
    [Tooltip("Tombol ikon kompos di HUD/layar untuk membuka panel Mesin Kompos.")]
    [SerializeField] private Button openButton;

    [Header("Status & Notifikasi")]
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text messageText;

    [Header("Slot Resep (Panel Kiri)")]
    [SerializeField] private RecipeSlotUI[] recipeSlots = new RecipeSlotUI[3];

    [Header("Detail Resep (Panel Kanan)")]
    [SerializeField] private TMP_Text recipeNameText;
    [SerializeField] private Image outputItemImage;
    [SerializeField] private TMP_Text outputText;
    [SerializeField] private Image ingredientImage;
    [SerializeField] private TMP_Text ingredientText;

    [Header("Proses & Kontrol")]
    [SerializeField] private Slider craftProgressSlider;
    [SerializeField] private TMP_Text craftTimerText;
    [SerializeField] private TMP_InputField amountInput;
    [SerializeField] private Button makeButton;
    [FormerlySerializedAs("takeCompostButton")]
    [SerializeField] private Button takeOutputButton;

    [Header("Bahan & Gambar Pupuk dari Project Folder")]
    [Tooltip("Drag Sprite / Gambar Tanaman Layu dari project folder.")]
    [SerializeField] private Sprite gambarBahan;
    [Tooltip("Drag Sprite / Gambar Pupuk Kualitas 1 dari project folder.")]
    [SerializeField] private Sprite gambarPupukKualitas1;
    [Tooltip("Drag Sprite / Gambar Pupuk Kualitas 2 dari project folder.")]
    [SerializeField] private Sprite gambarPupukKualitas2;
    [Tooltip("Drag Sprite / Gambar Pupuk Kualitas 3 dari project folder.")]
    [SerializeField] private Sprite gambarPupukKualitas3;

    [Header("Item Asset (Opsional, jika sudah punya Item ScriptableObject)")]
    [SerializeField] private Item itemBahan;
    [SerializeField] private Item itemPupukKualitas1;
    [SerializeField] private Item itemPupukKualitas2;
    [SerializeField] private Item itemPupukKualitas3;
    [FormerlySerializedAs("fertilizerProductData")]
    [SerializeField] private CropData fertilizerProductDataQuality1;
    [SerializeField] private CropData fertilizerProductDataQuality2;
    [SerializeField] private CropData fertilizerProductDataQuality3;

    // Data 3 Resep Tetap (Kualitas 1, 2, 3)
    private readonly string[] recipeNames = { "Pupuk Kualitas 1", "Pupuk Kualitas 2", "Pupuk Kualitas 3" };
    private readonly int[] requiredAmounts = { 1, 2, 3 };// Jumlah bahan per batch untuk tiap kualitas pupuk
    private readonly float[] craftDurations = { 10f, 15f, 20f };// Durasi pembuatan tiap batch dalam detik (quality 1, 2, 3)
    private readonly float[] growthMultipliers = { 1.25f, 1.50f, 1.75f };// Pengali pertumbuhan tanaman saat memakai pupuk kualitas 1, 2, 3

    // State saat runtime
    private int selectedIndex = 0;
    private int craftAmount = 1;
    private int craftingIndex = -1;
    private int batchesRemaining = 0;
    private float craftTimer = 0f;
    private Item readyItem;
    private int readyCount = 0;
    private Coroutine messageRoutine;
    private GameObject closeButtonContainer;

    public bool IsCrafting => craftingIndex >= 0;
    public bool IsOpen => compostPanel != null && compostPanel.activeSelf;
    public int ReadyOutputCount => readyCount;
    public int CraftAmount => craftAmount;
    public Item ItemBahan => itemBahan;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        EnsureItems();
        AutoBindUI();

        // Jika compostPanel menunjuk ke GameObject ini sendiri (root),
        // alihkan ke child "Panel Kompos" agar script tetap aktif saat panel ditutup
        // dan crafting timer terus berjalan di background.
        if (compostPanel == null || compostPanel == gameObject)
        {
            Transform panelChild = transform.Find("Panel Kompos");
            if (panelChild != null)
            {
                compostPanel = panelChild.gameObject;
                Debug.Log("[CompostBin] compostPanel dialihkan ke 'Panel Kompos' (child).");
            }
        }

        BindCloseControls();
    }

    private void OnEnable()
    {
        // Dipanggil saat root diaktifkan oleh inner Compost button (SetActive hardcoded di scene).
        // Pastikan Panel Kompos juga tampil dan UI ter-refresh.
        if (compostPanel != null && compostPanel != gameObject && !compostPanel.activeSelf)
            compostPanel.SetActive(true);
        RefreshUI();
    }

    private void Start()
    {
        InitSlots();
        InitControls();
        RefreshUI();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.Escape) && compostPanel != null && compostPanel.activeSelf)
            CloseUI();

        if (IsCrafting && craftingIndex >= 0 && craftingIndex < craftDurations.Length)
        {
            craftTimer += Time.deltaTime;
            float duration = Mathf.Max(0.1f, craftDurations[craftingIndex]);

            if (craftTimer >= duration)
                FinishBatch();

            RefreshProgress();
        }
    }

    private void LateUpdate()
    {
        if (compostPanel != null && compostPanel.activeSelf
            && closeButtonContainer != null && !closeButtonContainer.activeSelf)
            closeButtonContainer.SetActive(true);
    }

    private void OnMouseDown()
    {
        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        if (Player.Instance != null && Vector2.Distance(Player.Instance.transform.position, transform.position) > 3.5f)
        {
            Debug.Log("[CompostBin] Terlalu jauh dari mesin kompos.");
            return;
        }

        ToggleUI();
    }

    public void OpenUI()
    {
        if (!gameObject.activeSelf)
            gameObject.SetActive(true);

        if (compostPanel != null) compostPanel.SetActive(true);
        if (closeButtonContainer != null) closeButtonContainer.SetActive(true);
        RefreshUI();
    }

    public void CloseUI()
    {
        if (compostPanel != null) compostPanel.SetActive(false);
        if (closeButtonContainer != null) closeButtonContainer.SetActive(false);

        PauseMenuController pauseMenu = FindFirstObjectByType<PauseMenuController>();
        if (pauseMenu != null && pauseMenu.IsPaused)
            pauseMenu.Resume();
    }

    public void ToggleUI()
    {
        if (compostPanel != null)
        {
            if (compostPanel.activeSelf) CloseUI();
            else OpenUI();
        }
    }

    // =========================================================
    // INISIALISASI ITEM & RESEP
    // =========================================================

    private void EnsureItems()
    {
        // Fallback sprite bahan dari crop data jika belum di-drag di Inspector
        if (gambarBahan == null && (itemBahan == null || itemBahan.image == null))
        {
            foreach (CropData crop in Resources.FindObjectsOfTypeAll<CropData>())
            {
                if (crop != null && crop.deadSprite != null)
                {
                    gambarBahan = crop.deadSprite;
                    break;
                }
            }
        }

        // 1. Item Bahan (Tanaman Layu)
        itemBahan = GetOrCreateItem(itemBahan, gambarBahan, "Tanaman Layu", 0, 1f);

        // 2. Tiga Tingkat Pupuk (Kualitas 1, 2, 3)
        itemPupukKualitas1 = GetOrCreateItem(itemPupukKualitas1, gambarPupukKualitas1, "Pupuk Kualitas 1", 1, growthMultipliers[0]);
        itemPupukKualitas2 = GetOrCreateItem(itemPupukKualitas2, gambarPupukKualitas2, "Pupuk Kualitas 2", 2, growthMultipliers[1]);
        itemPupukKualitas3 = GetOrCreateItem(itemPupukKualitas3, gambarPupukKualitas3, "Pupuk Kualitas 3", 3, growthMultipliers[2]);
        ConfigureFertilizerItem(itemPupukKualitas1, fertilizerProductDataQuality1);
        ConfigureFertilizerItem(itemPupukKualitas2, fertilizerProductDataQuality2);
        ConfigureFertilizerItem(itemPupukKualitas3, fertilizerProductDataQuality3);
    }

    private void ConfigureFertilizerItem(Item item, CropData productData)
    {
        if (item == null)
            return;

        item.linkedFertilizerCropData = productData;
        if (productData == null)
            return;

        if (!string.IsNullOrWhiteSpace(productData.plantName))
            item.itemName = productData.plantName;

        Sprite productIcon = productData.GetHarvestInventoryIcon();
        if (productIcon != null)
            item.image = productIcon;
    }

    private Item GetOrCreateItem(Item existingItem, Sprite sprite, string defaultName, int fertilizerLevel, float mult)
    {
        if (existingItem != null)
        {
            if (sprite != null && existingItem.image == null) existingItem.image = sprite;
            return existingItem;
        }

        Item item = ScriptableObject.CreateInstance<Item>();
        item.itemName = defaultName;
        item.image = sprite;
        item.isStackable = true;
        item.maxStack = 64;
        item.fertilizerLevel = fertilizerLevel;
        item.fertilizerGrowthMultiplier = mult;
        return item;
    }

    private void AutoBindUI()
    {
        Transform searchRoot = compostPanel != null ? compostPanel.transform : transform;

        if (compostPanel == null && makeButton != null)
        {
            Transform curr = makeButton.transform;
            while (curr.parent != null && curr.parent.GetComponent<Canvas>() == null)
                curr = curr.parent;
            compostPanel = curr.gameObject;
            searchRoot = compostPanel.transform;
        }

        if (statusText == null && searchRoot != null)
            statusText = FindText(searchRoot, "Cek status", "status");
        if (messageText == null && searchRoot != null)
            messageText = FindText(searchRoot, "Pesan", "message");

        if (recipeNameText == null && searchRoot != null)
            recipeNameText = FindText(searchRoot, "Nama");
        if (outputText == null && searchRoot != null)
            outputText = FindText(searchRoot, "Jumlah");

        if (ingredientImage != null && ingredientText == null && ingredientImage.transform.parent != null)
        {
            Transform parent = ingredientImage.transform.parent;
            Transform jumlahT = parent.Find("Jumlah");
            if (jumlahT != null) ingredientText = jumlahT.GetComponent<TMP_Text>();
        }

        if (craftTimerText == null && searchRoot != null)
            craftTimerText = FindText(searchRoot, "Text (TMP)", "timer", "progress");
        if (craftProgressSlider == null && searchRoot != null)
            craftProgressSlider = searchRoot.GetComponentInChildren<Slider>(true);

        if (amountInput == null && searchRoot != null)
            amountInput = searchRoot.GetComponentInChildren<TMP_InputField>(true);
        if (makeButton == null && searchRoot != null)
            makeButton = FindButton(searchRoot, "Make", "Buat");
        if (takeOutputButton == null && searchRoot != null)
            takeOutputButton = FindButton(searchRoot, "Collect", "Ambil");
        if (openButton == null)
        {
            // Cari button "Compost" di LUAR compostPanel (yaitu HUD), bukan di dalam panel itu sendiri
            foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                string n = b.name.ToLower();
                if (n == "compost" || n == "kompos" || n == "opencompost" || n == "openkompos" || n == "tombolkompos")
                {
                    // Pastikan button ini BUKAN bagian dari compostPanel
                    bool isInsidePanel = compostPanel != null && b.transform.IsChildOf(compostPanel.transform);
                    if (!isInsidePanel)
                    {
                        openButton = b;
                        break;
                    }
                }
            }
        }
    }

    private void InitSlots()
    {
        if (recipeSlots == null || recipeSlots.Length == 0)
        {
            Transform searchRoot = compostPanel != null ? compostPanel.transform : transform;
            List<RecipeSlotUI> list = new List<RecipeSlotUI>();
            foreach (Transform t in searchRoot.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.IndexOf("Slot Kompos", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    list.Add(new RecipeSlotUI { slotObject = t.gameObject });
                    if (list.Count >= 3) break;
                }
            }
            if (list.Count > 0) recipeSlots = list.ToArray();
        }

        if (recipeSlots == null) return;

        for (int i = 0; i < recipeSlots.Length; i++)
        {
            int index = i;
            RecipeSlotUI slot = recipeSlots[i];
            if (slot == null) continue;

            if (slot.slotObject != null)
            {
                if (slot.icon == null) slot.icon = slot.slotObject.GetComponentInChildren<Image>(true);
                if (slot.nameText == null) slot.nameText = slot.slotObject.GetComponentInChildren<TMP_Text>(true);
            }

            GameObject clickTarget = slot.slotObject ?? (slot.icon != null ? slot.icon.gameObject : null);
            if (clickTarget != null)
            {
                Button btn = clickTarget.GetComponent<Button>() ?? clickTarget.AddComponent<Button>();
                Image img = clickTarget.GetComponent<Image>();
                if (img != null) img.raycastTarget = true;

                btn.onClick.RemoveAllListeners();
                btn.onClick.AddListener(() => SelectRecipe(index));
            }
        }
    }

    private void InitControls()
    {
        if (craftProgressSlider != null)
        {
            craftProgressSlider.minValue = 0f;
            craftProgressSlider.maxValue = 1f;
            craftProgressSlider.interactable = false;
            craftProgressSlider.SetValueWithoutNotify(0f);
        }

        if (amountInput != null)
        {
            amountInput.contentType = TMP_InputField.ContentType.IntegerNumber;
            amountInput.SetTextWithoutNotify(craftAmount.ToString());
            amountInput.onValueChanged.RemoveAllListeners();
            amountInput.onValueChanged.AddListener(val =>
            {
                if (int.TryParse(val, out int a))
                {
                    craftAmount = Mathf.Clamp(a, 1, 99);
                    RefreshUI();
                }
            });
        }

        if (makeButton != null)
        {
            makeButton.onClick.RemoveAllListeners();
            makeButton.onClick.AddListener(CraftSelectedRecipe);
        }

        if (takeOutputButton != null)
        {
            takeOutputButton.onClick.RemoveAllListeners();
            takeOutputButton.onClick.AddListener(TakeCraftedOutput);
        }

        // The HUD button opens the panel; closing is handled by the close control or Escape.
        foreach (Button b in FindObjectsByType<Button>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            string n = b.name.ToLower();
            bool isNamedOpenButton = n == "compost" || n == "kompos" || n == "opencompost" || n == "openkompos";
            if (b == openButton || isNamedOpenButton)
            {
                bool isInsidePanel = compostPanel != null && b.transform.IsChildOf(compostPanel.transform);
                if (!isInsidePanel)
                {
                    b.onClick.RemoveListener(ToggleUI);
                    b.onClick.RemoveListener(OpenUI);
                    b.onClick.AddListener(OpenUI);
                    if (openButton == null) openButton = b;
                }
            }
        }
    }

    private void BindCloseControls()
    {
        foreach (Transform child in GetComponentsInChildren<Transform>(true))
        {
            if (string.Equals(child.name, "tutup kompos", StringComparison.OrdinalIgnoreCase))
            {
                closeButtonContainer = child.gameObject;
                break;
            }
        }

        if (closeButtonContainer == null)
            return;

        foreach (Button button in closeButtonContainer.GetComponentsInChildren<Button>(true))
        {
            button.onClick.RemoveListener(CloseUI);
            button.onClick.AddListener(CloseUI);
        }
    }

    // =========================================================
    // PROSES CRAFTING & AKSI
    // =========================================================

    public void SelectRecipe(int index)
    {
        if (index >= 0 && index < 3)
        {
            selectedIndex = index;
            RefreshUI();
        }
    }

    public void CraftSelectedRecipe()
    {
        if (IsCrafting) { ShowMessage("Proses pembuatan masih berjalan."); return; }
        if (readyCount > 0) { ShowMessage("Ambil pupuk yang sudah selesai terlebih dahulu."); return; }

        int need = requiredAmounts[selectedIndex] * craftAmount;
        int have = InventoryManager.Instance != null ? InventoryManager.Instance.GetItemCount(itemBahan) : 0;

        if (have < need)
        {
            ShowMessage($"Bahan tidak cukup! Butuh {need}x {itemBahan?.itemName ?? "Tanaman Layu"} (tersedia {have}).");
            return;
        }

        if (InventoryManager.Instance != null && !InventoryManager.Instance.TryConsumeItem(itemBahan, need))
        {
            ShowMessage("Gagal mengambil bahan dari inventory.");
            return;
        }

        craftingIndex = selectedIndex;
        batchesRemaining = craftAmount;
        craftTimer = 0f;
        ShowMessage($"Mulai membuat {recipeNames[selectedIndex]} x{craftAmount}.");
        RefreshUI();
    }

    private void FinishBatch()
    {
        craftTimer = 0f;
        readyItem = GetFertilizerItem(craftingIndex);
        readyCount++;
        batchesRemaining--;

        if (batchesRemaining <= 0)
        {
            craftingIndex = -1;
            batchesRemaining = 0;
            ShowMessage($"{readyItem?.itemName ?? "Pupuk"} selesai dibuat!");
        }

        RefreshUI();
    }

    public void TakeCraftedOutput()
    {
        if (readyItem == null || readyCount <= 0)
        {
            ShowMessage("Belum ada pupuk yang siap diambil.");
            return;
        }

        if (InventoryManager.Instance == null) return;

        int added = 0;
        while (readyCount > 0 && InventoryManager.Instance.AddItemToSlot(readyItem))
        {
            readyCount--;
            added++;
        }

        if (readyCount == 0) readyItem = null;

        if (added > 0)
            ShowMessage($"Mengambil {added}x pupuk ke inventory.");
        else
            ShowMessage("Inventory penuh! Kosongkan slot terlebih dahulu.");

        RefreshUI();
    }

    // =========================================================
    // API UNTUK GRIDTILE (BERKEBUN)
    // =========================================================

    public bool TryCollectWitheredPlant()
    {
        EnsureItems();

        if (InventoryManager.Instance == null || itemBahan == null)
            return false;

        if (InventoryManager.Instance.AddItemToSlot(itemBahan))
        {
            ShowMessage("Tanaman layu diambil ke inventory.");
            return true;
        }

        ShowMessage("Inventory penuh. Tanaman layu belum bisa diambil.");
        return false;
    }

    public bool TryConsumeCompost() => TryConsumeCompost(out _, out _);

    public bool TryConsumeCompost(out int fertilizerLevel, out float growthMultiplier)
    {
        fertilizerLevel = 0;
        growthMultiplier = 1f;
        if (InventoryManager.Instance == null) return false;

        Item[] fertilizers = { itemPupukKualitas3, itemPupukKualitas2, itemPupukKualitas1 };
        foreach (Item f in fertilizers)
        {
            if (f != null && f.fertilizerLevel > 0 && InventoryManager.Instance.GetItemCount(f) > 0)
            {
                if (InventoryManager.Instance.TryConsumeItem(f))
                {
                    fertilizerLevel = f.fertilizerLevel;
                    growthMultiplier = Mathf.Max(1f + fertilizerLevel * 0.25f, f.fertilizerGrowthMultiplier);
                    ShowMessage($"Pupuk level {fertilizerLevel} digunakan.");
                    RefreshUI();
                    return true;
                }
            }
        }

        return false;
    }

    // =========================================================
    // TAMPILAN UI
    // =========================================================

    private void RefreshUI()
    {
        EnsureItems();
        selectedIndex = Mathf.Clamp(selectedIndex, 0, 2);
        Item currentFertilizer = GetFertilizerItem(selectedIndex);
        int need = requiredAmounts[selectedIndex] * craftAmount;
        int have = (InventoryManager.Instance != null && itemBahan != null) ? InventoryManager.Instance.GetItemCount(itemBahan) : 0;

        // 1. Status Text
        if (statusText != null)
        {
            statusText.text = IsCrafting ? $"Membuat... ({batchesRemaining} sisa)"
                : (readyCount > 0 ? $"Output siap: {readyCount}" : "Mesin siap");
        }

        // 2. Detail Resep Kanan
        if (recipeNameText != null)
            recipeNameText.text = $"{recipeNames[selectedIndex]} (Lv.{selectedIndex + 1})";

        if (outputText != null)
        {
            string readyName = readyItem != null ? readyItem.itemName : (currentFertilizer != null ? currentFertilizer.itemName : "Pupuk");
            outputText.text = readyItem != null ? $"{readyName} x{readyCount}" : $"{readyName} x{craftAmount}";
        }

        if (outputItemImage != null)
        {
            Sprite s = currentFertilizer != null ? currentFertilizer.image : null;
            outputItemImage.sprite = s;
            outputItemImage.color = s != null ? Color.white : new Color(1f, 1f, 1f, 0.2f);
        }

        // 3. Tampilan Bahan Tunggal
        if (ingredientImage != null)
        {
            Sprite s = itemBahan != null ? itemBahan.image : gambarBahan;
            ingredientImage.sprite = s;
            ingredientImage.color = s != null ? Color.white : new Color(1f, 1f, 1f, 0.2f);
        }

        if (ingredientText != null)
            ingredientText.text = $"Butuh :{need} pupuk Tersedia :({have})";

        // 4. Tombol Buat & Ambil
        if (makeButton != null)
            makeButton.interactable = !IsCrafting && readyCount == 0 && have >= need;

        if (takeOutputButton != null)
            takeOutputButton.interactable = readyCount > 0;

        // 5. Tiga Slot di Panel Kiri
        if (recipeSlots != null)
        {
            for (int i = 0; i < recipeSlots.Length && i < 3; i++)
            {
                RecipeSlotUI slot = recipeSlots[i];
                if (slot == null) continue;

                Item f = GetFertilizerItem(i);
                bool isSelected = i == selectedIndex;

                if (slot.icon != null)
                {
                    Sprite s = f != null ? f.image : null;
                    slot.icon.sprite = s;
                    slot.icon.color = s != null
                        ? (isSelected ? Color.white : new Color(0.8f, 0.8f, 0.8f, 0.85f))
                        : (isSelected ? new Color(1f, 1f, 0.8f, 0.5f) : new Color(1f, 1f, 1f, 0.2f));
                }

                if (slot.nameText != null)
                {
                    slot.nameText.text = recipeNames[i];
                    slot.nameText.color = isSelected ? new Color(1f, 0.92f, 0.25f, 1f) : Color.white;
                }
            }
        }

        RefreshProgress();
    }

    private void RefreshProgress()
    {
        float duration = Mathf.Max(0.1f, (craftingIndex >= 0 && craftingIndex < craftDurations.Length) ? craftDurations[craftingIndex] : 1f);

        if (craftProgressSlider != null)
            craftProgressSlider.SetValueWithoutNotify(IsCrafting ? Mathf.Clamp01(craftTimer / duration) : 0f);

        if (craftTimerText != null)
        {
            if (IsCrafting && craftingIndex >= 0 && craftingIndex < craftDurations.Length)
            {
                float rem = Mathf.Max(0f, duration - craftTimer);
                int pct = Mathf.RoundToInt(Mathf.Clamp01(craftTimer / duration) * 100f);
                craftTimerText.text = $"{FormatTime(rem)} ({pct}%)";
            }
            else
            {
                craftTimerText.text = readyCount > 0 ? "Selesai" : "Siap";
            }
        }
    }

    private Item GetFertilizerItem(int index)
    {
        EnsureItems();
        return index switch
        {
            1 => itemPupukKualitas2,
            2 => itemPupukKualitas3,
            _ => itemPupukKualitas1
        };
    }

    public Item GetFertilizerItemForProduct(CropData productData)
    {
        EnsureItems();
        if (productData == null || !productData.IsFertilizerProduct)
            return null;

        Item item = productData.fertilizerLevel switch
        {
            1 => itemPupukKualitas1,
            2 => itemPupukKualitas2,
            3 => itemPupukKualitas3,
            _ => null
        };

        if (item != null)
            ConfigureFertilizerItem(item, productData);

        return item;
    }

    private static string FormatTime(float sec)
    {
        int s = Mathf.CeilToInt(Mathf.Max(0f, sec));
        return $"{s / 60:0}:{s % 60:00}";
    }

    private void ShowMessage(string msg)
    {
        if (messageText != null)
        {
            messageText.text = msg;
            messageText.gameObject.SetActive(true);
            if (isActiveAndEnabled && gameObject.activeInHierarchy)
            {
                if (messageRoutine != null) StopCoroutine(messageRoutine);
                messageRoutine = StartCoroutine(HideMessageRoutine());
            }
        }
    }

    private IEnumerator HideMessageRoutine()
    {
        yield return new WaitForSecondsRealtime(3f);
        if (messageText != null) messageText.gameObject.SetActive(false);
        messageRoutine = null;
    }

    private TMP_Text FindText(Transform root, params string[] names)
    {
        foreach (TMP_Text t in root.GetComponentsInChildren<TMP_Text>(true))
        {
            foreach (string n in names)
                if (t.name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) return t;
        }
        return null;
    }

    private Button FindButton(Transform root, params string[] names)
    {
        foreach (Button b in root.GetComponentsInChildren<Button>(true))
        {
            foreach (string n in names)
                if (b.name.IndexOf(n, StringComparison.OrdinalIgnoreCase) >= 0) return b;
        }
        return null;
    }
}