using UnityEngine;

/// <summary>
/// Son odanın boss'u: dev yengeç. Üç saldırısı var ve hepsini önceden haber verir:
/// sıçrayıp oyuncunun üstüne iner, art arda büyük inci atar, karşı duvara kadar hücum eder.
/// Canı yarıya inince öfkelenir: hızlanır, iki kez sıçrar ve daha çok inci atar.
/// Yalnızca sıçrarken ve hücum ederken dokunmak hasar verir (kırmızı çerçeve görünür).
/// </summary>
public class BossCrab : EnemyBase
{
    enum Attack { Leap, Volley, Charge }

    [Header("Boss")]
    [Tooltip("Can barının üstünde yazan ad")]
    public string displayName = "Giant crab";
    [Tooltip("Çarpınca ve incileriyle verdiği hasar")]
    public int damage = 2;
    [Tooltip("Belirdikten sonra ilk saldırıya kadar geçen süre")]
    public float firstAttackDelay = 1.2f;
    [Tooltip("Can bu orana inince öfkelenir")]
    [Range(0f, 1f)] public float rageRatio = 0.5f;
    [Tooltip("Öfkeliyken hazırlık ve dinlenme sürelerinin çarpanı")]
    [Range(0.3f, 1f)] public float rageTimeScale = 0.8f;
    [Tooltip("Kolay modda saldırı hazırlığının çarpanı; büyüdükçe kaçmak kolaylaşır")]
    [Min(1f)] public float easyTelegraphScale = 1.3f;
    [Tooltip("Öfkelenince bir platformda çıkan can iksiri sayısı")]
    [Min(0)] public int ragePotions = 1;

    [Header("Sıçrama")]
    public float leapTelegraph = 0.8f;
    [Tooltip("İndikten sonra dinlenme süresi; oyuncunun vurma fırsatı")]
    public float leapRecovery = 1.3f;
    [Tooltip("En alçak sıçramanın yüksekliği; oyuncu yüksekteyse daha yükseğe sıçrar")]
    public float leapHeight = 3f;
    [Tooltip("Öfkeliyken iki sıçrama arasındaki bekleme")]
    public float secondLeapDelay = 0.45f;
    [Tooltip("İnince iki yana yayılan incilerin hızı")]
    public float shockwaveSpeed = 6f;

    [Header("İnci yağmuru")]
    public EnemyProjectile projectilePrefab;
    public float volleyTelegraph = 0.7f;
    public float volleyRecovery = 1f;
    public int volleyShots = 3;
    public int rageVolleyShots = 5;
    [Tooltip("İki inci arasındaki süre")]
    public float shotInterval = 0.6f;
    public float shotSpeed = 7f;
    [Tooltip("İncilerin normal yengecin incisine göre boyutu")]
    public float shotScale = 2.2f;

    [Header("Hücum")]
    public float chargeTelegraph = 0.9f;
    [Tooltip("Duvara çarptıktan sonra sersem kalma süresi; en uzun vurma fırsatı")]
    public float chargeRecovery = 2f;
    public float chargeSpeed = 10f;

    const float LeapTravelPart = 0.65f; // Havadaki sürenin bu kadarında hedefin üstüne varır, sonra dik iner.
    const float MaxLeapHeight = 4.5f;   // Tavana çarpmasın.
    const float MaxAttackTime = 4f;     // Bir şeye takılırsa saldırı sonsuza kadar sürmesin.
    const float ShotHeight = 0.5f;      // Yerdeki incinin zeminden yüksekliği; üstünden zıplanabilir.
    const float HintInterval = 0.1f;

    static readonly int IdleAnimation = Animator.StringToHash("CrabIdle");
    static readonly int RunAnimation = Animator.StringToHash("CrabRun");
    static readonly int ShootAnimation = Animator.StringToHash("CrabShoot");
    static readonly Color Dust = new Color(0.9f, 0.85f, 0.7f);
    static readonly Color Pearl = new Color(0.8f, 0.9f, 1f);

    PlatformNode ground;
    float groundY;
    Attack attack = Attack.Volley;
    float attackDir;
    float targetX;
    float leapSpeedX;
    float airTime;
    float pauseTimer;
    float shotTimer;
    float hintTimer;
    int leapsLeft;
    int shotsLeft;
    bool airborne;
    bool enraged;
    bool dangerous;
    DamageOutline outline;
    ParticleSystem trail;

    protected override string AnimationPrefix => "Crab";
    protected override string AttackAnimation => "CrabShoot";

    float TimeScale => enraged ? rageTimeScale : 1f;
    float Margin => col.bounds.extents.x + 0.3f;
    float LeftLimit => ground != null ? ground.Left + Margin : float.MinValue;
    float RightLimit => ground != null ? ground.Right - Margin : float.MaxValue;

    protected override void Awake()
    {
        base.Awake();
        if (Sprite != null)
        {
            outline = DamageOutline.Add(Sprite);
            outline.Visible = false;
        }
        trail = EffectBurst.CreateTrail(transform, new Color(1f, 0.2f, 0.15f), 70f, 1.5f, 0.25f, -0.1f, 0.9f);
    }

    protected override void Start()
    {
        base.Start();
        foreach (var node in PlatformNode.Nodes)
            if (ground == null || node.SurfaceY < ground.SurfaceY) ground = node;
        groundY = ground != null ? ground.SurfaceY : Feet.y;

        // Hep zeminde dövüşür; platformların içinden geçer, üstlerinde durmaz.
        foreach (var node in PlatformNode.Nodes)
        {
            if (node == ground) continue;
            foreach (var platform in node.GetComponents<Collider2D>()) Physics2D.IgnoreCollision(col, platform);
        }

        cooldownTimer = firstAttackDelay;
        BossHud.Create(this, displayName);
        GameSounds.Play(GameSounds.Library?.cannonLand);
        CameraFollow.Shake(0.2f, 0.5f);
    }

    // Çerçeve ve iz yalnızca dokununca hasar verdiği sürede görünür.
    void Update()
    {
        bool nowDangerous = !IsDead && state == State.Attack && attack != Attack.Volley;
        if (nowDangerous == dangerous) return;
        dangerous = nowDangerous;
        if (outline != null) outline.Visible = dangerous;
        if (trail == null) return;
        if (dangerous) trail.Play();
        else trail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    protected override void FixedUpdate()
    {
        base.FixedUpdate();
        if (IsDead) return;
        if (!enraged && CurrentHealth <= maxHealth * rageRatio) Enrage();
        ShowHint();
    }

    protected override void Move()
    {
        if (!grounded) return;
        if (TryStartAttack()) return;

        float toPlayer = HasTarget ? ToPlayer.x : 0f;
        float dir = Mathf.Abs(toPlayer) > 1.5f ? Mathf.Sign(toPlayer) : 0f;
        if (dir > 0f && Feet.x >= RightLimit || dir < 0f && Feet.x <= LeftLimit) dir = 0f;
        Walk(dir);
        if (dir == 0f) Face(toPlayer);

        int animation = dir != 0f ? RunAnimation : IdleAnimation;
        if (animation != currentAnimation) Play(animation);
    }

    void Enrage()
    {
        enraged = true;
        GameSounds.Play(GameSounds.Library?.cannonLand);
        CameraFollow.Shake(0.25f, 0.6f);
        ScreenGlow.Play(DamageOutline.BrightColor, transform);
        EffectBurst.Play(Center, DamageOutline.BrightColor, 40, 7f, 0.25f, radius: 1f);
        var spawner = FindAnyObjectByType<EnemySpawner>();
        if (spawner != null) spawner.DropPotions(ragePotions);
    }

    // ---- Saldırı seçimi ----

    // Taban sınıf bunu yalnızca saldırıya hazır olduğunda sorar; boss her yerden saldırabilir, burada hangisi olacağını seçer.
    protected override bool CanAttack()
    {
        attack = PickAttack();
        float telegraph = attack == Attack.Leap ? leapTelegraph : attack == Attack.Volley ? volleyTelegraph : chargeTelegraph;
        float recovery = attack == Attack.Leap ? leapRecovery : attack == Attack.Volley ? volleyRecovery : chargeRecovery;
        telegraphTime = telegraph * TimeScale * (Difficulty.IsEasy ? easyTelegraphScale : 1f);
        recoveryTime = recovery * TimeScale;
        hintTimer = 0f;
        return true;
    }

    // Yerden giden saldırılar platformdaki oyuncuya ulaşmaz; o zaman hep sıçrar. Yerdeyken aynı saldırıyı üst üste yapmaz.
    Attack PickAttack()
    {
        bool playerIsHigh = playerNode != null && playerNode.SurfaceY > groundY + 0.5f;
        if (playerIsHigh) return Attack.Leap;
        int next = ((int)attack + Random.Range(1, 3)) % 3;
        return (Attack)next;
    }

    // Hazırlıkta hangi saldırının geleceğini gösterir: ineceği yer, ağzındaki inciler ya da ayaklarındaki toz.
    void ShowHint()
    {
        bool preparing = state == State.Telegraph;
        bool leaping = state == State.Attack && attack == Attack.Leap;
        if (!preparing && !leaping) return;
        hintTimer -= Time.fixedDeltaTime;
        if (hintTimer > 0f) return;
        hintTimer = HintInterval;

        if (attack == Attack.Leap)
        {
            // Hedef, sıçrayana kadar oyuncuyu izler; havadayken değişmez.
            if (!airborne) AimLeap();
            EffectBurst.Play(new Vector3(targetX, groundY + 0.1f, 0f), DamageOutline.BrightColor, 6, 1.5f, 0.2f, -0.4f, 0.7f);
        }
        else if (attack == Attack.Volley)
            EffectBurst.Play(ShotPosition(ToPlayer.x >= 0f ? 1f : -1f), Pearl, 4, 1.2f, 0.18f, 0f, 0.4f);
        else
            EffectBurst.Play(Feet, Dust, 5, 3f, 0.2f, 0.3f, 0.6f);
    }

    protected override void BeginAttack(float direction)
    {
        ResetColor();
        attackDir = direction;
        EnterAttack(MaxAttackTime);
        switch (attack)
        {
            case Attack.Leap:
                leapsLeft = enraged ? 2 : 1;
                Leap();
                break;
            case Attack.Volley:
                shotsLeft = enraged ? rageVolleyShots : volleyShots;
                shotTimer = 0f;
                break;
            case Attack.Charge:
                Play(RunAnimation);
                GameSounds.Play(GameSounds.Library?.sharkDash);
                break;
        }
    }

    protected override void UpdateAttack()
    {
        if (stateTimer <= 0f) { airborne = false; EndAttack(); return; }
        switch (attack)
        {
            case Attack.Leap: UpdateLeap(); break;
            case Attack.Volley: UpdateVolley(); break;
            case Attack.Charge: UpdateCharge(); break;
        }
    }

    protected override void OnTouchPlayer()
    {
        if (state == State.Attack && attack != Attack.Volley) player.TakeDamage(damage, transform.position);
    }

    // ---- Sıçrama ----

    void AimLeap() => targetX = Mathf.Clamp(HasTarget ? playerCol.bounds.center.x : Feet.x, LeftLimit, RightLimit);

    void Leap()
    {
        AimLeap();
        float playerHeight = playerNode != null ? playerNode.SurfaceY - groundY : 0f;
        float height = Mathf.Min(MaxLeapHeight, Mathf.Max(leapHeight, playerHeight + 0.5f));
        float gravity = -Physics2D.gravity.y * rb.gravityScale;
        float jumpSpeed = Mathf.Sqrt(2f * gravity * height);
        leapSpeedX = (targetX - Feet.x) / (2f * jumpSpeed / gravity * LeapTravelPart);
        rb.linearVelocity = new Vector2(leapSpeedX, jumpSpeed);
        Face(leapSpeedX);

        leapsLeft--;
        airborne = true;
        airTime = 0f;
        GameSounds.Play(GameSounds.Library?.jump);
        EffectBurst.Play(Feet, Dust, 20, 4f, 0.2f, 0.6f, 0.8f);
    }

    void UpdateLeap()
    {
        if (!airborne)
        {
            Walk(0f);
            pauseTimer -= Time.fixedDeltaTime;
            if (pauseTimer <= 0f) Leap();
            return;
        }

        airTime += Time.fixedDeltaTime;
        bool overTarget = (targetX - Feet.x) * leapSpeedX <= 0f;
        rb.linearVelocity = new Vector2(overTarget ? 0f : leapSpeedX, rb.linearVelocity.y);
        if (airTime > 0.1f && rb.linearVelocity.y < 0.1f && Feet.y < groundY + 0.1f) Land();
    }

    void Land()
    {
        airborne = false;
        rb.linearVelocity = Vector2.zero;
        GameSounds.Play(GameSounds.Library?.cannonLand);
        CameraFollow.Shake(0.25f, 0.35f);
        EffectBurst.Play(Feet, Dust, 40, 7f, 0.25f, 0.6f, 0.9f);
        Shoot(1f, shockwaveSpeed);
        Shoot(-1f, shockwaveSpeed);

        if (leapsLeft <= 0) { EndAttack(); return; }
        pauseTimer = secondLeapDelay;
    }

    // ---- İnci ----

    void UpdateVolley()
    {
        Walk(0f);
        shotTimer -= Time.fixedDeltaTime;
        if (shotTimer > 0f) return;
        if (shotsLeft <= 0) { EndAttack(); return; }

        // Oyuncu arkasına geçerse döner.
        attackDir = ToPlayer.x >= 0f ? 1f : -1f;
        Face(attackDir);
        Play(ShootAnimation);
        GameSounds.Play(GameSounds.Library?.crabShoot);
        Shoot(attackDir, shotSpeed);
        shotsLeft--;
        shotTimer = shotInterval;
    }

    Vector3 ShotPosition(float direction) =>
        new Vector3(Feet.x + direction * (col.bounds.extents.x + 0.3f), groundY + ShotHeight, 0f);

    void Shoot(float direction, float speed)
    {
        if (projectilePrefab == null)
        {
            Debug.LogWarning("BossCrab: Projectile Prefab atanmamış.", this);
            return;
        }
        var shot = Instantiate(projectilePrefab, ShotPosition(direction), Quaternion.identity);
        shot.transform.localScale *= shotScale;
        shot.radius *= shotScale;
        shot.speed = speed;
        shot.damage = damage;
        shot.Launch(direction);
    }

    // ---- Hücum ----

    void UpdateCharge()
    {
        bool atWall = attackDir > 0f ? Feet.x >= RightLimit : Feet.x <= LeftLimit;
        if (!atWall)
        {
            rb.linearVelocity = new Vector2(attackDir * chargeSpeed, rb.linearVelocity.y);
            return;
        }
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y);
        GameSounds.Play(GameSounds.Library?.cannonLand);
        CameraFollow.Shake(0.3f, 0.35f);
        EffectBurst.Play(Center + new Vector2(attackDir * col.bounds.extents.x, 0f), Dust, 30, 6f, 0.25f, 0.6f, 0.5f);
        EndAttack();
    }

    // ---- Ölüm ----

    protected override void OnDied()
    {
        HitStop.Play(0.15f);
        CameraFollow.Shake(0.4f, 0.8f);
        ScreenGlow.Play(WoodUi.Gold, transform);
        EffectBurst.Play(Center, WoodUi.Gold, 60, 8f, 0.3f, radius: 1f);
        EffectBurst.Play(Center, Color.white, 40, 5f, 0.25f, radius: 1f);
        GameSounds.Play(GameSounds.Library?.cannonLand);
    }
}
