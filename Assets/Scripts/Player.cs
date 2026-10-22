using System.Collections;
using UnityEngine;

/// <summary>
/// Kontrol pergerakan karakter pemain (top-down 2D). Pasang di GameObject "Player"
/// pada grup "-- ENTITIES --". Pakai Rigidbody2D supaya pergerakan halus dan collision
/// dengan tile/objek lain (CompostBin, dsb.) tertangani otomatis oleh physics engine.
/// </summary>
[RequireComponent(typeof(Rigidbody2D))]
public class Player : MonoBehaviour
{
    // Static Instance agar script lain (seperti InventoryManager & WorldItem) 
    // bisa mengakses Player tanpa memicu warning 'Obsolete' di Unity 6.
    public static Player Instance { get; private set; }

    [Header("Pergerakan")]
    [Tooltip("Kecepatan gerak pemain (unit/detik)")]
    [SerializeField] private float moveSpeed = 3.5f;

    [Tooltip("Tombol untuk bergerak mundur (default: S)")]
    [SerializeField] private KeyCode backwardKey = KeyCode.S;

    [Header("Referensi Visual (opsional)")]
    [Tooltip("SpriteRenderer pemain; arah kiri/kanan berasal dari clip animasi")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Tooltip("Animator pemain (opsional). Kalau diisi, script otomatis kirim parameter " +
             "float MoveX, float MoveY, dan bool IsMoving — cocok untuk Blend Tree gaya Stardew Valley")]
    [SerializeField] private Animator animator;

    [Header("Animasi Aksi")]
    [SerializeField, Min(0.1f)] private float wateringActionDuration = 0.8f;

    private Rigidbody2D rb;
    private Vector2 moveInput;
    private Coroutine wateringActionRoutine;
    private bool isWateringAction;

    /// <summary>Arah hadap terakhir pemain (berguna untuk sistem interaksi/animasi idle).</summary>
    public Vector2 FacingDirection { get; private set; } = Vector2.down;

    private void Awake()
    {
        // Inisialisasi Singleton Pattern
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        rb = GetComponent<Rigidbody2D>();

        // Pergerakan top-down tidak butuh gravitasi & rotasi fisik
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (animator == null) animator = GetComponent<Animator>();

        Animation legacyAnimation = GetComponent<Animation>();
        if (legacyAnimation != null)
        {
            legacyAnimation.Stop();
            legacyAnimation.enabled = false;
        }
    }

    private void Update()
    {
        if (InventoryPanelUI.IsMainInventoryOpen || isWateringAction)
        {
            moveInput = Vector2.zero;
            UpdateAnimator();
            return;
        }

        ReadInput();
        UpdateFacingDirection();
        UpdateAnimator();
        UpdateSpriteFlip();
    }

    private void FixedUpdate()
    {
        // Gerakkan lewat Rigidbody2D (bukan transform.Translate) supaya collision tetap akurat
        rb.MovePosition(rb.position + moveInput * moveSpeed * Time.fixedDeltaTime);
    }

    private void ReadInput()
    {
        float h = Input.GetAxisRaw("Horizontal"); // A/D atau panah kiri-kanan
        float v = Input.GetAxisRaw("Vertical");   // W/S atau panah atas-bawah

        if (Input.GetKey(backwardKey))
            v = -1f;

        moveInput = new Vector2(h, v);

        // Normalisasi supaya gerak diagonal tidak lebih cepat dari gerak lurus
        if (moveInput.sqrMagnitude > 1f)
            moveInput.Normalize();
    }

    private void UpdateFacingDirection()
    {
        if (moveInput.sqrMagnitude > 0.01f)
            FacingDirection = moveInput.normalized;
    }

    private void UpdateAnimator()
    {
        if (animator == null) return;

        animator.SetFloat("MoveX", moveInput.x);
        animator.SetFloat("MoveY", moveInput.y);
        animator.SetBool("IsMoving", moveInput.sqrMagnitude > 0.01f);
    }

    public void PlayWateringAnimation()
    {
        if (wateringActionRoutine != null)
            StopCoroutine(wateringActionRoutine);

        isWateringAction = true;
        moveInput = Vector2.zero;

        if (animator != null)
        {
            animator.ResetTrigger("WateringAction");
            animator.SetBool("IsWatering", true);
            animator.SetTrigger("WateringAction");
        }

        wateringActionRoutine = StartCoroutine(EndWateringAction());
    }

    private IEnumerator EndWateringAction()
    {
        yield return new WaitForSeconds(wateringActionDuration);

        if (animator != null)
            animator.SetBool("IsWatering", false);

        isWateringAction = false;
        wateringActionRoutine = null;
    }

    private void UpdateSpriteFlip()
    {
        if (spriteRenderer == null) return;
        spriteRenderer.flipX = false;
    }

    /// <summary>
    /// Posisi target 1 tile di depan pemain sesuai arah hadap. Berguna nanti untuk sistem
    /// interaksi jarak dekat (misal deteksi GridTile terdekat lewat Physics2D.OverlapCircle).
    /// </summary>
    public Vector2 GetInteractionPoint(float distance = 0.6f)
    {
        return (Vector2)transform.position + FacingDirection * distance;
    }
}