using UnityEngine;

/// <summary>
/// Item yang tergeletak di atas tanah (dunia game, bukan UI) - baik sengaja ditaruh desainer
/// di scene, atau hasil "drop" dari inventory. Player yang mendekat bisa ambil lewat UI atau I.
/// Pasang script ini di prefab "WorldItem" yang punya SpriteRenderer + Collider2D (IsTrigger boleh).
/// </summary>
public class WorldItem : MonoBehaviour
{
    public static WorldItem NearbyPickupItem { get; private set; }

    public static WorldItem FindNearestPickup()
    {
        Player player = Player.Instance;
        if (player == null) return null;

        WorldItem nearest = null;
        float nearestDistance = float.PositiveInfinity;
        WorldItem[] items = FindObjectsByType<WorldItem>(FindObjectsSortMode.None);
        foreach (WorldItem candidate in items)
        {
            if (candidate.item == null) continue;

            float distance = Vector2.Distance(candidate.transform.position, player.transform.position);
            if (distance <= candidate.pickupRadius && distance < nearestDistance)
            {
                nearest = candidate;
                nearestDistance = distance;
            }
        }

        NearbyPickupItem = nearest;
        return nearest;
    }

    [Header("Data Item")]
    [SerializeField] private Item item;
    [SerializeField] private int amount = 1;

    [Header("Referensi Visual")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Header("Pengambilan")]
    [SerializeField] private float pickupRadius = 1.25f;
    private Transform playerTransform;
    private CropData harvestCrop;
    private float harvestQualityMultiplier = 1f;

    private void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        RefreshVisual();

        Player player = FindAnyObjectByType<Player>();
        if (player != null) playerTransform = player.transform;
    }

    private void Update()
    {
        if (Player.Instance != null)
            playerTransform = Player.Instance.transform;

        if (playerTransform == null || item == null)
        {
            if (NearbyPickupItem == this) NearbyPickupItem = null;
            return;
        }

        float dist = Vector2.Distance(transform.position, playerTransform.position);
        bool isNearPlayer = dist <= pickupRadius;

        if (isNearPlayer)
        {
            NearbyPickupItem = this;
        }
        else if (NearbyPickupItem == this)
        {
            NearbyPickupItem = null;
        }
    }

    private void RefreshVisual()
    {
        if (spriteRenderer != null && item != null)
            spriteRenderer.sprite = item.image;
    }

    public void TryPickUp()
    {
        if (InventoryManager.Instance == null || item == null) return;

        bool success = false;
        for (int i = 0; i < amount; i++)
        {
            success = InventoryManager.Instance.AddItemToSlot(item) || success;
        }

        if (success)
        {
            if (harvestCrop != null)
                InventoryManager.Instance.RegisterHarvestPickup(harvestCrop, amount, harvestQualityMultiplier);

            BGMController.PlayPickup(harvestCrop != null);
            Debug.Log($"Mengambil {amount}x {item.itemName}");
            if (NearbyPickupItem == this) NearbyPickupItem = null;
            Destroy(gameObject);
        }
        else
        {
            Debug.LogWarning("Gagal ambil item, inventory penuh!");
        }
    }

    /// <summary>Dipanggil InventoryManager saat spawn item ini dari aksi "drop" di UI.</summary>
    public void Setup(Item newItem, int newAmount)
    {
        item = newItem;
        amount = newAmount;
        harvestCrop = null;
        harvestQualityMultiplier = 1f;
        RefreshVisual();
    }

    public void SetupHarvest(Item newItem, CropData crop, int newAmount, float qualityMultiplier = 1f)
    {
        item = newItem;
        harvestCrop = crop;
        amount = newAmount;
        harvestQualityMultiplier = qualityMultiplier;
        RefreshVisual();
    }
}