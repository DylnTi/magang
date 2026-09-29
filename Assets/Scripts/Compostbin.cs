using UnityEngine;

/// <summary>
/// Prefab tempat kompos di grup "Crafting". Menerima sampah dapur, memprosesnya dengan timer,
/// lalu menghasilkan kompos yang bisa diambil GridTile lewat TryConsumeCompost().
/// Diasumsikan hanya ada 1 CompostBin aktif di scene (pakai static Instance untuk akses mudah).
/// </summary>
public class CompostBin : MonoBehaviour
{
    public static CompostBin Instance { get; private set; }

    [Header("Konfigurasi Kompos")]
    [Tooltip("Waktu (detik) untuk mengubah 1 unit sampah dapur menjadi 1 kompos")]
    [SerializeField] private float conversionTime = 30f;

    [Header("Status (read-only di Inspector)")]
    [SerializeField] private int wasteCount = 0;
    [SerializeField] private int compostCount = 0;

    private float timer = 0f;

    public int WasteCount => wasteCount;
    public int CompostCount => compostCount;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (wasteCount <= 0) return; // tidak ada sampah, tidak ada proses

        timer += Time.deltaTime;
        if (timer >= conversionTime)
        {
            timer = 0f;
            wasteCount--;
            compostCount++;
        }
    }

    /// <summary>Dipanggil saat pemain membuang sampah dapur ke bin ini.</summary>
    public void AddKitchenWaste(int amount = 1)
    {
        if (amount <= 0) return;
        wasteCount += amount;
    }

    /// <summary>Dipanggil GridTile saat pemain klik untuk memberi kompos. Mengurangi stok jika tersedia.</summary>
    public bool TryConsumeCompost()
    {
        if (compostCount <= 0) return false;
        compostCount--;
        return true;
    }
}