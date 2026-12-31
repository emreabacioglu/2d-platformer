using System.Collections;
using UnityEngine;

/// <summary>
/// Oda kapısı. Varsayılan olarak açık başlar ve geçişi engellemez; kapanınca animasyon oynar ve geçişi kapatır.
/// Start Closed işaretliyse kapalı başlar; açılınca animasyon bittikten sonra geçişi açar.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class Door : MonoBehaviour
{
    [Tooltip("Kapanma kareleri sırayla: ilki açık kapı, sonuncusu kapalı kapı")]
    public Sprite[] closingSprites;
    [Tooltip("Açılma kareleri sırayla: ilki kapalı kapı, sonuncusu açık kapı")]
    public Sprite[] openingSprites;
    [Tooltip("İşaretliyse kapı kapalı başlar ve geçişi engeller (çıkış kapısı)")]
    public bool startClosed;
    [Tooltip("Her karenin ekranda kalma süresi")]
    public float frameTime = 0.1f;

    SpriteRenderer sr;
    BoxCollider2D blocker;
    bool closed;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        blocker = GetComponent<BoxCollider2D>();
        closed = startClosed;
        blocker.enabled = closed;
        if (closed)
        {
            if (openingSprites != null && openingSprites.Length > 0) sr.sprite = openingSprites[0];
        }
        else if (closingSprites != null && closingSprites.Length > 0) sr.sprite = closingSprites[0];
    }

    public void Close()
    {
        if (closed) return;
        closed = true;
        GameSounds.Play(GameSounds.Library?.door);
        // Engel hemen açılır ki oyuncu animasyon sırasında geri kaçamasın.
        blocker.enabled = true;
        StartCoroutine(PlayFrames(closingSprites));
    }

    public void Open()
    {
        if (!closed) return;
        closed = false;
        GameSounds.Play(GameSounds.Library?.door);
        StartCoroutine(OpenRoutine());
    }

    // Engel, kapı görsel olarak açıldıktan sonra kalkar.
    IEnumerator OpenRoutine()
    {
        yield return PlayFrames(openingSprites);
        blocker.enabled = false;
        ExitArrow.Show(transform); // Oyuncuya çıkışı gösterir.
    }

    IEnumerator PlayFrames(Sprite[] frames)
    {
        if (frames == null) yield break;
        foreach (var frame in frames)
        {
            sr.sprite = frame;
            yield return new WaitForSeconds(frameTime);
        }
    }
}
