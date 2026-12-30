using System;
using UnityEngine;

/// <summary>
/// Süreli toplanabilir eşya: beyaz parlayarak büyür, süzülür, süresi dolmadan önce
/// giderek hızlanan şekilde yanıp söner ve kaybolur.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Collectible : MonoBehaviour
{
    enum State { Appearing, Idle, Collected }

    [Tooltip("Toplayınca kazandıracağı puan (puan sistemi için)")]
    public int value = 100;

    [Header("Süre")]
    [Tooltip("Belirme animasyonunun süresi; bu sırada toplanamaz")]
    public float appearTime = 0.5f;
    [Tooltip("Kapalıysa toplanana kadar kaybolmaz ve süre çubuğu görünmez")]
    public bool expires = true;
    [Tooltip("Belirdikten sonra toplanabileceği süre")]
    public float lifetime = 8f;
    [Tooltip("Kaybolmadan ne kadar önce yanıp sönmeye başlar")]
    public float flashTime = 2.5f;

    [Header("Toplama alanı")]
    public Vector2 pickupOffset = new Vector2(0f, -0.2f);
    public Vector2 pickupSize = new Vector2(0.6f, 0.6f);

    [Header("Görünüm")]
    public Sprite[] idleSprites;
    public Sprite[] collectSprites;
    public float frameTime = 0.1f;
    public float hoverAmount = 0.08f;
    public Color effectColor = new Color(1f, 0.8f, 0.35f);

    [Header("Süre çubuğu")]
    public Vector2 barOffset = new Vector2(0f, 0.6f);
    public Vector2 barSize = new Vector2(0.8f, 0.1f);
    public Color barColor = new Color(0.45f, 0.9f, 0.4f);
    public Color barEmptyColor = new Color(0.95f, 0.25f, 0.2f);

    /// <summary>Herhangi bir eşya toplandığında çağrılır.</summary>
    public static event Action<Collectible> Collected;

    const float VanishTime = 0.15f;

    SpriteRenderer sr;
    Material normalMaterial;
    Material whiteMaterial;
    Collider2D playerCol;
    PlayerHealth player;
    Vector3 basePosition;
    Vector3 baseScale;
    State state;
    float timer;
    float flashPhase;
    Transform barFill;
    SpriteRenderer barFillRenderer;
    GameObject bar;
    Sprite barSprite;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        normalMaterial = sr.sharedMaterial;
        var shader = Resources.Load<Shader>("SpriteFlash");
        whiteMaterial = shader != null ? new Material(shader) : normalMaterial;
        baseScale = transform.localScale;
        transform.localScale = Vector3.zero;
    }

    void Start()
    {
        basePosition = transform.position;
        player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) playerCol = player.GetComponent<Collider2D>();
        if (expires) CreateBar();
        SetWhite(true);
        EffectBurst.Play(Center, effectColor, 10, 1.5f, gravity: -0.3f, radius: 0.4f);
    }

    void OnDestroy()
    {
        if (whiteMaterial != normalMaterial) Destroy(whiteMaterial);
        if (barSprite != null) Destroy(barSprite);
    }

    Vector3 Center => basePosition + (Vector3)pickupOffset;

    void Update()
    {
        timer += Time.deltaTime;
        switch (state)
        {
            case State.Appearing: Appear(); break;
            case State.Idle: Idle(); break;
            case State.Collected: PlayCollect(); break;
        }
    }

    // Beyaz siluet olarak normalden biraz fazla büyür, sonra yerine oturup rengini alır.
    void Appear()
    {
        float t = Mathf.Clamp01(timer / Mathf.Max(0.01f, appearTime));
        float scale = t < 0.6f ? Mathf.Lerp(0f, 1.3f, t / 0.6f) : Mathf.Lerp(1.3f, 1f, (t - 0.6f) / 0.4f);
        transform.localScale = baseScale * scale;
        sr.sprite = idleSprites[0];
        if (t < 1f) return;

        SetWhite(false);
        EffectBurst.Play(Center, effectColor, 16, 3.5f, gravity: 0f);
        state = State.Idle;
        timer = 0f;
    }

    void Idle()
    {
        float left = expires ? lifetime - timer : float.MaxValue;
        if (left <= 0f) { Destroy(gameObject); return; }

        sr.sprite = idleSprites[(int)(timer / frameTime) % idleSprites.Length];
        transform.position = basePosition + Vector3.up * (Mathf.Sin(timer * 3f) * hoverAmount);
        transform.localScale = baseScale * Mathf.Clamp01(left / VanishTime);

        if (bar != null)
        {
            float ratio = Mathf.Clamp01(left / lifetime);
            barFill.localScale = new Vector3(barSize.x * ratio, barSize.y, 1f);
            barFillRenderer.color = Color.Lerp(barEmptyColor, barColor, ratio);
        }

        if (left < flashTime)
        {
            // Süre azaldıkça saniyede 3'ten 10'a çıkan parlama.
            flashPhase += Mathf.Lerp(10f, 3f, left / flashTime) * Time.deltaTime;
            SetWhite(Mathf.Repeat(flashPhase, 1f) < 0.5f);
        }

        if (playerCol == null || player.IsDead) return;
        var area = new Bounds(transform.position + (Vector3)pickupOffset, pickupSize);
        if (playerCol.bounds.Intersects(area)) Collect();
    }

    void Collect()
    {
        state = State.Collected;
        GameSounds.Play(GameSounds.Library?.skullCollect);
        timer = 0f;
        SetWhite(false);
        if (bar != null) Destroy(bar);
        transform.localScale = baseScale;
        sr.color = effectColor;
        EffectBurst.Play(transform.position + (Vector3)pickupOffset, effectColor, 24, 4.5f);
        Collected?.Invoke(this);
    }

    void PlayCollect()
    {
        int frame = (int)(timer / frameTime);
        if (frame >= collectSprites.Length) { Destroy(gameObject); return; }
        sr.sprite = collectSprites[frame];
        transform.position += Vector3.up * (1.2f * Time.deltaTime);
    }

    void CreateBar()
    {
        var texture = Texture2D.whiteTexture;
        barSprite = Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0f, 0.5f), texture.width);
        bar = new GameObject("Timer Bar");
        bar.transform.SetParent(transform, false);
        bar.transform.localPosition = barOffset;

        const float border = 0.03f;
        var back = CreateBarPart("Back", new Color(0.15f, 0.15f, 0.2f), 1);
        back.transform.localPosition = new Vector3(-barSize.x / 2f - border, 0f, 0f);
        back.transform.localScale = new Vector3(barSize.x + border * 2f, barSize.y + border * 2f, 1f);

        barFillRenderer = CreateBarPart("Fill", barColor, 2);
        barFill = barFillRenderer.transform;
        barFill.localPosition = new Vector3(-barSize.x / 2f, 0f, 0f);
        barFill.localScale = new Vector3(barSize.x, barSize.y, 1f);
    }

    SpriteRenderer CreateBarPart(string partName, Color color, int order)
    {
        var part = new GameObject(partName).AddComponent<SpriteRenderer>();
        part.transform.SetParent(bar.transform, false);
        part.sprite = barSprite;
        part.sharedMaterial = normalMaterial;
        part.color = color;
        part.sortingLayerID = sr.sortingLayerID;
        part.sortingOrder = sr.sortingOrder + order;
        return part;
    }

    void SetWhite(bool white) => sr.sharedMaterial = white ? whiteMaterial : normalMaterial;

    void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireCube(transform.position + (Vector3)pickupOffset, pickupSize);
    }
}
