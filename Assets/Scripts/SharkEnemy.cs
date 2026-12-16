using UnityEngine;

// Köpekbalığı (Treasure Hunters > Fierce Tooth): iki nokta arasında yerde ileri geri koşar.
// Oyuncu yaklaşınca hızlanır (saldırı).
// Oyuncuya yandan değerse hasar verir; oyuncu üstten basarsa köpekbalığı ölür.
// Gerekli: Collider2D (IsTrigger işaretli) + SpriteRenderer + Animator (opsiyonel).
// Rigidbody2D eklersen Body Type = Kinematic yap.
public class SharkEnemy : MonoBehaviour
{
    [Header("Devriye")]
    public Transform pointA;               // Boş bırakılırsa başlangıçtan patrolDistance kadar sola/sağa gider
    public Transform pointB;
    public float patrolDistance = 4f;
    public float speed = 1.5f;
    [Tooltip("Oyuncu bu mesafeye girince hızlanır (0 = kapalı)")]
    public float chaseRange = 3f;
    public float chaseSpeed = 3f;
    [Tooltip("Sprite varsayılan olarak sağa bakıyorsa işaretle")]
    public bool spriteFacesRight = false;   // Fierce Tooth sprite'ı sola bakıyor

    [Header("Salınım efekti")]
    public float bobAmplitude = 0f;        // Yukarı-aşağı salınım (yerde yürüdüğü için 0)
    public float bobFrequency = 2f;

    [Header("Hasar")]
    public int damage = 1;
    public bool canBeStomped = true;
    public float stompBounce = 10f;

    Vector2 a, b, target;
    float baseY;
    SpriteRenderer sr;
    Animator animator;
    bool dead;

    Transform player;

    static readonly int DieHash = Animator.StringToHash("Die");
    static readonly int AttackHash = Animator.StringToHash("Attack");

    void Start()
    {
        sr = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
        Vector2 p = transform.position;
        a = pointA != null ? (Vector2)pointA.position : p + Vector2.left * patrolDistance;
        b = pointB != null ? (Vector2)pointB.position : p + Vector2.right * patrolDistance;
        target = b;
        baseY = p.y;
        var pc = FindFirstObjectByType<PlayerController>();
        if (pc != null) player = pc.transform;
    }

    void Update()
    {
        if (dead) return;

        Vector2 pos = transform.position;
        pos.y = baseY;
        float currentSpeed = speed;
        if (player != null && chaseRange > 0f &&
            Mathf.Abs(player.position.x - pos.x) < chaseRange &&
            Mathf.Abs(player.position.y - pos.y) < 1.5f &&
            player.position.x > Mathf.Min(a.x, b.x) && player.position.x < Mathf.Max(a.x, b.x))
        {
            target = player.position.x > pos.x ? (a.x > b.x ? a : b) : (a.x < b.x ? a : b);
            currentSpeed = chaseSpeed;
        }
        Vector2 next = Vector2.MoveTowards(pos, new Vector2(target.x, baseY), currentSpeed * Time.deltaTime);
        next.y = baseY + Mathf.Sin(Time.time * bobFrequency) * bobAmplitude;
        transform.position = next;

        if (Mathf.Abs(next.x - target.x) < 0.05f)
            target = target == a ? b : a;

        if (sr != null)
        {
            bool movingRight = target.x > next.x;
            sr.flipX = spriteFacesRight ? !movingRight : movingRight;
        }
    }

    void OnTriggerEnter2D(Collider2D other) => HandleHit(other);
    void OnCollisionEnter2D(Collision2D col) => HandleHit(col.collider);

    void HandleHit(Collider2D other)
    {
        if (dead) return;
        var health = other.GetComponentInParent<PlayerHealth>();
        if (health == null) return;

        var playerRb = other.attachedRigidbody;
        bool fromAbove = playerRb != null &&
                         playerRb.linearVelocity.y < 0f &&
                         other.bounds.min.y > GetComponent<Collider2D>().bounds.center.y;

        if (canBeStomped && fromAbove)
        {
            var pc = other.GetComponentInParent<PlayerController>();
            if (pc != null) pc.Bounce(stompBounce);
            Die();
        }
        else
        {
            if (animator != null && HasParam(animator, AttackHash)) animator.SetTrigger(AttackHash);
            health.TakeDamage(damage, transform.position);
        }
    }

    void Die()
    {
        dead = true;
        foreach (var c in GetComponentsInChildren<Collider2D>()) c.enabled = false;
        if (animator != null && HasParam(animator, DieHash))
        {
            animator.SetTrigger(DieHash);
            Destroy(gameObject, 0.6f);
        }
        else Destroy(gameObject);
    }

    static bool HasParam(Animator an, int hash)
    {
        foreach (var p in an.parameters) if (p.nameHash == hash) return true;
        return false;
    }

    void OnDrawGizmosSelected()
    {
        Vector3 p = transform.position;
        Vector3 l = pointA != null ? pointA.position : p + Vector3.left * patrolDistance;
        Vector3 r = pointB != null ? pointB.position : p + Vector3.right * patrolDistance;
        Gizmos.color = Color.red;
        Gizmos.DrawLine(l, r);
        Gizmos.DrawWireSphere(l, 0.2f);
        Gizmos.DrawWireSphere(r, 0.2f);
    }
}
