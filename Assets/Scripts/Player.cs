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

    [Header("Referensi Visual (opsional)")]
    [Tooltip("SpriteRenderer pemain, dipakai untuk membalik arah hadap (flip) kiri/kanan")]
    [SerializeField] private SpriteRenderer spriteRenderer;

    [Tooltip("Animator pemain (opsional). Kalau diisi, script otomatis kirim parameter " +
             "float MoveX, float MoveY, dan bool IsMoving — cocok untuk Blend Tree gaya Stardew Valley")]
    [SerializeField] private Animator animator;

    private Rigidbody2D rb;
    private Vector2 moveInput;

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
    }

    private void Update()
    {
        if (InventoryPanelUI.IsMainInventoryOpen)
        {
            moveInput = Vector2.zero;
            UpdateAnimator();
            return;
        }

        ReadInput();
        UpdateFacingDirection();
        UpdateAnimator();
    }

    private void FixedUpdate()
    {
        // Gerakkan lewat Rigidbody2D (bukan transform.Translate) supaya collision tetap akurat
        rb.MovePosition(rb.position + moveInput * moveSpeed * Time.fixedDeltaTime);
    }

    private void ReadInput()
    {
        bool moveLeft = Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow);
        bool moveRight = Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow);
        bool moveUp = Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow);
        bool moveDown = Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow);

        float horizontal = (moveRight ? 1f : 0f) - (moveLeft ? 1f : 0f);
        float vertical = (moveUp ? 1f : 0f) - (moveDown ? 1f : 0f);
        moveInput = new Vector2(horizontal, vertical);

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

        Vector2 animationDirection = moveInput.sqrMagnitude > 0.01f
            ? moveInput
            : FacingDirection;
        animator.SetFloat("MoveX", animationDirection.x);
        animator.SetFloat("MoveY", animationDirection.y);
        animator.SetBool("IsMoving", moveInput.sqrMagnitude > 0.01f);
        animator.SetBool("IsWatering", GridTile.SelectedTool == ToolType.WateringCan);
    }

    public void PlayWateringAnimation()
    {
        if (animator != null && GridTile.SelectedTool == ToolType.WateringCan)
            animator.SetTrigger("WateringAction");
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