using UnityEngine;

// Haritanın altına geniş bir BoxCollider2D (IsTrigger) koy; oyuncu düşerse yeniden doğar.
[RequireComponent(typeof(Collider2D))]
public class KillZone : MonoBehaviour
{
    void Reset() => GetComponent<Collider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        var health = other.GetComponentInParent<PlayerHealth>();
        if (health != null) health.Respawn();
    }
}
