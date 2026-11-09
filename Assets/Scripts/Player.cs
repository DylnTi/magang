using System.Collections;
using UnityEngine;
using UnityEngine.Tilemaps;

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

    [Header("Lari")]
    [SerializeField, Min(1f)] private float sprintMultiplier = 1.6f;

    [Header("Suara Langkah")]
    [SerializeField, Min(0.1f)] private float footstepInterval = 0.4f;

    [Header("Cahaya di Sekitar Player")]
    [SerializeField] private Color nightLightColor = new Color(1f, 0.82f, 0.58f, 1f);
    [SerializeField, Min(0f)] private float nightLightIntensity = 1.2f;
    [SerializeField, Min(0f)] private float nightLightInnerRadius = 0.8f;
    [SerializeField, Min(0.1f)] private float nightLightOuterRadius = 4f;
    [SerializeField, Range(0, 23)] private int nightLightStartsAt = 20;
    [SerializeField, Range(0, 23)] private int nightLightEndsAt = 5;
    [SerializeField, Min(0f)] private float globalDarknessThreshold = 0.45f;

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
    private float nextFootstepTime;
    private Tilemap roadTilemap;
    private Tilemap mapTilemap;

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
        GameSaveSystem.LoadIfPresent();
        CacheFootstepTilemaps();

        rb = GetComponent<Rigidbody2D>();
        if (GameSaveSystem.HasLoadedSave && GameSaveSystem.Data.hasPlayerPosition)
        {
            Vector3 savedPosition = new Vector3(
                GameSaveSystem.Data.playerX,
                GameSaveSystem.Data.playerY,
                GameSaveSystem.Data.playerZ);
            rb.position = savedPosition;
            transform.position = savedPosition;
        }

        // Pergerakan top-down tidak butuh gravitasi & rotasi fisik
        rb.gravityScale = 0f;
        rb.freezeRotation = true;

        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (animator == null) animator = GetComponent<Animator>();

        PlayerCircleLight circleLight = GetComponent<PlayerCircleLight>();
        if (circleLight == null)
            circleLight = gameObject.AddComponent<PlayerCircleLight>();
        circleLight.Configure(
            nightLightColor,
            nightLightIntensity,
            nightLightInnerRadius,
            nightLightOuterRadius,
            nightLightStartsAt,
            nightLightEndsAt,
            globalDarknessThreshold);

        Animation legacyAnimation = GetComponent<Animation>();
        if (legacyAnimation != null)
        {
            legacyAnimation.Stop();
            legacyAnimation.enabled = false;
        }
    }

    private void Update()
    {
        if (Time.timeScale <= 0f)
        {
            moveInput = Vector2.zero;
            UpdateAnimator();
            return;
        }

        if (InventoryPanelUI.IsMainInventoryOpen || isWateringAction)
        {
            moveInput = Vector2.zero;
            UpdateAnimator();
            return;
        }

        ReadInput();
        UpdateFootsteps();
        UpdateFacingDirection();
        UpdateAnimator();
        UpdateSpriteFlip();
    }

    private void FixedUpdate()
    {
        // Gerakkan lewat Rigidbody2D (bukan transform.Translate) supaya collision tetap akurat
        float speed = Input.GetKey(KeyCode.RightShift) ? moveSpeed * Mathf.Max(1f, sprintMultiplier) : moveSpeed;
        rb.MovePosition(rb.position + moveInput * speed * Time.fixedDeltaTime);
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

    private void UpdateFootsteps()
    {
        if (moveInput.sqrMagnitude <= 0.01f || Time.time < nextFootstepTime)
            return;

        bool onRoad = roadTilemap != null
            && roadTilemap.HasTile(roadTilemap.WorldToCell(transform.position));
        bool onMap = mapTilemap == null
            || mapTilemap.HasTile(mapTilemap.WorldToCell(transform.position));
        BGMController.PlayFootstep(onRoad, onMap);
        nextFootstepTime = Time.time + footstepInterval;
    }

    private void CacheFootstepTilemaps()
    {
        Tilemap[] tilemaps = FindObjectsByType<Tilemap>(FindObjectsInactive.Exclude, FindObjectsSortMode.None);
        foreach (Tilemap tilemap in tilemaps)
        {
            if (string.Equals(tilemap.gameObject.name, "Jalan", System.StringComparison.OrdinalIgnoreCase))
                roadTilemap = tilemap;
            else if (string.Equals(tilemap.gameObject.name, "Map", System.StringComparison.OrdinalIgnoreCase))
                mapTilemap = tilemap;
        }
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