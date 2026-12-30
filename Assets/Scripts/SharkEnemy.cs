using UnityEngine;

/// <summary>
/// Kovalama sırası kendisindeyse oyuncuyu kovalar, yaklaşınca hazırlanıp üzerine hücum eder.
/// Sıra başka bir köpekbalığındaysa, oyuncunun olmadığı ve en az köpekbalığı bulunan platformda devriye gezer. Yalnızca hücum ederken hasar verir.
/// </summary>
public class SharkEnemy : EnemyBase
{
    [Header("Hücum")]
    [Tooltip("Hücum sırasında çarpınca verdiği hasar")]
    public int damage = 1;
    [Tooltip("Aynı platformdaki oyuncu bu mesafeye girince hücuma hazırlanır")]
    public float chargeRange = 4f;
    public float chargeSpeed = 9f;
    public float chargeDuration = 0.6f;

    [Header("Devriye (oyuncuyu başka bir köpekbalığı kovalarken)")]
    [Tooltip("Devriye hızının normal hıza oranı")]
    [Range(0.1f, 1f)] public float roamSpeed = 0.6f;
    [Tooltip("Oyuncu bu kadar yakınına gelirse devriyedeyken de hücum eder")]
    public float roamChargeRange = 2.5f;
    [Tooltip("Başka bir platforma geçmeden önceki en kısa ve en uzun süre")]
    public Vector2 roamTime = new Vector2(4f, 7f);

    const float EdgeMargin = 0.6f;

    float chargeDir;
    float roamTimer;
    float roamDir = 1f;
    DamageOutline outline;
    ParticleSystem dashTrail;
    bool dashing;

    protected override string AnimationPrefix => "Shark";
    protected override string AttackAnimation => "SharkDash";

    protected override void Awake()
    {
        base.Awake();
        if (Sprite != null)
        {
            outline = DamageOutline.Add(Sprite);
            outline.Visible = false;
        }
        dashTrail = EffectBurst.CreateTrail(transform, new Color(1f, 0.2f, 0.15f), 70f, 1.5f, 0.16f, -0.1f, 0.3f);
    }

    // Çerçeve ve iz yalnızca hasar verebildiği sürede, yani hücum ederken görünür.
    void Update()
    {
        bool nowDashing = state == State.Attack && !IsDead;
        if (nowDashing == dashing) return;
        dashing = nowDashing;
        if (outline != null) outline.Visible = dashing;
        if (dashTrail == null) return;
        if (dashing) dashTrail.Play();
        else dashTrail.Stop(true, ParticleSystemStopBehavior.StopEmitting);
    }

    protected override void Move()
    {
        if (!grounded) return; // Havadayken zıplama hızı korunur.
        if (!HasTarget) { Walk(0f); return; }

        var myNode = PlatformNode.StandingOn(Feet);
        if (IsChaser) { roamGoal = null; Chase(myNode); }
        else Roam(myNode);
    }

    void Chase(PlatformNode myNode)
    {
        if (myNode != null && playerNode != null && myNode != playerNode)
        {
            var next = myNode.NextTowards(playerNode);
            if (next != null)
            {
                // Aşağı inerken oyuncuya yakın kenarı seç.
                float side = playerCol.bounds.center.x > myNode.transform.position.x ? 1f : -1f;
                TravelTo(myNode, next, side);
                return;
            }
        }

        if (TryStartAttack()) return;
        float toPlayer = ToPlayer.x;
        Walk(Mathf.Abs(toPlayer) > 0.2f ? Mathf.Sign(toPlayer) : 0f);
    }

    // ---- Devriye ----

    void Roam(PlatformNode myNode)
    {
        if (TryStartAttack()) return;

        roamTimer -= Time.fixedDeltaTime;
        if (roamGoal == null || roamGoal == playerNode || roamTimer <= 0f)
        {
            roamTimer = Random.Range(roamTime.x, roamTime.y);
            PickRoamGoal();
        }

        if (myNode != null && roamGoal != null && myNode != roamGoal)
        {
            var next = myNode.NextTowards(roamGoal);
            if (next != null)
            {
                float side = roamGoal.transform.position.x >= myNode.transform.position.x ? 1f : -1f;
                TravelTo(myNode, next, side);
                return;
            }
        }

        // Platformun kenarına gelince geri dön.
        if (myNode != null)
        {
            if (Feet.x > myNode.Right - EdgeMargin) roamDir = -1f;
            else if (Feet.x < myNode.Left + EdgeMargin) roamDir = 1f;
        }
        Walk(roamDir * roamSpeed);
    }

    // ---- Hücum ----

    protected override bool CanAttack()
    {
        // Devriyedeyken yalnızca dibine gelen oyuncuya, o da kovalayan saldırmıyorsa hücum eder.
        if (!IsChaser && ChaserIsAttacking) return false;
        float range = IsChaser ? chargeRange : roamChargeRange;
        return Mathf.Abs(ToPlayer.x) < range && Mathf.Abs(ToPlayer.y) < 0.8f;
    }

    protected override void BeginAttack(float direction)
    {
        ResetColor(); // Kızarıklık yalnızca hazırlık uyarısıdır.
        chargeDir = direction;
        EnterAttack(chargeDuration);
        GameSounds.Play(GameSounds.Library?.sharkDash);
        rb.linearVelocity = new Vector2(chargeDir * chargeSpeed, rb.linearVelocity.y);
    }

    protected override void UpdateAttack()
    {
        bool hitWall = rb.linearVelocity.x * chargeDir < chargeSpeed * 0.1f;
        if (stateTimer <= 0f || hitWall) { EndAttack(); return; }
        rb.linearVelocity = new Vector2(chargeDir * chargeSpeed, rb.linearVelocity.y);
    }

    protected override void OnTouchPlayer()
    {
        if (state == State.Attack) player.TakeDamage(damage, transform.position);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawLine(transform.position + Vector3.left * chargeRange, transform.position + Vector3.right * chargeRange);
    }
}
