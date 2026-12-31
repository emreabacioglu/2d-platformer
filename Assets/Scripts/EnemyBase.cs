using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

/// <summary>
/// Düşmanların ortak davranışı: can, hasar tepkisi, platformlar arası hareket ve
/// hazırlan > saldır > toparlan döngüsü. Alt sınıflar yalnızca nasıl hareket edip saldırdığını belirler.
/// </summary>
[RequireComponent(typeof(Collider2D))]
public abstract class EnemyBase : MonoBehaviour
{
    protected enum State { Move, Telegraph, Attack, Recover, Hurt }

    [Header("Can")]
    [Tooltip("Zor moddaki can")]
    [Min(1)] public int maxHealth = 7;
    [Tooltip("Kolay moddaki can")]
    [Min(1)] public int easyHealth = 5;
    [Tooltip("Hasar alınca sersemleme süresi (hasar animasyonu 0.4 sn)")]
    public float hurtTime = 0.4f;
    [Tooltip("Sersemleme bittikten sonra yeniden sersemletilemeyeceği süre; bu sürede de hasar alır")]
    [Min(0f)] public float stunImmunityTime = 1.5f;

    [Header("Hareket")]
    [FormerlySerializedAs("chaseSpeed")] public float moveSpeed = 3f;
    public float acceleration = 20f;
    [Tooltip("Sprite varsayılan olarak sağa bakıyorsa işaretle")]
    public bool spriteFacesRight = false;

    [Header("Zıplama")]
    [Tooltip("Zıplarken hedef yüzeyin ne kadar üstüne çıkar")]
    public float jumpClearance = 0.6f;
    public float maxJumpSpeedX = 5f;
    [Tooltip("İki zıplama arasındaki en kısa süre")]
    public float jumpInterval = 0.5f;

    [Header("Saldırı hazırlığı ve toparlanma")]
    public float telegraphTime = 0.6f;
    public float recoveryTime = 1f;
    [Tooltip("Toparlandıktan sonra tekrar saldırabilmesi için geçen süre")]
    [FormerlySerializedAs("chargeCooldown")] public float attackCooldown = 1f;
    public Color telegraphColor = new Color(1f, 0.25f, 0.25f);
    [Tooltip("Saldırıdan önceki titremenin genişliği (birim)")]
    public float jiggleAmount = 0.05f;
    [Tooltip("Saniyedeki titreme sayısı")]
    public float jiggleFrequency = 15f;

    public int CurrentHealth { get; private set; }

    /// <summary>Herhangi bir düşman öldüğünde çağrılır.</summary>
    public static event Action<EnemyBase> Died;

    protected Rigidbody2D rb;
    protected Collider2D col;
    protected Animator animator;
    protected int groundMask;
    protected PlayerHealth player;
    protected Collider2D playerCol;
    protected PlatformNode playerNode;
    protected State state;
    protected float stateTimer;
    protected float cooldownTimer;
    protected bool grounded;
    protected int currentAnimation;

    SpriteRenderer sr;
    SpriteRenderer jiggleSprite;
    DamageFeedback feedback;
    Color normalColor = Color.white;
    float jumpTimer;
    float recoveryLeft;
    float stunImmunity;
    bool hitWhileRecovering;
    bool dead;
    int runAnimation, telegraphAnimation, attackAnimation, recoverAnimation, hitAnimation;

    static readonly int DieHash = Animator.StringToHash("Die");

    /// <summary>Animator durumlarının ön eki, örn. "Shark" için "SharkRun", "SharkHit"...</summary>
    protected abstract string AnimationPrefix { get; }
    protected abstract string AttackAnimation { get; }

    /// <summary>Saldırı hazırlığında ve toparlanmada değilken her fizik adımında çağrılır.</summary>
    protected abstract void Move();
    /// <summary>Oyuncu şu an saldırıya uygun konumda mı?</summary>
    protected abstract bool CanAttack();
    protected abstract void BeginAttack(float direction);
    /// <summary>Saldırı sürerken her fizik adımında çağrılır; bitince EndAttack çağrılmalı.</summary>
    protected abstract void UpdateAttack();
    /// <summary>Oyuncuya değdiği her fizik adımında çağrılır; kendiliğinden hasar vermez.</summary>
    protected virtual void OnTouchPlayer() { }
    /// <summary>Öldüğü anda bir kez çağrılır; alt sınıf kendi ölüm efektini ekleyebilir.</summary>
    protected virtual void OnDied() { }

    protected static readonly List<EnemyBase> Active = new List<EnemyBase>();
    static readonly Dictionary<Type, EnemyBase> Chasers = new Dictionary<Type, EnemyBase>();
    static readonly List<PlatformNode> Options = new List<PlatformNode>();

    /// <summary>Sıra kendisinde değilken gezdiği platform.</summary>
    protected PlatformNode roamGoal;

    /// <summary>Her türden aynı anda yalnızca bir düşman oyuncunun peşine düşer; diğerleri platformlarda gezer.</summary>
    protected bool IsChaser => Chaser == this;
    protected bool ChaserIsAttacking
    {
        get
        {
            var chaser = Chaser;
            return chaser != null && (chaser.state == State.Telegraph || chaser.state == State.Attack);
        }
    }

    // Bu türün kovalayanı (yoksa ya da öldüyse null).
    EnemyBase Chaser => Chasers.TryGetValue(GetType(), out var chaser) && chaser != null && !chaser.dead ? chaser : null;

    protected SpriteRenderer Sprite => sr;
    protected bool IsDead => dead;
    protected Vector2 Center => col.bounds.center;
    protected Vector2 Feet => new Vector2(col.bounds.center.x, col.bounds.min.y);
    protected Vector2 ToPlayer => (Vector2)playerCol.bounds.center - Center;
    protected bool HasTarget => playerCol != null && !player.IsDead;

    protected virtual void Awake()
    {
        col = GetComponent<Collider2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
        if (sr != null) normalColor = sr.color;
        groundMask = LayerMask.GetMask("Ground");
        if (Difficulty.IsEasy) maxHealth = easyHealth;
        CurrentHealth = maxHealth;

        runAnimation = Animator.StringToHash(AnimationPrefix + "Run");
        telegraphAnimation = Animator.StringToHash(AnimationPrefix + "Telegraph");
        attackAnimation = Animator.StringToHash(AttackAnimation);
        recoverAnimation = Animator.StringToHash(AnimationPrefix + "Recover");
        hitAnimation = Animator.StringToHash(AnimationPrefix + "Hit");

        CreateJiggleSprite();
        if (!TryGetComponent(out feedback)) feedback = gameObject.AddComponent<DamageFeedback>();

        if (!TryGetComponent(out rb)) rb = gameObject.AddComponent<Rigidbody2D>();
        rb.bodyType = RigidbodyType2D.Dynamic;
        rb.gravityScale = 3f;
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        col.isTrigger = false;
        col.sharedMaterial = new PhysicsMaterial2D("EnemyNoFriction") { friction = 0f, bounciness = 0f };
    }

    void OnEnable() => Active.Add(this);

    void OnDisable()
    {
        bool wasChaser = IsChaser;
        Active.Remove(this);
        if (wasChaser) Chasers.Remove(GetType());
    }

    protected virtual void Start()
    {
        // Düşmanlar birbirinin yolunu kesmesin.
        foreach (var other in FindObjectsByType<EnemyBase>())
            if (other != this) Physics2D.IgnoreCollision(col, other.GetComponent<Collider2D>());
        // Kapı engelleri yalnızca oyuncuyu durdurur; düşmanlar kapı ile platform arasına sıkışmasın.
        foreach (var door in FindObjectsByType<Door>())
            Physics2D.IgnoreCollision(col, door.GetComponent<BoxCollider2D>());

        player = FindAnyObjectByType<PlayerHealth>();
        if (player == null) return;
        playerCol = player.GetComponent<Collider2D>();
        // Birbirlerini itmesinler; temas CheckPlayerContact içinde kontrol edilir.
        if (playerCol != null) Physics2D.IgnoreCollision(col, playerCol);
    }

    protected virtual void FixedUpdate()
    {
        if (dead) return;

        grounded = rb.linearVelocity.y < 0.1f &&
                   Physics2D.OverlapBox(Feet, new Vector2(col.bounds.size.x * 0.8f, 0.1f), 0f, groundMask);
        stateTimer -= Time.fixedDeltaTime;
        cooldownTimer -= Time.fixedDeltaTime;
        jumpTimer -= Time.fixedDeltaTime;
        stunImmunity -= Time.fixedDeltaTime;
        TrackPlayerNode();
        if (Chaser == null) PickChaser(null);

        switch (state)
        {
            case State.Move: Move(); break;
            case State.Telegraph: Telegraph(); break;
            case State.Attack: UpdateAttack(); break;
            case State.Recover: Recover(); break;
            case State.Hurt: Hurt(); break;
        }

        CheckPlayerContact();
    }

    // Aynı türden, oyuncuya en yakın olanı seçer. previous, başka aday varsa sırasını devreder.
    void PickChaser(EnemyBase previous)
    {
        EnemyBase best = null;
        float bestScore = float.MaxValue;
        foreach (var enemy in Active)
        {
            if (enemy.dead || enemy.GetType() != GetType()) continue;
            float score = enemy.playerCol != null ? enemy.ToPlayer.magnitude : 100f;
            if (enemy == previous) score += 1000f;
            if (score >= bestScore) continue;
            best = enemy;
            bestScore = score;
        }
        Chasers[GetType()] = best;
    }

    // Oyuncunun platformu dışında, kendi türünden en az düşman olan platformlardan rastgele birini seçer.
    protected void PickRoamGoal()
    {
        var myNode = PlatformNode.StandingOn(Feet);
        int fewest = int.MaxValue;
        Options.Clear();
        foreach (var node in PlatformNode.Nodes)
        {
            if (node == playerNode) continue;
            // Eşitlikte bulunduğu yerde kalmak yerine başka platforma geçsin.
            int score = CountSameType(node) * 2 + (node == myNode ? 1 : 0);
            if (score > fewest) continue;
            if (score < fewest) { Options.Clear(); fewest = score; }
            Options.Add(node);
        }
        roamGoal = Options.Count > 0 ? Options[UnityEngine.Random.Range(0, Options.Count)] : null;
    }

    // Bu platformda duran ya da oraya giden, aynı türden diğer düşmanlar.
    int CountSameType(PlatformNode node)
    {
        int count = 0;
        foreach (var enemy in Active)
        {
            if (enemy == this || enemy.dead || enemy.GetType() != GetType()) continue;
            var occupied = enemy.roamGoal != null ? enemy.roamGoal : PlatformNode.StandingOn(enemy.Feet);
            if (occupied == node) count++;
        }
        return count;
    }

    // Oyuncu havadayken en son üzerinde durduğu platform hatırlanır.
    void TrackPlayerNode()
    {
        if (playerCol == null || playerCol.attachedRigidbody.linearVelocity.y > 0.1f) return;
        var b = playerCol.bounds;
        var node = PlatformNode.StandingOn(new Vector2(b.center.x, b.min.y));
        if (node != null) playerNode = node;
    }

    // ---- Saldırı döngüsü ----

    protected bool TryStartAttack()
    {
        if (!grounded || cooldownTimer > 0f || !HasTarget || !CanAttack()) return false;
        Enter(State.Telegraph, telegraphTime, telegraphAnimation);
        return true;
    }

    void Telegraph()
    {
        if (grounded) Walk(0f);
        float toPlayer = ToPlayer.x;
        Face(toPlayer);
        // Saldırıya yaklaştıkça kızarır.
        if (sr != null) sr.color = Color.Lerp(telegraphColor, normalColor, stateTimer / telegraphTime);
        if (stateTimer <= 0f) BeginAttack(toPlayer >= 0f ? 1f : -1f);
    }

    protected void EnterAttack(float duration) => Enter(State.Attack, duration, attackAnimation);

    protected void EndAttack()
    {
        ResetColor();
        Enter(State.Recover, recoveryTime, recoverAnimation);
        if (IsChaser) PickChaser(this); // Toparlanırken sıra bir sonrakine geçer.
    }

    void Recover()
    {
        if (grounded) Walk(0f);
        if (stateTimer > 0f) return;
        // Toparlanırken vurulduysa beklemeden karşılık verebilir.
        cooldownTimer = hitWhileRecovering ? 0f : attackCooldown;
        hitWhileRecovering = false;
        Enter(State.Move, 0f, runAnimation);
    }

    void Hurt()
    {
        if (grounded) Walk(0f);

        // Toparlanma süresi hasar animasyonu sırasında da işler; art arda vurmak onu uzatmaz.
        if (recoveryLeft > 0f)
        {
            recoveryLeft -= Time.fixedDeltaTime;
            if (recoveryLeft <= 0f) cooldownTimer = attackCooldown;
        }
        // Saldırı hazırlığı hasar animasyonundan önceliklidir.
        else if (TryStartAttack()) return;

        if (stateTimer > 0f) return;
        if (recoveryLeft > 0f) { Enter(State.Recover, recoveryLeft, recoverAnimation); return; }
        // Sersemleme bitince beklemeden karşılık verebilir.
        cooldownTimer = 0f;
        hitWhileRecovering = false;
        Enter(State.Move, 0f, runAnimation);
    }

    void Enter(State next, float duration, int animation)
    {
        state = next;
        stateTimer = duration;
        Play(animation);
    }

    protected void Play(int animation)
    {
        currentAnimation = animation;
        if (animator != null && animator.HasState(0, animation)) animator.Play(animation, 0, 0f);
    }

    protected void ResetColor()
    {
        if (sr != null) sr.color = normalColor;
    }

    // ---- Hareket ----

    /// <summary>
    /// Komşu platforma zıplar ya da iner. Hedef hemen aşağıdaysa dropDirection yönündeki kenardan iner.
    /// </summary>
    protected void TravelTo(PlatformNode from, PlatformNode to, float dropDirection)
    {
        float x = Feet.x;
        float landingX = LandingX(to);
        float height = to.SurfaceY - from.SurfaceY;

        if (height < 0f && landingX > from.Left - 0.5f && landingX < from.Right + 0.5f)
        {
            Walk(dropDirection);
            return;
        }

        float gravity = -Physics2D.gravity.y * rb.gravityScale;
        float apex = Mathf.Max(height, 0f) + jumpClearance;
        float jumpSpeed = Mathf.Sqrt(2f * gravity * apex);
        float airTime = jumpSpeed / gravity + Mathf.Sqrt(2f * (apex - height) / gravity);
        float speedX = (landingX - x) / airTime;

        if (Mathf.Abs(speedX) > maxJumpSpeedX) { Walk(Mathf.Sign(landingX - x)); return; }
        if (jumpTimer > 0f) { Walk(0f); return; }

        jumpTimer = jumpInterval + airTime;
        if (Mathf.Abs(speedX) > 0.1f) Face(speedX);
        rb.linearVelocity = new Vector2(speedX, jumpSpeed);
    }

    protected float LandingX(PlatformNode node) => Mathf.Clamp(Feet.x, node.Left + 0.5f, node.Right - 0.5f);

    protected void Walk(float dir)
    {
        float vx = Mathf.MoveTowards(rb.linearVelocity.x, dir * moveSpeed, acceleration * Time.fixedDeltaTime);
        rb.linearVelocity = new Vector2(vx, rb.linearVelocity.y);
        if (dir != 0f) Face(dir);
    }

    protected void Face(float dir)
    {
        if (sr != null && dir != 0f) sr.flipX = spriteFacesRight ? dir < 0f : dir > 0f;
    }

    // ---- Hasar ----

    void CheckPlayerContact()
    {
        if (!HasTarget || !col.bounds.Intersects(playerCol.bounds)) return;
        OnTouchPlayer();
    }

    public void TakeHit(int amount)
    {
        if (dead) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        Debug.Log($"{name} hasar aldı, can: {CurrentHealth}/{maxHealth}");
        feedback.Play();
        if (CurrentHealth <= 0) { Die(); return; }

        // Saldırıya hazırlanırken ve saldırırken hasar alır ama durdurulamaz.
        if (state == State.Telegraph || state == State.Attack) return;

        if (state == State.Recover) hitWhileRecovering = true;
        // Art arda vuruşlar sersemlemeyi uzatmaz ve hemen yeniden başlatmaz.
        if (state == State.Hurt || stunImmunity > 0f) return;

        stunImmunity = hurtTime + stunImmunityTime;
        recoveryLeft = state == State.Recover ? stateTimer : 0f;
        Enter(State.Hurt, hurtTime, hitAnimation);
    }

    void Die()
    {
        dead = true;
        Died?.Invoke(this);
        GameSounds.Play(GameSounds.Library?.enemyDeath);
        rb.simulated = false;
        ResetColor();
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        if (animator != null && HasParam(animator, DieHash))
        {
            animator.SetTrigger(DieHash);
            Destroy(gameObject, 0.6f);
        }
        else Destroy(gameObject);
        OnDied();
    }

    protected static bool HasParam(Animator an, int hash)
    {
        foreach (var p in an.parameters) if (p.nameHash == hash) return true;
        return false;
    }

    // ---- Titreme ----

    // Titreme yalnızca görseldir: collider'ı oynatmamak için sprite'ın bir kopyası titretilir.
    void CreateJiggleSprite()
    {
        if (sr == null) return;
        var go = new GameObject("Jiggle Sprite");
        go.transform.SetParent(sr.transform, false);
        jiggleSprite = go.AddComponent<SpriteRenderer>();
        jiggleSprite.sharedMaterial = sr.sharedMaterial;
        jiggleSprite.sortingLayerID = sr.sortingLayerID;
        jiggleSprite.sortingOrder = sr.sortingOrder;
        jiggleSprite.enabled = false;
    }

    void LateUpdate()
    {
        if (jiggleSprite == null) return;
        bool jiggling = !dead && state == State.Telegraph;
        sr.enabled = !jiggling;
        jiggleSprite.enabled = jiggling;
        feedback.Target = jiggling ? jiggleSprite : sr;
        if (!jiggling) return;

        jiggleSprite.sprite = sr.sprite;
        jiggleSprite.flipX = sr.flipX;
        jiggleSprite.color = sr.color;
        float offset = Mathf.Sin(Time.time * jiggleFrequency * 2f * Mathf.PI) * jiggleAmount;
        jiggleSprite.transform.localPosition = new Vector3(offset, 0f, 0f);
    }
}
