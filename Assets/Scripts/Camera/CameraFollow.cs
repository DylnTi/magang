using UnityEngine;

/// <summary>
/// Membuat kamera mengikuti target (Player) secara halus. Pasang di GameObject "Main Camera".
/// Cocok untuk kamera 2D Orthographic top-down.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Target")]
    [Tooltip("Objek yang diikuti kamera, biasanya drag Player ke sini")]
    [SerializeField] private Transform target;

    [Header("Pengaturan Follow")]
    [Tooltip("Offset posisi kamera terhadap target. Z harus tetap negatif (misal -10) supaya kamera tidak menembus sprite 2D")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 0f, -10f);

    [Tooltip("Waktu (detik) untuk kamera 'mengejar' target. Semakin kecil = semakin responsif/kaku, semakin besar = semakin halus/lambat")]
    [SerializeField] private float smoothTime = 0.15f;

    [Header("Batas Area Kamera (opsional)")]
    [Tooltip("Aktifkan jika ingin kamera tidak keluar dari batas peta kebun")]
    [SerializeField] private bool useBounds = false;
    [SerializeField] private Vector2 minBounds;
    [SerializeField] private Vector2 maxBounds;

    private Vector3 velocity = Vector3.zero;

    private void LateUpdate()
    {
        if (target == null) return;

        Vector3 desiredPosition = target.position + offset;

        if (useBounds)
        {
            desiredPosition.x = Mathf.Clamp(desiredPosition.x, minBounds.x, maxBounds.x);
            desiredPosition.y = Mathf.Clamp(desiredPosition.y, minBounds.y, maxBounds.y);
        }

        // SmoothDamp dipakai (bukan langsung set posisi) supaya gerak kamera terasa halus, tidak kaku mengikuti tiap pixel gerak player
        transform.position = Vector3.SmoothDamp(transform.position, desiredPosition, ref velocity, smoothTime);
    }

    /// <summary>Dipanggil dari script lain kalau target perlu diganti runtime (misal ganti karakter).</summary>
    public void SetTarget(Transform newTarget) => target = newTarget;
}