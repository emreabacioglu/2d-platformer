using System;
using UnityEngine;

/// <summary>Can iksiri: düştüğü yerde süzülür, canı eksik olan oyuncu dokununca iyileştirir.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class HealthPickup : MonoBehaviour
{
    [Min(1)] public int healAmount = 1;
    public float lifetime = 12f;
    [Tooltip("Kaybolmadan önce yanıp sönme süresi")]
    public float blinkTime = 3f;
    public Vector2 pickupSize = new Vector2(0.6f, 0.7f);
    public Color effectColor = new Color(1f, 0.4f, 0.45f);

    [Header("Animasyon")]
    public Sprite[] idleSprites;
    public Sprite[] collectSprites;
    public float frameTime = 0.1f;

    public static event Action<HealthPickup> Appeared;
    public static event Action<HealthPickup> Collected;

    const float Gravity = 20f;
    const float HoverHeight = 0.4f;

    SpriteRenderer sr;
    PlayerHealth player;
    Collider2D playerCol;
    int groundMask;
    float age;
    float fallSpeed = -6f; // Eksi: önce yukarı fırlar.
    float restY;
    float sparkleTimer;
    float collectTime;
    bool resting;
    bool collected;

    void Start()
    {
        sr = GetComponent<SpriteRenderer>();
        groundMask = LayerMask.GetMask("Ground");
        player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) playerCol = player.GetComponent<Collider2D>();
        EffectBurst.Play(transform.position, effectColor, 12, 3f);
        Appeared?.Invoke(this);
    }

    void Update()
    {
        if (collected) { PlayCollect(); return; }

        age += Time.deltaTime;
        if (age >= lifetime) { Destroy(gameObject); return; }

        if (resting) Hover();
        else Fall();

        if (idleSprites.Length > 0) sr.sprite = idleSprites[(int)(age / frameTime) % idleSprites.Length];
        sr.enabled = lifetime - age > blinkTime || Mathf.Repeat(age, 0.2f) < 0.12f;

        // Fırlarken hemen toplanmasın ki oyuncu iksiri görebilsin.
        if (age > 0.3f && playerCol != null &&
            playerCol.bounds.Intersects(new Bounds(transform.position, pickupSize)) && player.Heal(healAmount))
            Collect();
    }

    void Fall()
    {
        fallSpeed += Gravity * Time.deltaTime;
        float step = fallSpeed * Time.deltaTime;
        if (step > 0f)
        {
            var hit = Physics2D.Raycast(transform.position, Vector2.down, step + HoverHeight, groundMask);
            if (hit.collider != null)
            {
                resting = true;
                restY = hit.point.y + HoverHeight;
                return;
            }
        }
        transform.position += Vector3.down * step;
    }

    void Hover()
    {
        var p = transform.position;
        float target = restY + Mathf.Sin(age * 4f) * 0.06f;
        p.y = Mathf.MoveTowards(p.y, target, 2f * Time.deltaTime);
        transform.position = p;

        sparkleTimer -= Time.deltaTime;
        if (sparkleTimer > 0f) return;
        sparkleTimer = 0.4f;
        EffectBurst.Play(p, effectColor, 2, 0.6f, 0.08f, -0.2f, 0.25f);
    }

    void Collect()
    {
        collected = true;
        sr.enabled = true;
        sr.sortingOrder = 3;
        EffectBurst.Play(player.transform.position, effectColor, 18, 2.5f, gravity: -0.5f);
        ScreenGlow.Play(ScreenGlow.Heal, player.transform);
        GameSounds.Play(GameSounds.Library?.heal);
        Collected?.Invoke(this);
    }

    // Oyuncunun üzerinde yükselen ışık sütunları.
    void PlayCollect()
    {
        int frame = (int)(collectTime / frameTime);
        if (frame >= collectSprites.Length) { Destroy(gameObject); return; }
        sr.sprite = collectSprites[frame];
        sr.color = effectColor;
        transform.position = player.transform.position + Vector3.up * 0.25f;
        collectTime += Time.deltaTime;
    }
}
