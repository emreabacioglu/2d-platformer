using System;
using UnityEngine;

/// <summary>
/// Odanın biraz içindeki tetikleyici. Oyuncu ilk kez geçince giriş kapısını kapatır ve
/// <see cref="Entered"/> olayını çağırır; WaveManager dalgaları bununla başlatır.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class RoomEntrance : MonoBehaviour
{
    [Tooltip("Oyuncu geçince kapanacak giriş kapısı")]
    public Door door;

    /// <summary>Oyuncu odaya ilk girdiğinde bir kez çağrılır.</summary>
    public event Action Entered;

    bool entered;

    void OnTriggerEnter2D(Collider2D other)
    {
        if (entered || other.GetComponentInParent<PlayerHealth>() == null) return;
        entered = true;
        if (door != null) door.Close();
        Entered?.Invoke();
    }
}
