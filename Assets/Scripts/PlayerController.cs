using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

// Oyuncu: sağa/sola yürüme, zıplama, animasyon parametreleri, yön çevirme.
// Gerekli: Rigidbody2D + Collider2D (CapsuleCollider2D önerilir) + Animator (opsiyonel).
[RequireComponent(typeof(Rigidbody2D))]
public class PlayerController : MonoBehaviour
{
    [Header("Hareket")]
    public float moveSpeed = 6f;
    public float jumpForce = 12f;
    [Tooltip("Zemin kenarından düştükten sonra hâlâ zıplayabileceğin süre")]
    public float coyoteTime = 0.1f;
    [Tooltip("Yere değmeden hemen önce basılan zıplamayı hatırlama süresi")]
    public float jumpBufferTime = 0.1f;

    [Header("Zemin Kontrolü")]
    public Transform groundCheck;          // Karakterin ayaklarının altına boş bir obje koy
    public float groundCheckRadius = 0.15f;
    public LayerMask groundLayer;          // Tilemap'in layer'ı (ör. "Ground")

    [Header("Animasyon")]
    public Animator animator;              // Boş bırakılırsa otomatik bulunur

    Rigidbody2D rb;
    SpriteRenderer sr;
    float inputX;
    bool isGrounded;
    float coyoteCounter;
    float jumpBufferCounter;
    bool controlsEnabled = true;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int VelYHash = Animator.StringToHash("VelocityY");

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        rb.freezeRotation = true;
    }

    void Update()
    {
        if (!controlsEnabled) { inputX = 0; return; }

        inputX = ReadHorizontal();

        if (ReadJumpPressed()) jumpBufferCounter = jumpBufferTime;
        else jumpBufferCounter -= Time.deltaTime;

        coyoteCounter = isGrounded ? coyoteTime : coyoteCounter - Time.deltaTime;

        if (jumpBufferCounter > 0f && coyoteCounter > 0f)
        {
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, jumpForce);
            jumpBufferCounter = 0f;
            coyoteCounter = 0f;
        }

        // Tuş bırakılınca kısa zıplama
        if (ReadJumpReleased() && rb.linearVelocity.y > 0f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);

        // Yön çevirme
        if (sr != null && inputX != 0) sr.flipX = inputX < 0;

        if (animator != null)
        {
            animator.SetFloat(SpeedHash, Mathf.Abs(inputX));
            animator.SetBool(GroundedHash, isGrounded);
            animator.SetFloat(VelYHash, rb.linearVelocity.y);
        }
    }

    void FixedUpdate()
    {
        isGrounded = groundCheck != null &&
                     Physics2D.OverlapCircle(groundCheck.position, groundCheckRadius, groundLayer);
        // Hasar alınca kısa süre kontrol kapalı: geri itilme (knockback) bozulmasın
        if (controlsEnabled)
            rb.linearVelocity = new Vector2(inputX * moveSpeed, rb.linearVelocity.y);
    }

    public void SetControls(bool enabled) => controlsEnabled = enabled;

    // Düşmana üstten basınca küçük sekme için
    public void Bounce(float force) => rb.linearVelocity = new Vector2(rb.linearVelocity.x, force);

    // ---- Girdi (hem yeni Input System hem eski Input Manager ile çalışır) ----
    float ReadHorizontal()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        if (k == null) return 0;
        float x = 0;
        if (k.aKey.isPressed || k.leftArrowKey.isPressed) x -= 1;
        if (k.dKey.isPressed || k.rightArrowKey.isPressed) x += 1;
        return x;
#else
        return Input.GetAxisRaw("Horizontal");
#endif
    }

    bool ReadJumpPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.spaceKey.wasPressedThisFrame || k.wKey.wasPressedThisFrame || k.upArrowKey.wasPressedThisFrame);
#else
        return Input.GetButtonDown("Jump");
#endif
    }

    bool ReadJumpReleased()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        return k != null && (k.spaceKey.wasReleasedThisFrame || k.wKey.wasReleasedThisFrame || k.upArrowKey.wasReleasedThisFrame);
#else
        return Input.GetButtonUp("Jump");
#endif
    }

    void OnDrawGizmosSelected()
    {
        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(groundCheck.position, groundCheckRadius);
    }
}
