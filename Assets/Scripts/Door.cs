using System.Collections;
using UnityEngine;

/// <summary>
/// Oda kapısı. Açık başlar ve geçişi engellemez; kapanınca animasyon oynar ve geçişi kapatır.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class Door : MonoBehaviour
{
    [Tooltip("Kapanma kareleri sırayla: ilki açık kapı, sonuncusu kapalı kapı")]
    public Sprite[] closingSprites;
    [Tooltip("Her karenin ekranda kalma süresi")]
    public float frameTime = 0.1f;

    SpriteRenderer sr;
    BoxCollider2D blocker;
    bool closed;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        blocker = GetComponent<BoxCollider2D>();
        blocker.enabled = false;
        if (closingSprites != null && closingSprites.Length > 0) sr.sprite = closingSprites[0];
    }

    public void Close()
    {
        if (closed) return;
        closed = true;
        // Engel hemen açılır ki oyuncu animasyon sırasında geri kaçamasın.
        blocker.enabled = true;
        StartCoroutine(PlayFrames(closingSprites));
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
