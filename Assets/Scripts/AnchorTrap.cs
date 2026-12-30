using UnityEngine;

/// <summary>
/// Bir merkez etrafında dönen çapa. Yalnızca kırmızı çerçeveli çapa hasar verir, zincir vermez.
/// Belirdiğinde kısa süre yarı saydam ve zararsızdır; dalga sistemi prefab'ı oluşturarak kullanabilir.
/// </summary>
public class AnchorTrap : MonoBehaviour
{
    [Header("Dönüş")]
    [Tooltip("Saniyedeki derece. Eksi değer ters yöne döndürür.")]
    public float spinSpeed = 120f;
    [Tooltip("Belirdikten sonra zararsız olduğu süre")]
    public float warmupTime = 1.5f;

    [Header("Hasar")]
    public int damage = 1;
    [Tooltip("Çapanın merkezinden hasar alanının yarıçapı")]
    public float hitRadius = 0.28f;

    [Header("Parçalar")]
    public Transform arm;
    public Transform hub;
    public SpriteRenderer anchor;

    PlayerHealth player;
    Collider2D playerCol;
    SpriteRenderer[] parts;
    DamageOutline outline;
    ParticleSystem trail;
    float age;

    void Awake()
    {
        parts = GetComponentsInChildren<SpriteRenderer>();
        outline = DamageOutline.Add(anchor);
        trail = EffectBurst.CreateTrail(anchor.transform, new Color(1f, 0.4f, 0.2f), 25f, 1f, 0.12f, 0.2f, 0.2f);
    }

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) playerCol = player.GetComponent<Collider2D>();
        EffectBurst.Play(transform.position, Color.white, 16, 3f, gravity: 0f);
    }

    void Update()
    {
        age += Time.deltaTime;
        bool active = age >= warmupTime;
        float warmup = warmupTime > 0f ? Mathf.Clamp01(age / warmupTime) : 1f;

        float angle = spinSpeed * Mathf.Lerp(0.2f, 1f, warmup) * Time.deltaTime;
        arm.Rotate(0f, 0f, angle);
        hub.Rotate(0f, 0f, angle);

        // Tam görünür ve çerçevesi kesintisizse tehlikelidir.
        foreach (var part in parts) part.color = new Color(1f, 1f, 1f, active ? 1f : 0.45f);
        outline.Alpha = active ? 1f : Mathf.Repeat(age, 0.3f) < 0.15f ? 0.6f : 0f;
        if (active && trail != null && !trail.isPlaying) trail.Play();

        if (active) HitPlayer();
    }

    void HitPlayer()
    {
        if (playerCol == null || player.IsDead) return;
        Vector2 center = anchor.transform.position;
        Vector2 closest = playerCol.ClosestPoint(center);
        if (Vector2.Distance(center, closest) > hitRadius) return;
        if (player.TakeDamage(damage, center)) EffectBurst.Play(closest, DamageOutline.BrightColor, 12, 4f);
    }

    void OnDrawGizmos()
    {
        if (anchor == null) return;
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(anchor.transform.position, hitRadius);
        Gizmos.DrawWireSphere(transform.position, Vector2.Distance(transform.position, anchor.transform.position) + hitRadius);
    }
}
