using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Güçlendirme efekti: ekranın kenarları kısa süre renkli parlar, oyuncunun çevresinde ışık büyüyüp söner.
/// Kendini oluşturur ve bitince yok eder; sahneye eklemek gerekmez.
/// </summary>
public class ScreenGlow : MonoBehaviour
{
    public static readonly Color Heal = new Color(0.4f, 1f, 0.45f);
    public static readonly Color Shield = new Color(0.3f, 0.75f, 1f);

    const float Duration = 0.9f;
    const float RiseTime = 0.1f; // Bu sürede en parlak haline ulaşır, sonra yavaşça söner.
    const float EdgeStrength = 0.75f;
    const float HaloStrength = 0.8f;
    const float HaloSize = 4f;

    static ScreenGlow current;
    static Texture2D edgeTexture;
    static Sprite haloSprite;

    Color color;
    Transform target;
    RawImage edges;
    SpriteRenderer halo;
    float age;

    /// <param name="target">Çevresinde ışık çıkacak obje (oyuncu).</param>
    public static void Play(Color color, Transform target)
    {
        // Üst üste binip ekranı kaplamasın diye yenisi eskisinin yerini alır.
        if (current != null) Destroy(current.gameObject);
        current = new GameObject("Screen Glow").AddComponent<ScreenGlow>();
        current.Build(color, target);
    }

    void Build(Color glowColor, Transform glowTarget)
    {
        color = glowColor;
        target = glowTarget;

        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -1; // Can çubuğu ve yazıların altında kalsın.

        edges = new GameObject("Edges").AddComponent<RawImage>();
        edges.texture = EdgeTexture();
        edges.raycastTarget = false;
        var rect = edges.rectTransform;
        rect.SetParent(transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;

        // Canvas'ın boyutundan etkilenmesin diye onun çocuğu değildir.
        halo = new GameObject("Glow Halo").AddComponent<SpriteRenderer>();
        halo.sprite = HaloSprite();
        halo.sortingOrder = 5;
        Refresh();
    }

    void OnDestroy()
    {
        if (halo != null) Destroy(halo.gameObject);
    }

    void LateUpdate()
    {
        age += Time.deltaTime;
        if (age >= Duration) { Destroy(gameObject); return; }
        Refresh();
    }

    void Refresh()
    {
        float fade = 1f - Mathf.Clamp01((age - RiseTime) / (Duration - RiseTime));
        float power = Mathf.Clamp01(age / RiseTime) * fade * fade;
        edges.color = new Color(color.r, color.g, color.b, EdgeStrength * power);
        halo.color = new Color(color.r, color.g, color.b, HaloStrength * power);
        halo.transform.localScale = Vector3.one * (HaloSize * Mathf.Lerp(1f, 0.4f, fade));
        if (target != null) halo.transform.position = target.position;
    }

    // Ortası saydam, kenarlara doğru beyazlaşan görüntü.
    public static Texture2D EdgeTexture()
    {
        if (edgeTexture == null)
            edgeTexture = CreateTexture(128, 72, (x, y) =>
            {
                float side = Mathf.InverseLerp(0.6f, 1f, Mathf.Abs(x));
                float top = Mathf.InverseLerp(0.5f, 1f, Mathf.Abs(y));
                return 1f - (1f - side * side) * (1f - top * top);
            });
        return edgeTexture;
    }

    // Ortası parlak, kenarlara doğru saydamlaşan yuvarlak; 1 birim genişliğinde.
    static Sprite HaloSprite()
    {
        if (haloSprite == null)
        {
            var texture = CreateTexture(64, 64, (x, y) =>
            {
                float left = Mathf.Clamp01(1f - Mathf.Sqrt(x * x + y * y));
                return left * left;
            });
            haloSprite = Sprite.Create(texture, new Rect(0f, 0f, 64f, 64f), new Vector2(0.5f, 0.5f), 64f);
        }
        return haloSprite;
    }

    // alpha: merkezi (0, 0), kenarları -1 ve 1 olan koordinattan saydamlık.
    static Texture2D CreateTexture(int width, int height, System.Func<float, float, float> alpha)
    {
        var texture = new Texture2D(width, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
                pixels[y * width + x] = new Color(1f, 1f, 1f,
                    alpha((x + 0.5f) / width * 2f - 1f, (y + 0.5f) / height * 2f - 1f));
        texture.SetPixels(pixels);
        texture.Apply();
        return texture;
    }
}
