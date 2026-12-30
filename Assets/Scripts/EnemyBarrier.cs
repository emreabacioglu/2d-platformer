using UnityEngine;

/// <summary>
/// Sadece düşmanları durduran görünmez duvar (örneğin çıkış kapısının arkasındaki duvar açıklığı).
/// Oyuncunun collider'larıyla çarpışmayı kapatır; oyuncu içinden geçer.
/// Düşmanlar Door collider'larını yok saydığı için bu bir Door değildir.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class EnemyBarrier : MonoBehaviour
{
    void Start()
    {
        var player = FindAnyObjectByType<PlayerHealth>();
        if (player == null) return;
        var wall = GetComponent<BoxCollider2D>();
        foreach (var playerCollider in player.GetComponentsInChildren<Collider2D>())
            Physics2D.IgnoreCollision(wall, playerCollider);
    }
}
