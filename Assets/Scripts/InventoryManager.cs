using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    // Events untuk sinkronisasi dengan UI
    public static event Action<CropData, int> OnSeedCountChanged;
    public static event Action<CropData, int> OnHarvestCountChanged;
    public static event Action<int> OnCoinsChanged;
    public static event Action<CropData> OnCropUnlocked;
    public static event Action<string> OnAchievementUnlocked;
    public static event Action<int> OnVillageRecoveryChanged;

    [Header("Drag & Drop UI Setup")]
    [Tooltip("Daftar seluruh slot UI (Toolbar & Main Inventory)")]
    public InventorySlot[] inventorySlots;
    [Tooltip("Prefab InventoryItem yang berisi Image dan Text TMP")]
    public GameObject inventoryItemPrefab;

    [Header("Drop ke Dunia")]
    [Tooltip("Prefab WorldItem, dipakai saat item di-drag keluar dari UI (drop ke tanah)")]
    public GameObject worldItemPrefab;

    [Header("Starting Seeds (Bibit Awal)")]
    [SerializeField] private List<CropSeedData> startingSeeds = new List<CropSeedData>();

    [Header("Starting Tools (Alat Awal)")]
    [Tooltip("Biarkan kosong jika alat Anda memakai CropData. Gunakan Starting Crop Tools di bawah.")]
    [SerializeField] private List<Item> startingTools = new List<Item>();

    [Header("Starting Crop Tools (Alat CropData Awal)")]
    [Tooltip("Isi CropCangkul/CropPenyiram yang memiliki Tool Type selain None.")]
    [SerializeField] private List<CropData> startingCropTools = new List<CropData>();

    // Storage Dictionary untuk sistem tanaman & panen
    private readonly Dictionary<CropData, int> seedInventory = new Dictionary<CropData, int>();
    private readonly Dictionary<CropData, int> harvestInventory = new Dictionary<CropData, int>();
    private readonly HashSet<CropData> unlockedCrops = new HashSet<CropData>();

    // Cache: 1 CropData = 1 Item "bayangan" yang dipakai UI drag & drop, dibuat otomatis sekali saja
    private readonly Dictionary<CropData, Item> cropToItemCache = new Dictionary<CropData, Item>();

    // Cache terpisah buat item BIBIT (icon-nya beda dari hasil panen)
    private readonly Dictionary<CropData, Item> cropToSeedItemCache = new Dictionary<CropData, Item>();
    private readonly Dictionary<CropData, Item> cropToToolItemCache = new Dictionary<CropData, Item>();

    public IReadOnlyDictionary<CropData, int> AllSeeds => seedInventory;
    public IReadOnlyDictionary<CropData, int> AllHarvests => harvestInventory;
    [SerializeField, Min(0)] private int coins;
    public int Coins => coins;
    [SerializeField, Min(1f)] private float secondsPerGameDay = 60f;
    private float gameDayTimer;
    private int totalHarvested;
    private int totalCoinsEarned;
    private int consecutiveGoodAirDays;
    private readonly HashSet<CropData> harvestedCropTypes = new HashSet<CropData>();
    private readonly HashSet<string> unlockedAchievements = new HashSet<string>();

    public int TotalHarvested => totalHarvested;
    public int TotalCoinsEarned => totalCoinsEarned;
    public int GameDays { get; private set; }
    public int VillageRecoveryProgress => ISPUManager.Instance == null
        ? 0
        : Mathf.Clamp(100 - ISPUManager.Instance.CurrentISPU, 0, 100);
    public int ActivePlantCount
    {
        get
        {
            GridTile[] tiles = FindObjectsByType<GridTile>(FindObjectsSortMode.None);
            int count = 0;
            foreach (GridTile tile in tiles)
                if (tile.IsPlanted) count++;
            return count;
        }
    }

    [System.Serializable]
    public struct CropSeedData
    {
        public CropData cropData;
        public int amount;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (FindAnyObjectByType<UIManager>(FindObjectsInactive.Include) == null)
            gameObject.AddComponent<UIManager>();

        if (inventorySlots == null || inventorySlots.Length == 0)
        {
            inventorySlots = GetComponentsInChildren<InventorySlot>(true);
        }

        // Inisialisasi bibit awal saat game dimulai
        foreach (var seed in startingSeeds)
        {
            if (seed.cropData != null)
            {
                unlockedCrops.Add(seed.cropData);
                AddSeed(seed.cropData, seed.amount);
            }
        }

        foreach (Item tool in startingTools)
        {
            if (tool != null && tool.toolType != ToolType.None)
            {
                if (tool.image == null)
                    tool.image = FindToolIcon(tool.toolType);
                AddItemToSlot(tool);
            }
        }

        foreach (CropData tool in startingCropTools)
        {
            if (tool != null && tool.toolType != ToolType.None)
                AddItemToSlot(GetOrCreateToolItemForCrop(tool));
        }
    }

    private void OnEnable() => ISPUManager.OnISPUChanged += HandleISPUChanged;

    private void OnDisable() => ISPUManager.OnISPUChanged -= HandleISPUChanged;

    private void Start()
    {
        if (ISPUManager.Instance != null)
            HandleISPUChanged(ISPUManager.Instance.CurrentISPU, ISPUManager.Instance.GetStatusText(ISPUManager.Instance.CurrentISPU));
    }

    private void Update()
    {
        gameDayTimer += Time.deltaTime;
        if (gameDayTimer < secondsPerGameDay) return;

        gameDayTimer -= secondsPerGameDay;
        GameDays++;
        if (ISPUManager.Instance != null && ISPUManager.Instance.CurrentISPU <= 50)
            consecutiveGoodAirDays++;
        else
            consecutiveGoodAirDays = 0;

        CheckAchievements();
    }

    // ==========================================
    // 1. FITUR MANAJEMEN BIBIT (SEEDS)
    // ==========================================

    public void AddSeed(CropData crop, int amount = 1)
    {
        if (crop == null || amount <= 0) return;

        crop = GetCanonicalCrop(crop);

        if (seedInventory.ContainsKey(crop))
            seedInventory[crop] += amount;
        else
            seedInventory[crop] = amount;

        OnSeedCountChanged?.Invoke(crop, seedInventory[crop]);

        // Tampilkan juga sebagai icon di Toolbar, bisa diklik buat pilih tanam
        Item seedItem = GetOrCreateSeedItemForCrop(crop);
        for (int i = 0; i < amount; i++)
        {
            AddItemToSlot(seedItem);
        }
    }

    public bool RemoveSeed(CropData crop, int amount = 1)
    {
        if (crop == null || amount <= 0) return false;

        crop = GetCanonicalCrop(crop);
        if (!seedInventory.ContainsKey(crop) || seedInventory[crop] < amount)
            return false;

        seedInventory[crop] -= amount;
        if (seedInventory[crop] <= 0)
        {
            seedInventory.Remove(crop);
        }

        OnSeedCountChanged?.Invoke(crop, seedInventory.ContainsKey(crop) ? seedInventory[crop] : 0);

        // Kurangi juga tampilannya di Toolbar
        RemoveItemFromSlots(GetOrCreateSeedItemForCrop(crop), amount);

        return true;
    }

    // Dipanggil oleh GridTile.cs saat menanam
    public bool TryUseSeed(CropData crop, int amount = 1)
    {
        return RemoveSeed(crop, amount);
    }

    public int GetSeedCount(CropData crop)
    {
        return seedInventory.TryGetValue(crop, out int count) ? count : 0;
    }

    public bool IsCropUnlocked(CropData crop) => crop != null && unlockedCrops.Contains(crop);

    public List<CropData> GetCropCatalog()
    {
        HashSet<CropData> catalog = new HashSet<CropData>();
        foreach (CropData crop in Resources.FindObjectsOfTypeAll<CropData>())
            if (crop != null && crop.toolType == ToolType.None) catalog.Add(crop);
        foreach (CropSeedData seed in startingSeeds)
            if (seed.cropData != null && seed.cropData.toolType == ToolType.None) catalog.Add(seed.cropData);

        List<CropData> result = new List<CropData>(catalog);
        result.Sort((left, right) => string.Compare(left.plantName, right.plantName, StringComparison.Ordinal));
        return result;
    }

    public bool TryUnlockCrop(CropData crop)
    {
        if (crop == null || crop.toolType != ToolType.None || unlockedCrops.Contains(crop) || coins < crop.unlockPrice)
            return false;

        coins -= crop.unlockPrice;
        unlockedCrops.Add(crop);
        OnCoinsChanged?.Invoke(coins);
        OnCropUnlocked?.Invoke(crop);
        Debug.Log($"[Upgrade Kebun] Tanaman {crop.plantName} telah dibuka seharga {crop.unlockPrice} koin.");
        return true;
    }

    public bool TryBuySeeds(CropData crop, int amount = 1)
    {
        if (crop == null || amount <= 0 || !unlockedCrops.Contains(crop)) return false;

        int cost = crop.seedPrice * amount;
        if (coins < cost) return false;

        coins -= cost;
        OnCoinsChanged?.Invoke(coins);
        AddSeed(crop, amount);
        return true;
    }

    // ==========================================
    // 2. FITUR MANAJEMEN HASIL PANEN (HARVEST)
    // ==========================================

    /// <summary>
    /// Dipanggil GridTile.Harvest(). Update dictionary lama (buat sistem lain yang masih
    /// baca AllHarvests/GetHarvestCount) SEKALIGUS taruh item-nya ke slot UI drag & drop.
    /// </summary>
    public void AddHarvest(CropData crop, int amount = 1)
    {
        if (crop == null || amount <= 0) return;

        crop = GetCanonicalCrop(crop);

        if (harvestInventory.ContainsKey(crop))
            harvestInventory[crop] += amount;
        else
            harvestInventory[crop] = amount;

        OnHarvestCountChanged?.Invoke(crop, harvestInventory[crop]);
        RecordHarvest(crop, amount);

        // --- Jembatan ke sistem drag & drop ---
        Item item = GetOrCreateItemForCrop(crop);
        for (int i = 0; i < amount; i++)
        {
            AddHarvestItemToMainInventory(item);
        }
    }

    private bool AddHarvestItemToMainInventory(Item item)
    {
        List<InventorySlot> mainInventorySlots = new List<InventorySlot>();
        foreach (InventorySlot slot in inventorySlots)
        {
            if (slot != null && IsMainInventorySlot(slot.transform))
                mainInventorySlots.Add(slot);
        }

        mainInventorySlots.Sort((left, right) =>
            left.transform.GetSiblingIndex().CompareTo(right.transform.GetSiblingIndex()));

        if (mainInventorySlots.Count == 0)
            return AddItemToSlot(item);

        foreach (InventorySlot slot in mainInventorySlots)
        {
            InventoryItem existing = slot.GetComponentInChildren<InventoryItem>();
            if (existing != null && AreSameStackType(existing.item, item) && existing.count < item.maxStack)
            {
                existing.count++;
                existing.RefreshCount();
                return true;
            }
        }

        foreach (InventorySlot slot in mainInventorySlots)
        {
            InventoryItem existing = slot.GetComponentInChildren<InventoryItem>();
            if (existing != null && existing.item == null)
            {
                existing.count = 1;
                existing.InitialiseItem(item);
                return true;
            }

            if (existing == null)
            {
                SpawnNewItemUI(item, slot);
                return true;
            }
        }

        Debug.LogWarning("Tas penuh, hasil panen tidak dapat dimasukkan.");
        return false;
    }

    private bool IsMainInventorySlot(Transform slotTransform)
    {
        for (Transform current = slotTransform; current != null; current = current.parent)
        {
            if (current.name == "Main Inventory" || current.name.StartsWith("Group-MainInventory"))
                return true;
        }

        return false;
    }

    public int GetHarvestCount(CropData crop)
    {
        crop = GetCanonicalCrop(crop);
        return harvestInventory.TryGetValue(crop, out int count) ? count : 0;
    }

    public bool TrySellHarvest(CropData crop, int amount = 1)
    {
        crop = GetCanonicalCrop(crop);
        if (crop == null || amount <= 0 || GetHarvestCount(crop) < amount)
            return false;

        harvestInventory[crop] -= amount;
        if (harvestInventory[crop] <= 0)
            harvestInventory.Remove(crop);

        RemoveItemFromSlots(GetOrCreateItemForCrop(crop), amount);
        coins += crop.sellPrice * amount;
        totalCoinsEarned += crop.sellPrice * amount;
        OnHarvestCountChanged?.Invoke(crop, GetHarvestCount(crop));
        OnCoinsChanged?.Invoke(coins);
        CheckAchievements();
        Debug.Log($"[Ekonomi] Menjual {amount}x {crop.GetHarvestName()} seharga {crop.sellPrice * amount} koin. Saldo: {coins}.");
        return true;
    }

    /// <summary>Spawn hasil panen di dekat pemain agar harus diambil lewat tombol Ambil/I.</summary>
    public bool SpawnHarvestWorldItem(CropData crop, int amount = 1)
    {
        if (crop == null || amount <= 0 || worldItemPrefab == null) return false;

        Item item = GetOrCreateItemForCrop(crop);
        Player player = Player.Instance;
        Vector3 spawnPos = player != null ? (Vector3)player.GetInteractionPoint() : Vector3.zero;
        GameObject go = Instantiate(worldItemPrefab, spawnPos, Quaternion.identity);
        WorldItem worldItem = go.GetComponent<WorldItem>();
        if (worldItem == null)
            worldItem = go.AddComponent<WorldItem>();

        worldItem.SetupHarvest(item, crop, amount);
        return true;
    }

    /// <summary>Catat hasil panen setelah item dunia berhasil diambil pemain.</summary>
    public int RegisterHarvestPickup(CropData crop, int amount = 1)
    {
        if (crop == null || amount <= 0) return 0;

        crop = GetCanonicalCrop(crop);

        int storedAmount = AddHarvestItemsToMainInventory(GetOrCreateItemForCrop(crop), amount);
        if (storedAmount <= 0) return 0;

        if (harvestInventory.ContainsKey(crop))
            harvestInventory[crop] += storedAmount;
        else
            harvestInventory[crop] = storedAmount;

        OnHarvestCountChanged?.Invoke(crop, harvestInventory[crop]);
        RecordHarvest(crop, storedAmount);
        return storedAmount;
    }

    public int AddHarvestItemsToMainInventory(Item item, int amount = 1)
    {
        if (item == null || amount <= 0) return 0;

        int storedAmount = 0;
        for (int i = 0; i < amount; i++)
        {
            if (!AddHarvestItemToMainInventory(item))
                break;

            storedAmount++;
        }

        return storedAmount;
    }

    private void RecordHarvest(CropData crop, int amount)
    {
        if (crop == null || amount <= 0) return;

        totalHarvested += amount;
        harvestedCropTypes.Add(crop);

        OnVillageRecoveryChanged?.Invoke(VillageRecoveryProgress);
        CheckAchievements();
    }

    private void HandleISPUChanged(int value, string status)
    {
        OnVillageRecoveryChanged?.Invoke(VillageRecoveryProgress);
        CheckAchievements();
    }

    private void CheckAchievements()
    {
        UnlockAchievement("Pemula Hijau", totalHarvested >= 10);
        UnlockAchievement("Petani Herbal", unlockedCrops.Count >= 5);
        UnlockAchievement("Warga Produktif", totalCoinsEarned >= 500);

        bool goodAir = ISPUManager.Instance != null && ISPUManager.Instance.CurrentISPU <= 50;
        UnlockAchievement("Desa Sehat", goodAir);
        UnlockAchievement("Pahlawan Wanasari", consecutiveGoodAirDays >= 30);
    }

    private void UnlockAchievement(string achievementName, bool requirementMet)
    {
        if (!requirementMet || !unlockedAchievements.Add(achievementName)) return;

        Debug.Log($"[Achievement] Terbuka: {achievementName}");
        OnAchievementUnlocked?.Invoke(achievementName);
    }

    /// <summary>
    /// Ambil (atau bikin baru kalau belum pernah) 1 Item "bayangan" yang mewakili CropData ini,
    /// dipakai buat tampilan slot drag & drop. Dibuat otomatis dari spriteHarvest & plantName,
    /// jadi tidak perlu bikin asset Item manual satu-satu per tanaman.
    /// </summary>
    private Item GetOrCreateItemForCrop(CropData crop)
    {
        if (cropToItemCache.TryGetValue(crop, out Item existing)) return existing;

        Item generated = ScriptableObject.CreateInstance<Item>();
        generated.itemName = crop.GetHarvestName();
        generated.image = crop.inventoryIcon != null ? crop.inventoryIcon : crop.spriteHarvest; // fallback kalau belum diisi
        generated.isStackable = true;
        generated.maxStack = 64;
        generated.linkedHarvestCropData = crop;

        cropToItemCache[crop] = generated;
        return generated;
    }

    private CropData GetCanonicalCrop(CropData crop)
    {
        if (crop == null || crop.toolType != ToolType.None) return crop;

        string cropName = crop.plantName?.Trim();
        string harvestName = crop.GetHarvestName().Trim();

        foreach (CropData existing in seedInventory.Keys)
        {
            if (SameCropName(existing, cropName, harvestName)) return existing;
        }

        foreach (CropData existing in harvestInventory.Keys)
        {
            if (SameCropName(existing, cropName, harvestName)) return existing;
        }

        return crop;
    }

    private bool SameCropName(CropData crop, string plantName, string harvestName)
    {
        if (crop == null) return false;

        return string.Equals(crop.plantName?.Trim(), plantName, StringComparison.OrdinalIgnoreCase)
            || string.Equals(crop.GetHarvestName().Trim(), harvestName, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Sama seperti GetOrCreateItemForCrop, tapi khusus buat BIBIT (dipakai buat tanam, bukan hasil panen).
    /// Icon-nya pakai spriteStage1 (bibit kecil), dan ditandai linkedCropData supaya bisa DIKLIK buat pilih tanam.
    /// </summary>
    private Item GetOrCreateSeedItemForCrop(CropData crop)
    {
        if (cropToSeedItemCache.TryGetValue(crop, out Item existing)) return existing;

        Item generated = ScriptableObject.CreateInstance<Item>();
        generated.itemName = crop.GetSeedName();
        generated.image = crop.seedInventoryIcon != null ? crop.seedInventoryIcon : crop.spriteStage1;
        generated.isStackable = true;
        generated.maxStack = 64;
        generated.linkedCropData = crop; // penanda: ini item bibit, boleh diklik buat pilih tanam

        cropToSeedItemCache[crop] = generated;
        return generated;
    }

    private Item GetOrCreateToolItemForCrop(CropData crop)
    {
        if (cropToToolItemCache.TryGetValue(crop, out Item existing)) return existing;

        Item generated = ScriptableObject.CreateInstance<Item>();
        generated.itemName = crop.plantName;
        generated.image = crop.toolIcon != null ? crop.toolIcon : crop.inventoryIcon;
        generated.isStackable = false;
        generated.maxStack = 1;
        generated.toolType = crop.toolType;

        if (generated.image == null)
            Debug.LogWarning($"[InventoryManager] Tool Icon untuk {crop.plantName} belum diisi.");

        cropToToolItemCache[crop] = generated;
        return generated;
    }

    private Sprite FindToolIcon(ToolType toolType)
    {
        foreach (CropData crop in startingCropTools)
        {
            if (crop != null && crop.toolType == toolType && crop.toolIcon != null)
                return crop.toolIcon;
        }

        foreach (CropData crop in Resources.FindObjectsOfTypeAll<CropData>())
        {
            if (crop != null && crop.toolType == toolType && crop.toolIcon != null)
                return crop.toolIcon;
        }

        return null;
    }

    public Sprite GetToolIcon(ToolType toolType) => FindToolIcon(toolType);

    /// <summary>Kurangi 1 (atau lebih) item dari slot UI yang cocok, hapus GameObject-nya kalau habis.</summary>
    private void RemoveItemFromSlots(Item item, int amount)
    {
        if (item == null || inventorySlots == null) return;

        for (int i = 0; i < inventorySlots.Length && amount > 0; i++)
        {
            InventorySlot slot = inventorySlots[i];
            if (slot == null) continue;

            InventoryItem itemInSlot = slot.GetComponentInChildren<InventoryItem>();
            if (itemInSlot == null || itemInSlot.item != item) continue;

            int take = Mathf.Min(amount, itemInSlot.count);
            itemInSlot.count -= take;
            amount -= take;

            if (itemInSlot.count <= 0)
                Destroy(itemInSlot.gameObject);
            else
                itemInSlot.RefreshCount();
        }
    }

    // ==========================================
    // 3. FITUR DRAG & DROP ITEM UI
    // ==========================================

    public bool AddItemToSlot(Item item)
    {
        if (item == null) return false;

        bool shouldUseMainInventory = item.linkedHarvestCropData != null;

        // 1. Kalau item ini stackable, coba tumpuk dulu ke slot yang sudah ada item sama
        if (item.isStackable)
        {
            for (int i = 0; i < inventorySlots.Length; i++)
            {
                InventorySlot slot = inventorySlots[i];
                if (slot == null) continue;

                if (IsMainInventorySlot(slot.transform) != shouldUseMainInventory)
                    continue;

                InventoryItem itemInSlot = slot.GetComponentInChildren<InventoryItem>();
                if (itemInSlot != null && AreSameStackType(itemInSlot.item, item) && itemInSlot.count < item.maxStack)
                {
                    itemInSlot.count++;
                    itemInSlot.RefreshCount();
                    return true;
                }
            }
        }

        // 2. Kalau tidak bisa distack (penuh/tidak stackable), cari slot kosong
        for (int i = 0; i < inventorySlots.Length; i++)
        {
            InventorySlot slot = inventorySlots[i];
            if (slot == null) continue;

            if (IsMainInventorySlot(slot.transform) != shouldUseMainInventory)
                continue;

            InventoryItem itemInSlot = slot.GetComponentInChildren<InventoryItem>();

            // Slot bisa sudah memiliki child InventoryItem kosong dari prefab/scene.
            // Child kosong harus dipakai sebagai tempat item pertama, bukan dianggap penuh.
            if (itemInSlot != null && itemInSlot.item == null)
            {
                itemInSlot.count = 1;
                itemInSlot.InitialiseItem(item);
                return true;
            }

            if (itemInSlot == null)
            {
                SpawnNewItemUI(item, slot);
                return true;
            }
        }

        Debug.LogWarning("Inventaris Penuh!");
        return false;
    }

    private bool AreSameStackType(Item left, Item right)
    {
        if (left == null || right == null) return false;
        if (left.toolType != right.toolType) return false;

        bool leftIsSeed = left.linkedCropData != null;
        bool rightIsSeed = right.linkedCropData != null;
        if (leftIsSeed != rightIsSeed) return false;

        bool leftIsHarvest = left.linkedHarvestCropData != null;
        bool rightIsHarvest = right.linkedHarvestCropData != null;
        if (leftIsHarvest != rightIsHarvest) return false;

        if (leftIsSeed)
            return left.linkedCropData == right.linkedCropData;

        if (leftIsHarvest)
            return left.linkedHarvestCropData == right.linkedHarvestCropData;

        return left == right;
    }

    private void SpawnNewItemUI(Item item, InventorySlot slot)
    {
        if (inventoryItemPrefab == null)
        {
            Debug.LogError("Inventory Item Prefab belum dimasukkan di Inspector MANAGERS!");
            return;
        }

        GameObject newItemGo = Instantiate(inventoryItemPrefab, slot.transform);
        newItemGo.name = item.itemName; // biar di Hierarchy gak keliatan "(Clone)"

        InventoryItem inventoryItem = newItemGo.GetComponent<InventoryItem>();

        if (inventoryItem != null)
        {
            inventoryItem.InitialiseItem(item);
        }
    }

    /// <summary>
    /// Dipanggil InventoryItem.cs saat item di-drag keluar dari UI (dilepas di luar slot manapun).
    /// Munculkan item itu di dunia, dekat Player, supaya bisa diambil lagi nanti.
    /// </summary>
    public void SpawnWorldItemNearPlayer(Item item, int amount)
    {
        if (item == null || worldItemPrefab == null) return;

        Player player = FindObjectOfType<Player>();
        Vector3 spawnPos = player != null ? (Vector3)player.GetInteractionPoint() : Vector3.zero;

        GameObject go = Instantiate(worldItemPrefab, spawnPos, Quaternion.identity);
        WorldItem worldItem = go.GetComponent<WorldItem>();
        if (worldItem != null) worldItem.Setup(item, amount);
    }
}