using System.Collections;
using UnityEngine;

// Oyuncunun canı. Hasar alınca kısa yanıp sönme, can bitince başlangıç noktasında yeniden doğar.
public class PlayerHealth : MonoBehaviour
{
    public int maxHealth = 3;
    public float invincibleTime = 1f;
    public float knockbackForce = 6f;
    public Transform respawnPoint;         // Boş bırakılırsa başlangıç konumu kullanılır

    public int CurrentHealth { get; private set; }

    Rigidbody2D rb;
    SpriteRenderer sr;
    Animator animator;
    PlayerController controller;
    Vector3 startPos;
    bool invincible;

    static readonly int HitHash = Animator.StringToHash("Hit");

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
        if (invincible) return;
        CurrentHealth -= amount;
        Debug.Log($"Oyuncu hasar aldı, can: {CurrentHealth}");

        if (animator != null && HasParam(animator, HitHash)) animator.SetTrigger(HitHash);

        Vector2 dir = ((Vector2)transform.position - fromPosition).normalized;
        rb.linearVelocity = new Vector2(Mathf.Sign(dir.x) * knockbackForce, knockbackForce * 0.75f);

        if (CurrentHealth <= 0) Respawn();
        else StartCoroutine(Invincibility());
    }

    public void Respawn()
    {
        transform.position = respawnPoint != null ? respawnPoint.position : startPos;
        rb.linearVelocity = Vector2.zero;
        CurrentHealth = maxHealth;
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
