using UnityEngine;

/// <summary>
/// Kotak highlight visual (kayak reference "Voice of Nature") yang nunjukkin petak
/// target interaksi, mengikuti posisi 1 tile di depan Player sesuai arah hadapnya.
/// MURNI VISUAL - tidak mengubah cara interaksi (tetap klik mouse ke tile buat aksinya).
/// Pasang di GameObject baru "TileCursor" dengan SpriteRenderer (sprite kotak/border merah).
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class TileTargetCursor : MonoBehaviour
{
    [Header("Referensi")]
    [Tooltip("Kosongkan biar dicari otomatis lewat FindAnyObjectByType")]
    [SerializeField] private Player player;

    [Header("Grid")]
    [Tooltip("Harus SAMA PERSIS dengan Cell Size di komponen Grid kamu (biasanya 1)")]
    [SerializeField] private float tileSize = 1f;

    private SpriteRenderer cursorRenderer;

    private void Awake()
    {
        cursorRenderer = GetComponent<SpriteRenderer>();
        if (player == null) player = FindAnyObjectByType<Player>();
    }

    private void LateUpdate()
    {
        if (player == null) return;

        // Titik 1 tile di depan Player sesuai arah hadap (pakai method yang sudah ada di Player.cs)
        Vector2 target = player.GetInteractionPoint(tileSize);

        // Snap ke TENGAH grid cell terdekat, biar kotaknya pas nempel di 1 petak, bukan ngambang
        float snappedX = Mathf.Floor(target.x / tileSize) * tileSize + tileSize / 2f;
        float snappedY = Mathf.Floor(target.y / tileSize) * tileSize + tileSize / 2f;

        transform.position = new Vector3(snappedX, snappedY, transform.position.z);
    }

    /// <summary>Sembunyikan/tampilkan cursor, misal cuma muncul saat alat tertentu dipilih.</summary>
    public void SetVisible(bool visible)
    {
        if (cursorRenderer != null) cursorRenderer.enabled = visible;
    }

    /// <summary>Cari GridTile yang ada TEPAT di posisi kotak merah ini sekarang. Null kalau tidak ada.</summary>
    public GridTile GetTargetTile()
    {
        Collider2D[] hits = Physics2D.OverlapPointAll(transform.position);
        for (int i = 0; i < hits.Length; i++)
        {
            GridTile tile = hits[i].GetComponentInParent<GridTile>();
            if (tile != null) return tile;
        }

        return null;
    }
}