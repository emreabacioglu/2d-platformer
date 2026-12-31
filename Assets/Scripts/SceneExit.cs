using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Koridorun sonundaki tetikleyici. Oyuncu girince Inspector'da adı yazılan sahneyi bir kez yükler.
/// Geçişte ana menüdeki bulutlu yükleme ekranı kullanılır.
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
        if (player != null) Leave(player);
    }

    /// <summary>Oyuncunun canını ve puanını kaydedip sonraki sahneyi yükler; yalnızca bir kez çalışır.</summary>
    public void Leave(PlayerHealth player)
    {
        if (loading) return;
        if (!Application.CanStreamedLevelBeLoaded(nextScene))
        {
            Debug.LogError($"Scene '{nextScene}' can't be loaded: check the name and that it is in the build list.");
            return;
        }
        loading = true;
        RunState.Instance.SaveHealth(player.maxHealth, player.CurrentHealth); // Can sonraki sahneye taşınır.
        var score = FindAnyObjectByType<ScoreTracker>();
        if (score != null) score.SaveRoom(); // Puan da taşınır.

        var library = MenuArtLibrary.Load();
        if (library == null)
        {
            SceneManager.LoadScene(nextScene);
            return;
        }
        LoadingScreen.Load(nextScene, library.art);
        StartCoroutine(HoldPlayer(player));
    }

    /// <summary>
    /// Oyuncu, ekran kapanana kadar son hızıyla yürümeyi sürdürür, sonra durdurulur;
    /// böylece yükleme sırasında koridorun boyalı kısmından düşmez.
    /// </summary>
    static IEnumerator HoldPlayer(PlayerHealth player)
    {
        var controller = player.GetComponent<PlayerController>();
        if (controller != null) controller.SetControls(false);
        yield return new WaitForSecondsRealtime(LoadingScreen.CoverTime);
        if (player != null) player.GetComponent<Rigidbody2D>().simulated = false;
    }
}
