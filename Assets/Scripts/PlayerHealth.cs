using System;
using System.Collections;
using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 3;
    public float invincibleTime = 1f;
    public float knockbackForce = 6f;
    public float deathDelay = 1.5f;
    public Transform respawnPoint;
    [Tooltip("Can bu orana düşünce \"az\" sayılır (can çubuğu uyarır, düşmanlar iksir düşürebilir)")]
    [Range(0f, 1f)] public float lowHealthRatio = 0.4f;

    [Tooltip("Kapalıysa ölünce yeniden doğmaz (WaveManager oyun sonu ekranını gösterir)")]
    public bool respawnAfterDeath = true;

    public event Action Damaged;
    public event Action Died;

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }
    public bool IsLowHealth => !IsDead && CurrentHealth < maxHealth && CurrentHealth <= Mathf.CeilToInt(maxHealth * lowHealthRatio);

    Rigidbody2D rb;
    SpriteRenderer sr;
    Animator animator;
    PlayerController controller;
    Vector3 startPos;
    PlayerShield shield;
    bool invincible;

    static readonly int HitHash = Animator.StringToHash("Hit");
    static readonly int DieHash = Animator.StringToHash("Die");

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponentInChildren<SpriteRenderer>();
        animator = GetComponentInChildren<Animator>();
        controller = GetComponent<PlayerController>();
        startPos = transform.position;

        // Koşunun ilk sahnesi Player'ın kendi değerini kullanır; sonraki sahneler taşınan değerleri alır.
        var run = RunState.Instance;
        if (run.HasHealth)
        {
            maxHealth = run.MaxHealth;
            CurrentHealth = Mathf.Clamp(run.CurrentHealth, 1, maxHealth);
        }
        else
        {
            CurrentHealth = maxHealth;
            run.InitHealth(maxHealth, CurrentHealth);
        }
        if (run.HasShield) shield = gameObject.AddComponent<PlayerShield>();
        gameObject.AddComponent<LowHealthTint>();
    }

    /// <summary>Sandıktan çıkan kalkanı verir; zaten varsa bir şey yapmaz.</summary>
    public void GainShield()
    {
        if (shield != null) return;
        RunState.Instance.GainShield();
        shield = gameObject.AddComponent<PlayerShield>();
        GameSounds.Play(GameSounds.Library?.shieldGain);
        ScreenGlow.Play(ScreenGlow.Shield, transform);
    }

    /// <summary>Oyuncu hasar aldıysa true döner; dokunulmazsa ya da kalkan engellediyse false.</summary>
    public bool TakeDamage(int amount, Vector2 fromPosition)
    {
        if (invincible || IsDead) return false;
        if (shield != null && shield.TryBlock())
        {
            // Aynı düşman hemen ardından vurmasın; oyuncu savrulmaz ve kontrolü kaybetmez.
            StartCoroutine(Invincibility(stun: false));
            return false;
        }
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        Debug.Log($"Oyuncu hasar aldı, can: {CurrentHealth}");
        GameSounds.Play(GameSounds.Library?.hurt);
        Damaged?.Invoke();

        if (CurrentHealth <= 0)
        {
            StartCoroutine(DieRoutine());
            return true;
        }

        if (animator != null && HasParam(animator, HitHash)) animator.SetTrigger(HitHash);
        Vector2 dir = ((Vector2)transform.position - fromPosition).normalized;
        rb.linearVelocity = new Vector2(Mathf.Sign(dir.x) * knockbackForce, knockbackForce * 0.75f);
        StartCoroutine(Invincibility());
        return true;
    }

    /// <summary>Can zaten tamsa ya da oyuncu ölüyse false döner.</summary>
    public bool Heal(int amount)
    {
        if (IsDead || CurrentHealth >= maxHealth) return false;
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        return true;
    }

    IEnumerator DieRoutine()
    {
        IsDead = true;
        GameSounds.Play(GameSounds.Library?.playerDeath);
        invincible = true;
        if (controller != null) controller.SetControls(false);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y > 0 ? 0f : rb.linearVelocity.y);
        if (sr != null) sr.enabled = true;
        if (animator != null && HasParam(animator, DieHash)) animator.SetTrigger(DieHash);

        Died?.Invoke();
        if (!respawnAfterDeath) yield break;
        yield return new WaitForSeconds(deathDelay);
        Respawn();
    }

    public void Respawn()
    {
        StopAllCoroutines();
        transform.position = respawnPoint != null ? respawnPoint.position : startPos;
        rb.linearVelocity = Vector2.zero;
        CurrentHealth = maxHealth;
        IsDead = false;
        if (sr != null) sr.enabled = true;
        if (controller != null) controller.SetControls(true);

        if (animator != null) { animator.Rebind(); animator.Update(0f); }

        StartCoroutine(Invincibility());
    }

    IEnumerator Invincibility(bool stun = true)
    {
        invincible = true;
        if (stun && controller != null) controller.SetControls(false);
        yield return new WaitForSeconds(0.2f);
        if (stun && controller != null) controller.SetControls(true);

        float t = 0;
        while (t < invincibleTime)
        {
            if (sr != null) sr.enabled = !sr.enabled;
            yield return new WaitForSeconds(0.1f);
            t += 0.1f;
        }
        if (sr != null) sr.enabled = true;
        invincible = false;
    }

    static bool HasParam(Animator a, int hash)
    {
        foreach (var p in a.parameters) if (p.nameHash == hash) return true;
        return false;
    }
}
