using UnityEngine;

/// <summary>
/// Uzaktan ateş eder. Oyuncu çok yakınsa kaçar. Kovalama sırası kendisindeyse aynı yüksekliğe çıkıp yatay mermi atar;
/// sıra başka bir yengeçteyse en az yengeç bulunan platformlardan rastgele birine gider, oradan oyuncunun yönüne
/// ateş eder ve sonra yeni bir platform seçer.
/// Köşeye sıkışırsa başka platforma kaçar ya da olduğu yerden ateş eder.
/// </summary>
public class CrabEnemy : EnemyBase
{
    [Header("Mesafe")]
    [Tooltip("Oyuncu yatayda bundan yakınsa kaçmaya başlar")]
    public float tooCloseDistance = 3.5f;
    [Tooltip("Kaçarken bu mesafeye ulaşınca durur")]
    public float safeDistance = 6f;

    [Header("Ateş")]
    public EnemyProjectile projectilePrefab;
    [Tooltip("Merminin çıkış noktası (sağa bakarken)")]
    public Vector2 shootOffset = new Vector2(0.6f, 0f);
    [Tooltip("Ateş pozunda kalma süresi")]
    public float shootPoseTime = 0.25f;

    // Bir platforma gitmeye karar verince varana kadar (en fazla bu süre) fikrini değiştirmez.
    const float MaxTravelTime = 4f;
    const float EscapeInterval = 1.5f;
    const float EdgeMargin = 0.6f;

    PlatformNode goal;
    bool goalIsElevation;
    float goalTimer;
    float escapeTimer;
    bool fleeing;

    static readonly int IdleAnimation = Animator.StringToHash("CrabIdle");
    static readonly int RunAnimation = Animator.StringToHash("CrabRun");

    protected override string AnimationPrefix => "Crab";
    protected override string AttackAnimation => "CrabShoot";

    protected override void FixedUpdate()
    {
        goalTimer -= Time.fixedDeltaTime;
        escapeTimer -= Time.fixedDeltaTime;
        base.FixedUpdate();
    }

    protected override void Move()
    {
        if (grounded) Decide(); // Havadayken zıplama hızı korunur.
        if (state != State.Move) return;

        int animation = !grounded || Mathf.Abs(rb.linearVelocity.x) > 0.2f ? RunAnimation : IdleAnimation;
        if (animation != currentAnimation) Play(animation);
    }

    void Decide()
    {
        if (!HasTarget) { goal = null; Walk(0f); return; }

        var myNode = PlatformNode.StandingOn(Feet);
        float toPlayer = ToPlayer.x;
        float distance = Mathf.Abs(toPlayer);
        float away = toPlayer > 0f ? -1f : 1f;
        if (IsChaser) roamGoal = null;

        if (ContinueToGoal(myNode, away)) return;

        fleeing = distance < (fleeing ? safeDistance : tooCloseDistance);
        if (fleeing)
        {
            if (HasRoom(myNode, away)) { Walk(away); return; }
            if (TryStartAttack()) return;
            if (TryEscape(myNode, away)) return;
        }
        else
        {
            if (!IsChaser && TryRoam(myNode, away)) return;
            if (IsChaser && !SameElevation(myNode) && TryMatchElevation(myNode, away)) return;
            if (TryStartAttack()) return;
        }

        Walk(0f);
        Face(toPlayer);
    }

    protected override bool CanAttack()
    {
        var myNode = PlatformNode.StandingOn(Feet);
        if (IsChaser && !SameElevation(myNode)) return false;
        float toPlayer = ToPlayer.x;
        // Yakındayken yalnızca kaçacak yeri kalmadıysa ateş eder.
        return Mathf.Abs(toPlayer) >= tooCloseDistance || !HasRoom(myNode, toPlayer > 0f ? -1f : 1f);
    }

    protected override void BeginAttack(float direction)
    {
        ResetColor();
        roamGoal = null; // Bu atıştan sonra yeni bir platform seçilir.
        EnterAttack(shootPoseTime);
        if (projectilePrefab == null)
        {
            Debug.LogWarning("CrabEnemy: Projectile Prefab atanmamış.", this);
            return;
        }
        Vector2 position = (Vector2)transform.position + new Vector2(shootOffset.x * direction, shootOffset.y);
        Instantiate(projectilePrefab, position, Quaternion.identity).Launch(direction);
        GameSounds.Play(GameSounds.Library?.crabShoot);
    }

    protected override void UpdateAttack()
    {
        if (grounded) Walk(0f);
        if (stateTimer <= 0f) EndAttack();
    }

    bool SameElevation(PlatformNode myNode)
    {
        if (myNode == null || playerNode == null) return Mathf.Abs(ToPlayer.y) < 0.8f;
        return SameHeight(myNode, playerNode);
    }

    static bool SameHeight(PlatformNode a, PlatformNode b) => Mathf.Abs(a.SurfaceY - b.SurfaceY) < 0.1f;

    bool HasRoom(PlatformNode myNode, float dir)
    {
        if (myNode == null) return !Physics2D.Raycast(Center, Vector2.right * dir, 1f, groundMask);
        float edge = dir > 0f ? myNode.Right : myNode.Left;
        return (edge - Feet.x) * dir > EdgeMargin;
    }

    bool ContinueToGoal(PlatformNode myNode, float away)
    {
        if (goal == null) return false;
        bool playerMoved = goalIsElevation && playerNode != null && !SameHeight(goal, playerNode);
        var next = myNode != null && myNode != goal && goalTimer > 0f && !playerMoved ? myNode.NextTowards(goal) : null;
        if (next == null) { goal = null; return false; }
        TravelTo(myNode, next, away);
        return true;
    }

    // Oyuncuyla aynı yükseklikteki platformlardan oyuncuya en uzak olanına git.
    bool TryMatchElevation(PlatformNode myNode, float away)
    {
        if (myNode == null || playerNode == null) return false;
        PlatformNode best = null;
        foreach (var node in PlatformNode.Nodes)
        {
            if (!SameHeight(node, playerNode) || myNode.NextTowards(node) == null) continue;
            if (best == null || PlayerDistance(node) > PlayerDistance(best)) best = node;
        }
        return SetGoal(best, true) && ContinueToGoal(myNode, away);
    }

    // Gezeceği platforma doğru yoldaysa true; vardıysa ateş edebilmesi için false döner.
    bool TryRoam(PlatformNode myNode, float away)
    {
        if (myNode == null) return false;
        if (roamGoal == null || roamGoal == playerNode) PickRoamGoal();
        return roamGoal != null && myNode != roamGoal && SetGoal(roamGoal, false) && ContinueToGoal(myNode, away);
    }

    // Oyuncunun yanından geçmeden ulaşılabilen komşu platforma kaç.
    bool TryEscape(PlatformNode myNode, float away)
    {
        if (myNode == null || escapeTimer > 0f) return false;
        PlatformNode best = null;
        foreach (var node in myNode.links)
        {
            if (node == playerNode) continue;
            if ((LandingX(node) - playerCol.bounds.center.x) * away <= 0f) continue;
            if (best == null || PlayerDistance(node) > PlayerDistance(best)) best = node;
        }
        if (!SetGoal(best, false)) return false;
        escapeTimer = EscapeInterval;
        return ContinueToGoal(myNode, away);
    }

    bool SetGoal(PlatformNode node, bool isElevation)
    {
        goal = node;
        goalIsElevation = isElevation;
        goalTimer = MaxTravelTime;
        return node != null;
    }

    float PlayerDistance(PlatformNode node) =>
        Mathf.Abs(node.transform.position.x - playerCol.bounds.center.x);

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position, tooCloseDistance);
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, safeDistance);
    }
}
