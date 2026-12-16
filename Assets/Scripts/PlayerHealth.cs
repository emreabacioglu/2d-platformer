using System.Collections;
using UnityEngine;

// Oyuncunun canı. Hasar alınca geri itilme + yanıp sönme.
// Can bitince: kontroller kapanır, "Die" animasyonu oynar, deathDelay saniye sonra başta yeniden doğar.
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 3;
    public float invincibleTime = 1f;
    public float knockbackForce = 6f;
    public float deathDelay = 1.5f;        // Ölüm animasyonu ne kadar görünsün
    public Transform respawnPoint;         // Boş bırakılırsa başlangıç konumu kullanılır

    public int CurrentHealth { get; private set; }
    public bool IsDead { get; private set; }

    Rigidbody2D rb;
    SpriteRenderer sr;
    Animator animator;
    PlayerController controller;
    Vector3 startPos;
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
        CurrentHealth = maxHealth;
    }

    public void TakeDamage(int amount, Vector2 fromPosition)
    {
        if (invincible || IsDead) return;
        CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
        Debug.Log($"Oyuncu hasar aldı, can: {CurrentHealth}");

        if (CurrentHealth <= 0)
        {
            StartCoroutine(DieRoutine());
            return;
        }

        if (animator != null && HasParam(animator, HitHash)) animator.SetTrigger(HitHash);
        Vector2 dir = ((Vector2)transform.position - fromPosition).normalized;
        rb.linearVelocity = new Vector2(Mathf.Sign(dir.x) * knockbackForce, knockbackForce * 0.75f);
        StartCoroutine(Invincibility());
    }

    IEnumerator DieRoutine()
    {
        IsDead = true;
        invincible = true;
        if (controller != null) controller.SetControls(false);
        rb.linearVelocity = new Vector2(0f, rb.linearVelocity.y > 0 ? 0f : rb.linearVelocity.y);
        if (sr != null) sr.enabled = true;
        if (animator != null && HasParam(animator, DieHash)) animator.SetTrigger(DieHash);

        yield return new WaitForSeconds(deathDelay);
        Respawn();
    }

    // KillZone da bunu çağırır (düşünce direkt başa dön)
    public void Respawn()
    {
        StopAllCoroutines();
        transform.position = respawnPoint != null ? respawnPoint.position : startPos;
        rb.linearVelocity = Vector2.zero;
        CurrentHealth = maxHealth;
        IsDead = false;
        if (sr != null) sr.enabled = true;
        if (controller != null) controller.SetControls(true);

        // Animator'ı baştan başlat: varsayılan duruma (Idle) döner, geçiş çizmeye gerek yok
        if (animator != null) { animator.Rebind(); animator.Update(0f); }

        StartCoroutine(Invincibility());
    }

    IEnumerator Invincibility()
    {
        invincible = true;
        if (controller != null) controller.SetControls(false);
        yield return new WaitForSeconds(0.2f);
        if (controller != null) controller.SetControls(true);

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
