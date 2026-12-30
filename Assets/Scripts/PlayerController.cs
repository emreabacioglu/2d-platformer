using System.Collections.Generic;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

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
    public Transform groundCheck;
    [Tooltip("Zemin kontrolünün ayakların altına ve üstüne uzandığı mesafe; genişliği collider'dan alınır")]
    public float groundCheckRadius = 0.15f;
    public LayerMask groundLayer;

    [Header("Saldırı")]
    [Tooltip("Saldırı animasyonlarının süresiyle aynı olmalı")]
    public float attackDuration = 0.25f;
    [Tooltip("Saldırı başladıktan ne kadar sonra hasar vermeye başlar")]
    public float attackHitDelay = 0.08f;
    [Tooltip("Bu süre içinde tekrar saldırılırsa kombo devam eder")]
    public float comboResetTime = 0.4f;
    [Tooltip("Saldırı bitmeden basılan saldırıyı hatırlama süresi")]
    public float attackBufferTime = 0.2f;
    [Tooltip("Sağa bakarken vuruş alanının merkezi (sola bakınca aynalanır)")]
    public Vector2 attackOffset = new Vector2(0.65f, 0f);
    public Vector2 attackSize = new Vector2(0.8f, 0.9f);
    public int attackDamage = 1;

    [Header("Havada aşağı vuruş")]
    [Tooltip("Vuruş alanının merkezi, oyuncunun ayaklarına göre")]
    public Vector2 downAttackOffset = new Vector2(0f, -0.2f);
    public Vector2 downAttackSize = new Vector2(0.8f, 0.7f);
    [Tooltip("Aşağı vuruş düşmana değince yukarı sekme hızı (normal zıplama: jumpForce)")]
    public float downAttackBounce = 7f;

    [Header("Vuruş hissi")]
    [Tooltip("Düşmana vurunca oyunun donma süresi (saniye); 0 kapatır")]
    [Min(0f)] public float hitStopTime = 0.05f;
    [Tooltip("Düşmana vurunca kameranın sarsılma miktarı (birim); 0 kapatır")]
    [Min(0f)] public float hitShakeAmount = 0.08f;
    [Min(0f)] public float hitShakeTime = 0.15f;

    [Header("Toz")]
    [Tooltip("Bundan yavaş inişlerde toz çıkmaz (birim/saniye)")]
    [Min(0f)] public float landDustMinSpeed = 4f;
    [Tooltip("Koşarken iki toz arasındaki süre (saniye); 0 koşu tozunu kapatır")]
    [Min(0f)] public float runDustInterval = 0.22f;

    [Header("Animasyon")]
    public Animator animator;

    Rigidbody2D rb;
    SpriteRenderer sr;
    Collider2D col;
    float inputX;
    bool isGrounded;
    float coyoteCounter;
    float jumpBufferCounter;
    bool controlsEnabled = true;
    float attackTimer;
    float attackBufferCounter;
    float comboTimer;
    int comboStep;
    bool lastAttackInAir;
    bool canCutJump;
    float fallSpeed;
    float runDustTimer;
    DustLibrary dust;
    readonly HashSet<EnemyBase> hitThisSwing = new HashSet<EnemyBase>();

    bool IsAttacking => attackTimer > 0f;
    bool FacingLeft => sr != null && sr.flipX;

    static readonly int SpeedHash = Animator.StringToHash("Speed");
    static readonly int GroundedHash = Animator.StringToHash("IsGrounded");
    static readonly int VelYHash = Animator.StringToHash("VelocityY");
    static readonly int[] GroundAttackStates =
    {
        Animator.StringToHash("Attack1"), Animator.StringToHash("Attack2"), Animator.StringToHash("Attack3")
    };
    static readonly int[] AirAttackStates =
    {
        Animator.StringToHash("AirAttack1"), Animator.StringToHash("AirAttack2")
    };

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        if (animator == null) animator = GetComponentInChildren<Animator>();
        rb.freezeRotation = true;
        dust = DustLibrary.Load();
        // Sürtünme olmazsa duvara doğru basılı tutunca karakter yapışmaz, aşağı kayar.
        col = GetComponent<Collider2D>();
        col.sharedMaterial = new PhysicsMaterial2D("PlayerNoFriction") { friction = 0f, bounciness = 0f };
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
            canCutJump = true;
            GameSounds.Play(GameSounds.Library?.jump);
            if (dust != null) PlayDust(dust.jump);
        }

        // Tuşu erken bırakmak yalnızca zıplamayı kısaltır, düşmandan sekmeyi değil.
        if (ReadJumpReleased() && canCutJump && rb.linearVelocity.y > 0f)
            rb.linearVelocity = new Vector2(rb.linearVelocity.x, rb.linearVelocity.y * 0.5f);

        // Saldırı sırasında yön kilitli kalır.
        attackTimer -= Time.deltaTime;
        if (sr != null && inputX != 0 && !IsAttacking)
        {
            bool turned = sr.flipX != inputX < 0;
            sr.flipX = inputX < 0;
            if (turned && isGrounded && dust != null) PlayDust(dust.turn);
        }
        UpdateRunDust();
        UpdateAttack();

        if (animator != null)
        {
            animator.SetFloat(SpeedHash, Mathf.Abs(inputX));
            animator.SetBool(GroundedHash, isGrounded);
            animator.SetFloat(VelYHash, rb.linearVelocity.y);
        }
    }

    void FixedUpdate()
    {
        bool wasGrounded = isGrounded;
        // Yükselirken yerde sayılmaz; tek yönlü platformların içinden geçerken tekrar zıplanamaz.
        isGrounded = groundCheck != null && rb.linearVelocity.y < 0.1f &&
                     Physics2D.OverlapBox(groundCheck.position, GroundCheckSize(), 0f, groundLayer);
        // Yere değince hız sıfırlandığı için havadaki son düşüş hızı hatırlanır.
        if (isGrounded && !wasGrounded && fallSpeed >= landDustMinSpeed && dust != null) PlayDust(dust.land);
        fallSpeed = isGrounded ? 0f : -rb.linearVelocity.y;
        if (controlsEnabled)
            rb.linearVelocity = new Vector2(inputX * moveSpeed, rb.linearVelocity.y);

        if (!IsAttacking) return;
        if (lastAttackInAir)
        {
            // Hızlı düşerken düşmanın içinden geçmemek için gecikmesiz vurur; yere inince vuruş biter.
            if (!isGrounded && HitEnemies(DownAttackCenter(), downAttackSize)) BounceOffEnemy();
        }
        else if (attackDuration - attackTimer >= attackHitDelay) HitEnemies(AttackCenter(), attackSize);
    }

    // Collider kadar geniş olmalı: platform kenarında dururken de yerde sayılsın. Duvara değmemesi için biraz dar.
    Vector2 GroundCheckSize() => new Vector2(col.bounds.size.x * 0.9f, groundCheckRadius * 2f);

    // Gerçek hıza bakar: duvara doğru koşarken toz çıkmaz.
    void UpdateRunDust()
    {
        bool running = isGrounded && inputX != 0 && Mathf.Abs(rb.linearVelocity.x) > moveSpeed * 0.5f;
        if (!running) { runDustTimer = 0f; return; }
        runDustTimer += Time.deltaTime;
        if (runDustInterval <= 0f || runDustTimer < runDustInterval) return;
        runDustTimer = 0f;
        if (dust != null) PlayDust(dust.turn);
    }

    void PlayDust(Sprite[] frames)
    {
        // Zemin kontrolü yere değmeden biraz önce tetiklenebilir; toz havada kalmasın diye zemin aranır.
        var feet = new Vector2(col.bounds.center.x, col.bounds.min.y);
        var hit = Physics2D.BoxCast(col.bounds.center, new Vector2(GroundCheckSize().x, 0.05f), 0f, Vector2.down,
            col.bounds.extents.y + 0.5f, groundLayer);
        if (hit) feet.y = hit.point.y;
        DustEffect.Play(frames, dust.frameTime, feet, FacingLeft, sr);
    }

    void UpdateAttack()
    {
        comboTimer -= Time.deltaTime;
        if (ReadAttackPressed()) attackBufferCounter = attackBufferTime;
        else attackBufferCounter -= Time.deltaTime;

        if (attackBufferCounter <= 0f || IsAttacking) return;

        bool inAir = !isGrounded;
        int[] states = inAir ? AirAttackStates : GroundAttackStates;
        bool continueCombo = comboTimer > 0f && inAir == lastAttackInAir;
        comboStep = continueCombo ? (comboStep + 1) % states.Length : 0;
        lastAttackInAir = inAir;

        attackBufferCounter = 0f;
        attackTimer = attackDuration;
        hitThisSwing.Clear();
        comboTimer = attackDuration + comboResetTime;
        if (animator != null) animator.Play(states[comboStep], 0, 0f);
        GameSounds.Play(GameSounds.Library?.swing);
    }

    Vector2 AttackCenter()
    {
        float side = FacingLeft ? -1f : 1f;
        return (Vector2)transform.position + new Vector2(attackOffset.x * side, attackOffset.y);
    }

    Vector2 DownAttackCenter() => new Vector2(col.bounds.center.x, col.bounds.min.y) + downAttackOffset;

    void BounceOffEnemy()
    {
        canCutJump = false;
        rb.linearVelocity = new Vector2(rb.linearVelocity.x, Mathf.Max(rb.linearVelocity.y, downAttackBounce));
        GameSounds.Play(GameSounds.Library?.stomp);
    }

    /// <summary>Alandaki düşmanlara hasar verir; bu adımda yeni bir düşmana vurduysa true döner.</summary>
    bool HitEnemies(Vector2 center, Vector2 size)
    {
        bool hitAny = false;
        foreach (var hit in Physics2D.OverlapBoxAll(center, size, 0f))
        {
            var enemy = hit.GetComponentInParent<EnemyBase>();
            // Her savuruş aynı düşmana yalnızca bir kez vurur.
            if (enemy == null || !hitThisSwing.Add(enemy)) continue;
            // Aynı savuruşta birden fazla düşmana vurulsa da ses, donma ve sarsıntı bir kez olur.
            if (hitThisSwing.Count == 1)
            {
                GameSounds.Play(GameSounds.Library?.enemyHit);
                HitStop.Play(hitStopTime);
                CameraFollow.Shake(hitShakeAmount, hitShakeTime);
            }
            enemy.TakeHit(attackDamage);
            hitAny = true;
        }
        return hitAny;
    }

    public void SetControls(bool enabled)
    {
        controlsEnabled = enabled;
        if (!enabled)
        {
            attackTimer = 0f;
            attackBufferCounter = 0f;
            comboTimer = 0f;
        }
    }

    public float ReadHorizontal()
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

    public bool ReadJumpPressed()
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

    public bool ReadAttackPressed()
    {
#if ENABLE_INPUT_SYSTEM
        var k = Keyboard.current;
        var m = Mouse.current;
        return (k != null && k.jKey.wasPressedThisFrame) || (m != null && m.leftButton.wasPressedThisFrame);
#else
        return Input.GetButtonDown("Fire1");
#endif
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireCube(AttackCenter(), attackSize);

        if (col == null) col = GetComponent<Collider2D>();
        if (col != null) Gizmos.DrawWireCube(DownAttackCenter(), downAttackSize);

        if (groundCheck == null) return;
        Gizmos.color = Color.yellow;
        if (col != null) Gizmos.DrawWireCube(groundCheck.position, GroundCheckSize());
    }
}
