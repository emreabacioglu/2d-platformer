using UnityEngine;

/// <summary>Yatay giden mermi. Oyuncuya ya da duvara çarpınca kırılır; tek yönlü platformların önünden geçer.</summary>
public class EnemyProjectile : MonoBehaviour
{
    public float speed = 7f;
    public int damage = 1;
    public float radius = 0.12f;
    public float lifetime = 5f;
    [Tooltip("Kırılırken sırayla gösterilen kareler")]
    public Sprite[] breakSprites;
    public float breakFrameTime = 0.08f;

    SpriteRenderer sr;
    DamageOutline outline;
    float direction = 1f;
    float breakTimer;
    bool broken;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        outline = DamageOutline.Add(sr);
    }

    public void Launch(float dir) => direction = Mathf.Sign(dir);

    void Update()
    {
        if (broken) { PlayBreak(); return; }

        lifetime -= Time.deltaTime;
        if (lifetime <= 0f) { Destroy(gameObject); return; }

        float step = speed * Time.deltaTime;
        foreach (var hit in Physics2D.CircleCastAll(transform.position, radius, Vector2.right * direction, step))
        {
            var health = hit.collider.GetComponentInParent<PlayerHealth>();
            if (health != null)
            {
                if (health.IsDead) continue;
                health.TakeDamage(damage, transform.position);
            }
            else if (hit.collider.gameObject.layer != LayerMask.NameToLayer("Ground") ||
                     hit.collider.GetComponent<PlatformNode>() != null) continue;

            transform.position += Vector3.right * (direction * hit.distance);
            broken = true;
            GameSounds.Play(GameSounds.Library?.projectileBreak);
            outline.Visible = false; // Kırılma kareleri zararsızdır.
            return;
        }
        transform.position += Vector3.right * (direction * step);
    }

    void PlayBreak()
    {
        int frame = Mathf.FloorToInt(breakTimer / breakFrameTime);
        if (breakSprites == null || frame >= breakSprites.Length) { Destroy(gameObject); return; }
        sr.sprite = breakSprites[frame];
        breakTimer += Time.deltaTime;
    }
}
