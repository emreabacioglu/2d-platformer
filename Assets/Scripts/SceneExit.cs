using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Koridorun sonundaki tetikleyici. Oyuncu girince Inspector'da adı yazılan sahneyi bir kez yükler.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class SceneExit : MonoBehaviour
{
    [Tooltip("Oyuncu buraya girince yüklenecek sahnenin adı (build listesinde olmalı)")]
    public string nextScene;

    bool loading;

    void Reset() => GetComponent<BoxCollider2D>().isTrigger = true;

    void OnTriggerEnter2D(Collider2D other)
    {
        var player = other.GetComponentInParent<PlayerHealth>();
        if (loading || player == null) return;
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogError($"Scene '{nextScene}' can't be loaded: check the name and that it is in the build list.");
            return;
        }
        loading = true;
        RunState.Instance.SaveHealth(player.maxHealth, player.CurrentHealth); // Can sonraki sahneye taşınır.
        SceneManager.LoadScene(nextScene);
    }
}
