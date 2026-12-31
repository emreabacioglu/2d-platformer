using System.Collections;
using UnityEngine;

/// <summary>
/// Oda temizlenince beliren sandık. Başta görünmez ve dokunulamaz; WaveManager Appear() ile çıkarır.
/// Oyuncu dokununca açılır, kalkanı yoksa kalkan verir ve çıkış kapısını açar.
/// </summary>
[RequireComponent(typeof(SpriteRenderer), typeof(BoxCollider2D))]
public class Chest : MonoBehaviour
{
    [Tooltip("Açılma kareleri sırayla: ilki kapalı sandık, sonuncusu açık sandık. Sandık son karede kalır.")]
    public Sprite[] openSprites;
    [Tooltip("Her karenin ekranda kalma süresi")]
    public float frameTime = 0.1f;
    [Tooltip("Sandık açılınca açılacak çıkış kapısı (boss adasında boş bırakılır)")]
    public Door exitDoor;
    [Tooltip("Belirirken büyüyerek gelme süresi")]
    public float appearTime = 0.35f;

    [Tooltip("Açılınca oyuncuya kalkan verir (kalkanı zaten varsa vermez)")]
    public bool givesShield = true;
    public string shieldMessage = "Blocks one hit, then returns in 30 seconds!";

    SpriteRenderer sr;
    BoxCollider2D box;
    bool appeared;
    bool opened;

    /// <summary>Oyuncu sandığı açtı ve açılma animasyonu bitti.</summary>
    public bool Opened { get; private set; }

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
        GameSounds.Play(GameSounds.Library?.chestAppear);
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
        if (opened) return;
        var player = other.GetComponentInParent<PlayerHealth>();
        if (player == null) return;
        opened = true;
        GameSounds.Play(GameSounds.Library?.chestOpen);
        StartCoroutine(PlayOpen(player));
    }

    IEnumerator PlayOpen(PlayerHealth player)
    {
        if (openSprites != null)
        {
            foreach (var frame in openSprites)
            {
                sr.sprite = frame;
                yield return new WaitForSeconds(frameTime);
            }
        }
        // Kapı kalkandan sonra açılır ki oyuncu onu almadan çıkamasın.
        if (givesShield && !RunState.Instance.HasShield) yield return GiveShield(player);
        if (exitDoor != null) exitDoor.Open();
        Opened = true;
    }

    // Kalkan sandıktan yükselir, kısa süre bekler ve oyuncuya uçar.
    IEnumerator GiveShield(PlayerHealth player)
    {
        const float riseTime = 0.5f, holdTime = 0.4f, flyTime = 0.35f;
        var icon = new GameObject("Shield Pickup").AddComponent<SpriteRenderer>();
        icon.sprite = PlayerShield.Icon;
        icon.sortingOrder = 6;
        var bottom = transform.position;
        var top = bottom + Vector3.up;
        for (float t = 0f; t < riseTime + holdTime; t += Time.deltaTime)
        {
            float left = 1f - Mathf.Clamp01(t / riseTime);
            icon.transform.position = Vector3.Lerp(top, bottom, left * left);
            icon.transform.localScale = Vector3.one * (1f - left * left);
            yield return null;
        }
        for (float t = 0f; t < flyTime; t += Time.deltaTime)
        {
            float k = t / flyTime;
            icon.transform.position = Vector3.Lerp(top, player.transform.position, k * k);
            yield return null;
        }
        Destroy(icon.gameObject);

        player.GainShield();
        EffectBurst.Play(player.transform.position, new Color(0.45f, 0.85f, 1f), 24, 3f, gravity: -0.3f, radius: 0.4f);
        var ui = FindAnyObjectByType<GameUi>();
        if (ui != null) ui.ShowMessage(shieldMessage, PlayerShield.Icon);
    }
}
