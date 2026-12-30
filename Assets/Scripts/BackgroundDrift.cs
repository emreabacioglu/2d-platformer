using UnityEngine;

/// <summary>
/// Arka plan süsünü (örneğin uzaktaki gemi) yatayda yavaşça kaydırır, hafifçe sallar.
/// Max X'i geçince Min X'ten yeniden girer. Çarpışması yoktur, oynanışı etkilemez.
/// </summary>
public class BackgroundDrift : MonoBehaviour
{
    [Tooltip("Sağa doğru hız (birim/saniye)")]
    public float speed = 0.3f;
    [Tooltip("Yeniden girdiği sol nokta (dünya X'i, duvarın arkasında olmalı)")]
    public float minX = -10f;
    [Tooltip("Kaybolduğu sağ nokta (dünya X'i, duvarın arkasında olmalı)")]
    public float maxX = 10f;
    [Tooltip("Dalgada yukarı aşağı sallanma miktarı (birim)")]
    public float bobHeight = 0.04f;
    [Tooltip("Bir sallanmanın süresi (saniye)")]
    public float bobTime = 3f;

    float baseY;

    void Awake()
    {
        baseY = transform.position.y;
    }

    void Update()
    {
        var p = transform.position;
        p.x += speed * Time.deltaTime;
        if (p.x > maxX) p.x = minX;
        if (bobTime > 0f) p.y = baseY + Mathf.Sin(Time.time * 2f * Mathf.PI / bobTime) * bobHeight;
        transform.position = p;
    }
}
