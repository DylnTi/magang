using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Membuat GameObject GridTile secara otomatis di atas tiap sel Tilemap yang sudah dicat
/// sebagai area tanam ("Farmable"). Ini menjembatani Tilemap (visual, dari Tile Palette)
/// dengan sistem GridTile.cs (per-petak, tiap petak punya status & proses tumbuh sendiri).
///
/// Pasang di GameObject "GridManager" di bawah "environment".
/// </summary>
public class GridManager : MonoBehaviour
{
    [Header("Sumber Posisi Petak")]
    [Tooltip("Tilemap penanda area yang boleh ditanami. Bisa memakai layer 'Map' langsung " +
             "jika semua tanah di situ boleh ditanami, atau layer Tilemap baru khusus penanda " +
             "(disarankan, supaya bisa pisahkan tanah dekoratif dari tanah yang bisa ditanami).")]
    [SerializeField] private Tilemap farmableTilemap;

    [Tooltip("Tilemap visual tanah sebelum dicangkul. Ambil sprite dari cell Tanah yang sama dengan Farmable.")]
    [SerializeField] private Tilemap soilTilemap;

    [Header("Prefab Petak")]
    [Tooltip("Prefab yang punya komponen GridTile.cs + BoxCollider2D")]
    [SerializeField] private GameObject plotTilePrefab;

    [Header("Wadah Hasil Spawn")]
    [Tooltip("GameObject kosong tempat semua GridTile hasil spawn dikumpulkan (biar Hierarchy rapi)")]
    [SerializeField] private Transform plotsParent;

    private void Start()
    {
        SpawnPlotsFromTilemap();
    }

    /// <summary>
    /// Membaca seluruh sel di dalam batas Tilemap, dan untuk tiap sel yang sudah dicat tile,
    /// buat 1 instance GridTile persis di tengah sel tersebut.
    /// </summary>
    private void SpawnPlotsFromTilemap()
    {
        if (farmableTilemap == null || plotTilePrefab == null)
        {
            Debug.LogWarning("[GridManager] Tilemap atau Prefab belum di-assign di Inspector.");
            return;
        }

        BoundsInt bounds = farmableTilemap.cellBounds;

        for (int x = bounds.xMin; x < bounds.xMax; x++)
        {
            for (int y = bounds.yMin; y < bounds.yMax; y++)
            {
                Vector3Int cellPos = new Vector3Int(x, y, 0);

                // Lewati sel yang tidak punya tile (area kosong di luar bentuk petak)
                if (!farmableTilemap.HasTile(cellPos)) continue;

                Vector3 worldPos = farmableTilemap.GetCellCenterWorld(cellPos);
                GameObject plotObject = Instantiate(plotTilePrefab, worldPos, Quaternion.identity, plotsParent);

                if (soilTilemap != null)
                {
                    GridTile gridTile = plotObject.GetComponent<GridTile>();
                    if (gridTile != null)
                        gridTile.SetUntilledSoilSprite(soilTilemap.GetSprite(cellPos));
                }
            }
        }

        SaveManager.ApplySavedTiles(FindObjectsByType<GridTile>(FindObjectsSortMode.None));

        Debug.Log($"[GridManager] Selesai spawn petak. Total posisi tile terdeteksi di area bounds: " +
                  $"{(bounds.xMax - bounds.xMin) * (bounds.yMax - bounds.yMin)}");
    }
}