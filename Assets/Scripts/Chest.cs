using System.Collections;
using UnityEngine;

/// <summary>
/// Oda temizlenince beliren sandık. Başta görünmez ve dokunulamaz; WaveManager Appear() ile çıkarır.
/// Oyuncu dokununca açılır, şimdilik bir şey vermez ve çıkış kapısını açar.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class Chest : MonoBehaviour
{
    [Tooltip("Açılma kareleri sırayla: ilki kapalı sandık, sonuncusu açık sandık. Sandık son karede kalır.")]
    public Sprite[] openSprites;
    [Tooltip("Her karenin ekranda kalma süresi")]
    public float frameTime = 0.1f;
    [Tooltip("Sandık açılınca açılacak çıkış kapısı")]
    public Door exitDoor;
    [Tooltip("Belirirken büyüyerek gelme süresi")]
    public float appearTime = 0.35f;

    SpriteRenderer sr;
    BoxCollider2D box;
    bool appeared;
    bool opened;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        box = GetComponent<BoxCollider2D>();
        box.isTrigger = true;
        if (openSprites != null && openSprites.Length > 0) sr.sprite = openSprites[0];
        sr.enabled = false;
        box.enabled = false;
    }

    public void Appear()
    {
        if (appeared) return;
        appeared = true;
        sr.enabled = true;
        EffectBurst.Play(transform.position, new Color(1f, 0.8f, 0.2f), 30, 4f, gravity: -0.3f, radius: 0.4f);
        EffectBurst.Play(transform.position, Color.white, 16, 3f, gravity: 0f);
        StartCoroutine(PlayAppear());
    }

    // Küçükten biraz büyüğe, sonra normal boyuta: göze çarpsın diye.
    IEnumerator PlayAppear()
    {
        var size = transform.localScale;
        for (float t = 0f; t < appearTime; t += Time.deltaTime)
        {
            float k = t / appearTime;
            float scale = k < 0.7f ? Mathf.Lerp(0f, 1.2f, k / 0.7f) : Mathf.Lerp(1.2f, 1f, (k - 0.7f) / 0.3f);
            transform.localScale = size * scale;
            yield return null;
        }
        transform.localScale = size;
        // Oyuncu zaten sandığın üstündeyse de açılabilsin diye çarpışma büyüme bittikten sonra açılır.
        box.enabled = true;
    }

    void OnTriggerEnter2D(Collider2D other) => TryOpen(other);
    void OnTriggerStay2D(Collider2D other) => TryOpen(other);

    void TryOpen(Collider2D other)
    {
        if (opened || other.GetComponentInParent<PlayerHealth>() == null) return;
        opened = true;
        StartCoroutine(PlayOpen());
    }

    IEnumerator PlayOpen()
    {
        if (openSprites != null)
        {
            foreach (var frame in openSprites)
            {
                sr.sprite = frame;
                yield return new WaitForSeconds(frameTime);
            }
        }
        if (exitDoor != null) exitDoor.Open();
    }
}
