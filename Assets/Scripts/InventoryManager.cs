using System;
using System.Collections.Generic;
using UnityEngine;

public class InventoryManager : MonoBehaviour
{
    public static InventoryManager Instance { get; private set; }

    // Events untuk sinkronisasi dengan UI
    public static event Action<CropData, int> OnSeedCountChanged;
    public static event Action<CropData, int> OnHarvestCountChanged;
    public static event Action<CropData, int> OnHarvestCollected;
    public static event Action<CropData, int> OnFertilizerCountChanged;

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
    private readonly Dictionary<CropData, Queue<float>> harvestQualityByCrop = new Dictionary<CropData, Queue<float>>();

    // Cache: 1 CropData = 1 Item "bayangan" yang dipakai UI drag & drop, dibuat otomatis sekali saja
    private readonly Dictionary<CropData, Item> cropToItemCache = new Dictionary<CropData, Item>();

    // Cache terpisah buat item BIBIT (icon-nya beda dari hasil panen)
    private readonly Dictionary<CropData, Item> cropToSeedItemCache = new Dictionary<CropData, Item>();
    private readonly Dictionary<CropData, Item> cropToToolItemCache = new Dictionary<CropData, Item>();
    private InventorySlot[] toolbarSlots;

    public IReadOnlyDictionary<CropData, int> AllSeeds => seedInventory;
    public IReadOnlyDictionary<CropData, int> AllHarvests => harvestInventory;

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

        if (inventorySlots == null || inventorySlots.Length == 0)
        {
            inventorySlots = GetComponentsInChildren<InventorySlot>(true);
        }

        CacheToolbarSlots();

        // Inisialisasi bibit awal saat game dimulai
        foreach (var seed in startingSeeds)
        {
            if (seed.cropData != null)
            {
                AddSeed(seed.cropData, seed.amount);
            }
        }

        foreach (Item tool in startingTools)
        {
            if (tool != null && tool.toolType.IsTool())
                AddItemToSlot(tool);
        }

        foreach (CropData tool in startingCropTools)
        {
            if (tool != null && tool.toolType.IsTool())
                AddItemToSlot(GetOrCreateToolItemForCrop(tool));
        }
    }

    private void Update()
    {
        if (Time.timeScale == 0f
            || InventoryPanelUI.IsMainInventoryOpen
            || InventoryPanelUI.IsTypingIntoInputField())
            return;

        if (toolbarSlots == null || toolbarSlots.Length == 0)
            CacheToolbarSlots();
        int slotCount = Mathf.Min(9, toolbarSlots.Length);
        for (int i = 0; i < slotCount; i++)
        {
            if (!Input.GetKeyDown(KeyCode.Alpha1 + i))
                continue;

            SelectToolbarSlot(toolbarSlots[i]);
            return;
        }
    }

    private void CacheToolbarSlots()
    {
        GameObject toolbar = GameObject.Find("Toolbar");
        toolbarSlots = toolbar != null
            ? toolbar.GetComponentsInChildren<InventorySlot>(true)
            : Array.Empty<InventorySlot>();
    }

    private static void SelectToolbarSlot(InventorySlot slot)
    {
        if (slot == null)
            return;

        ToolbarToolSlot toolSlot = slot.GetComponent<ToolbarToolSlot>();
        if (toolSlot != null)
        {
            toolSlot.SelectThisTool();
            return;
        }

        ToolbarSeedSlot seedSlot = slot.GetComponent<ToolbarSeedSlot>();
        if (seedSlot != null)
        {
            seedSlot.SelectThisSeed();
            return;
        }

        InventoryItem inventoryItem = slot.GetComponentInChildren<InventoryItem>();
        if (inventoryItem == null || inventoryItem.item == null)
            return;

        Item item = inventoryItem.item;
        ToolType tool = item.linkedToolCropData != null
            ? item.linkedToolCropData.toolType
            : item.toolType;
        if (tool.IsTool())
        {
            inventoryItem.SelectForDelete();
            GridTile.SelectTool(tool);
        }
        else if (item.linkedCropData != null)
        {
            inventoryItem.SelectForDelete();
            GridTile.SelectCrop(item.linkedCropData);
        }
    }

    // ==========================================
    // 1. FITUR MANAJEMEN BIBIT (SEEDS)
    // ==========================================

    public void AddSeed(CropData crop, int amount = 1)
    {
        if (crop == null || amount <= 0) return;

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

    public bool RemoveSeed(CropData crop, int amount = 1, InventoryItem preferredSlotItem = null)
    {
        if (crop == null || !seedInventory.ContainsKey(crop) || seedInventory[crop] < amount)
            return false;

        seedInventory[crop] -= amount;
        if (seedInventory[crop] <= 0)
        {
            seedInventory.Remove(crop);
        }

        OnSeedCountChanged?.Invoke(crop, seedInventory.ContainsKey(crop) ? seedInventory[crop] : 0);

        // Kurangi juga tampilannya di Toolbar
        Item seedItem = GetOrCreateSeedItemForCrop(crop);
        if (preferredSlotItem != null && preferredSlotItem.item == seedItem)
        {
            preferredSlotItem.count -= amount;
            if (preferredSlotItem.count <= 0)
                Destroy(preferredSlotItem.gameObject);
        }
        else
        {
            RemoveItemFromSlots(seedItem, amount);
        }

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

    // ==========================================
    // 2. FITUR MANAJEMEN HASIL PANEN (HARVEST)
    // ==========================================

    /// <summary>
    /// Dipanggil GridTile.Harvest(). Update dictionary lama (buat sistem lain yang masih
    /// baca AllHarvests/GetHarvestCount) SEKALIGUS taruh item-nya ke slot UI drag & drop.
    /// </summary>
    public void AddHarvest(CropData crop, int amount = 1, float qualityMultiplier = 1f)
    {
        if (crop == null || amount <= 0) return;

        if (harvestInventory.ContainsKey(crop))
            harvestInventory[crop] += amount;
        else
            harvestInventory[crop] = amount;

        OnHarvestCountChanged?.Invoke(crop, harvestInventory[crop]);
        AddHarvestQuality(crop, amount, qualityMultiplier);
        OnHarvestCollected?.Invoke(crop, amount);

        // --- Jembatan ke sistem drag & drop ---
        Item item = GetOrCreateItemForCrop(crop);
        for (int i = 0; i < amount; i++)
        {
            AddItemToSlot(item);
        }
    }

    public int GetHarvestCount(CropData crop)
    {
        return harvestInventory.TryGetValue(crop, out int count) ? count : 0;
    }

    public int GetFertilizerCount(CropData crop)
    {
        if (crop == null || inventorySlots == null)
            return 0;

        int count = 0;
        foreach (InventorySlot slot in inventorySlots)
        {
            if (slot == null) continue;
            InventoryItem slotItem = slot.GetComponentInChildren<InventoryItem>();
            if (slotItem != null && slotItem.item != null && slotItem.item.linkedFertilizerCropData == crop)
                count += slotItem.count;
        }

        return count;
    }

    public bool RemoveFertilizer(CropData crop, int amount)
    {
        if (crop == null || amount <= 0 || GetFertilizerCount(crop) < amount)
            return false;

        int remaining = amount;
        foreach (InventorySlot slot in inventorySlots)
        {
            if (remaining <= 0) break;
            if (slot == null) continue;

            InventoryItem slotItem = slot.GetComponentInChildren<InventoryItem>();
            if (slotItem == null || slotItem.item == null || slotItem.item.linkedFertilizerCropData != crop)
                continue;

            int consumed = Mathf.Min(remaining, slotItem.count);
            slotItem.count -= consumed;
            remaining -= consumed;
            if (slotItem.count <= 0)
                Destroy(slotItem.gameObject);
            else
                slotItem.RefreshCount();
        }

        OnFertilizerCountChanged?.Invoke(crop, GetFertilizerCount(crop));
        return remaining == 0;
    }

    public bool TryGetHarvestCrop(Item item, out CropData crop)
    {
        foreach (KeyValuePair<CropData, Item> entry in cropToItemCache)
        {
            if (entry.Value == item)
            {
                crop = entry.Key;
                return true;
            }
        }

        crop = null;
        return false;
    }

    public int GetHarvestSellTotal(CropData crop, int amount)
    {
        if (crop == null || amount <= 0)
            return 0;

        float qualityTotal = 0f;
        if (harvestQualityByCrop.TryGetValue(crop, out Queue<float> qualities) && qualities.Count > 0)
        {
            int counted = 0;
            foreach (float quality in qualities)
            {
                if (counted >= amount) break;
                qualityTotal += quality;
                counted++;
            }

            if (counted < amount)
                qualityTotal += amount - counted;
        }
        else
        {
            qualityTotal = amount;
        }

        return Mathf.Max(0, Mathf.RoundToInt(Mathf.Max(0, crop.harvestPrice) * qualityTotal));
    }

    public bool RemoveHarvest(CropData crop, int amount = 1, InventoryItem preferredSlotItem = null)
    {
        if (crop == null || amount <= 0 || !harvestInventory.TryGetValue(crop, out int count) || count < amount)
            return false;

        count -= amount;
        if (count == 0)
            harvestInventory.Remove(crop);
        else
            harvestInventory[crop] = count;

        OnHarvestCountChanged?.Invoke(crop, count);
        if (harvestQualityByCrop.TryGetValue(crop, out Queue<float> qualities))
        {
            for (int i = 0; i < amount && qualities.Count > 0; i++)
                qualities.Dequeue();

            if (qualities.Count == 0)
                harvestQualityByCrop.Remove(crop);
        }

        Item harvestItem = GetOrCreateItemForCrop(crop);
        if (preferredSlotItem != null && preferredSlotItem.item == harvestItem)
        {
            preferredSlotItem.count -= amount;
            if (preferredSlotItem.count <= 0)
                Destroy(preferredSlotItem.gameObject);
        }
        else
        {
            RemoveItemFromSlots(harvestItem, amount);
        }

        return true;
    }

    public bool RemoveTool(Item item, InventoryItem preferredSlotItem = null)
    {
        if (item == null
            || (!item.toolType.IsTool()
                && (item.linkedToolCropData == null || !item.linkedToolCropData.toolType.IsTool())))
            return false;

        InventoryItem slotItem = preferredSlotItem != null && preferredSlotItem.item == item
            ? preferredSlotItem
            : FindInventoryItem(item);
        if (slotItem == null)
            return false;

        if (slotItem == preferredSlotItem)
            slotItem.count = 0;
        else
            slotItem.count--;

        if (slotItem.count <= 0)
            Destroy(slotItem.gameObject);

        return true;
    }

    private InventoryItem FindInventoryItem(Item item)
    {
        if (inventorySlots == null)
            return null;

        foreach (InventorySlot slot in inventorySlots)
        {
            if (slot == null)
                continue;

            InventoryItem itemInSlot = slot.GetComponentInChildren<InventoryItem>();
            if (itemInSlot != null && itemInSlot.item == item)
                return itemInSlot;
        }

        return null;
    }

    public int GetItemCount(Item item)
    {
        if (item == null || inventorySlots == null)
            return 0;

        int count = 0;
        foreach (InventorySlot slot in inventorySlots)
        {
            if (slot == null) continue;
            InventoryItem slotItem = slot.GetComponentInChildren<InventoryItem>();
            if (slotItem != null && slotItem.item == item)
                count += slotItem.count;
        }

        return count;
    }

    public bool TryConsumeItem(Item item, int amount = 1)
    {
        if (item == null || amount <= 0 || inventorySlots == null)
            return false;

        int available = 0;
        foreach (InventorySlot slot in inventorySlots)
        {
            if (slot == null) continue;
            InventoryItem slotItem = slot.GetComponentInChildren<InventoryItem>();
            if (slotItem != null && slotItem.item == item)
                available += slotItem.count;
        }

        if (available < amount)
            return false;

        int remaining = amount;
        foreach (InventorySlot slot in inventorySlots)
        {
            if (remaining <= 0) break;
            if (slot == null) continue;

            InventoryItem slotItem = slot.GetComponentInChildren<InventoryItem>();
            if (slotItem == null || slotItem.item != item) continue;

            int consumed = Mathf.Min(remaining, slotItem.count);
            slotItem.count -= consumed;
            remaining -= consumed;
            if (slotItem.count <= 0)
                Destroy(slotItem.gameObject);
            else
                slotItem.RefreshCount();
        }

        NotifyFertilizerCountChanged(item);
        return remaining == 0;
    }

    /// <summary>Spawn hasil panen di dekat pemain agar harus diambil lewat tombol Ambil/I.</summary>
    public bool SpawnHarvestWorldItem(CropData crop, int amount = 1, float qualityMultiplier = 1f)
    {
        if (crop == null || amount <= 0 || worldItemPrefab == null) return false;

        Item item = GetOrCreateItemForCrop(crop);
        Player player = Player.Instance;
        Vector3 spawnPos = player != null ? (Vector3)player.GetInteractionPoint() : Vector3.zero;
        GameObject go = Instantiate(worldItemPrefab, spawnPos, Quaternion.identity);
        WorldItem worldItem = go.GetComponent<WorldItem>();
        if (worldItem == null)
            worldItem = go.AddComponent<WorldItem>();

        worldItem.SetupHarvest(item, crop, amount, qualityMultiplier);
        return true;
    }

    /// <summary>Catat hasil panen setelah item dunia berhasil diambil pemain.</summary>
    public void RegisterHarvestPickup(CropData crop, int amount = 1, float qualityMultiplier = 1f)
    {
        if (crop == null || amount <= 0) return;

        if (harvestInventory.ContainsKey(crop))
            harvestInventory[crop] += amount;
        else
            harvestInventory[crop] = amount;

        OnHarvestCountChanged?.Invoke(crop, harvestInventory[crop]);
        AddHarvestQuality(crop, amount, qualityMultiplier);
        OnHarvestCollected?.Invoke(crop, amount);
    }

    private void AddHarvestQuality(CropData crop, int amount, float qualityMultiplier)
    {
        if (!harvestQualityByCrop.TryGetValue(crop, out Queue<float> qualities))
        {
            qualities = new Queue<float>();
            harvestQualityByCrop[crop] = qualities;
        }

        float quality = Mathf.Clamp(qualityMultiplier, 0.1f, 1f);
        for (int i = 0; i < amount; i++)
            qualities.Enqueue(quality);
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
        generated.image = crop.toolType.IsTool()
            ? crop.GetToolInventoryIcon()
            : crop.GetHarvestInventoryIcon();
        generated.toolType = crop.toolType.IsTool() ? crop.toolType : ToolType.None;
        generated.isStackable = !crop.toolType.IsTool();
        generated.maxStack = 64;

        cropToItemCache[crop] = generated;
        return generated;
    }

    /// <summary>
    /// Sama seperti GetOrCreateItemForCrop, tapi khusus buat BIBIT (dipakai buat tanam, bukan hasil panen).
    /// Icon bibit diambil dari CropData dan ditandai linkedCropData supaya bisa DIKLIK buat pilih tanam.
    /// </summary>
    private Item GetOrCreateSeedItemForCrop(CropData crop)
    {
        if (cropToSeedItemCache.TryGetValue(crop, out Item existing)) return existing;

        Item generated = ScriptableObject.CreateInstance<Item>();
        generated.itemName = crop.GetSeedName();
        generated.image = crop.GetSeedInventoryIcon();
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
        generated.image = crop.GetToolInventoryIcon();
        generated.isStackable = false;
        generated.maxStack = 1;
        generated.toolType = crop.toolType;
        generated.linkedToolCropData = crop;

        if (generated.image == null)
            Debug.LogWarning($"[InventoryManager] Tool Icon untuk {crop.plantName} belum diisi.");

        cropToToolItemCache[crop] = generated;
        return generated;
    }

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

        // 1. Kalau item ini stackable, coba tumpuk dulu ke slot yang sudah ada item sama
        if (item.isStackable)
        {
            for (int i = 0; i < inventorySlots.Length; i++)
            {
                InventorySlot slot = inventorySlots[i];
                if (slot == null) continue;

                InventoryItem itemInSlot = slot.GetComponentInChildren<InventoryItem>();
                if (itemInSlot != null && itemInSlot.item == item && itemInSlot.count < item.maxStack)
                {
                    itemInSlot.count++;
                    itemInSlot.RefreshCount();
                    NotifyFertilizerCountChanged(item);
                    return true;
                }
            }
        }

        // 2. Kalau tidak bisa distack (penuh/tidak stackable), cari slot kosong
        for (int i = 0; i < inventorySlots.Length; i++)
        {
            InventorySlot slot = inventorySlots[i];
            if (slot == null) continue;

            InventoryItem itemInSlot = slot.GetComponentInChildren<InventoryItem>();

            // Slot bisa sudah memiliki child InventoryItem kosong dari prefab/scene.
            // Child kosong harus dipakai sebagai tempat item pertama, bukan dianggap penuh.
            if (itemInSlot != null && itemInSlot.item == null)
            {
                itemInSlot.count = 1;
                itemInSlot.InitialiseItem(item);
                NotifyFertilizerCountChanged(item);
                return true;
            }

            if (itemInSlot == null)
            {
                SpawnNewItemUI(item, slot);
                NotifyFertilizerCountChanged(item);
                return true;
            }
        }

        Debug.LogWarning("Inventaris Penuh!");
        return false;
    }

    private void NotifyFertilizerCountChanged(Item item)
    {
        if (item != null && item.linkedFertilizerCropData != null)
        {
            CropData crop = item.linkedFertilizerCropData;
            OnFertilizerCountChanged?.Invoke(crop, GetFertilizerCount(crop));
        }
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