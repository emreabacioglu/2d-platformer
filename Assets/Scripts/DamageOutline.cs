using UnityEngine;

/// <summary>
/// Hasar veren şeylerin ortak işareti: sprite'ın arkasında nabız gibi atan kırmızı çerçeve.
/// Kullanmak için: DamageOutline.Add(spriteRenderer).
/// </summary>
[DefaultExecutionOrder(100)] // Sahibi sprite'ı güncelledikten sonra çalışsın.
public class DamageOutline : MonoBehaviour
{
    public static readonly Color BrightColor = new Color(1f, 0.15f, 0.1f);
    static readonly Color DarkColor = new Color(0.65f, 0f, 0.05f);

    const float MinWidth = 0.04f;
    const float MaxWidth = 0.085f;
    const float PulsesPerSecond = 2.5f;

    public bool Visible { get; set; } = true;
    public float Alpha { get; set; } = 1f;

    readonly SpriteRenderer[] copies = new SpriteRenderer[8];
    SpriteRenderer source;
    Material material;

    public static DamageOutline Add(SpriteRenderer source)
    {
        var outline = source.gameObject.AddComponent<DamageOutline>();
        outline.Create(source);
        return outline;
    }

    // Sekiz yöne kaydırılmış düz renkli kopyalar.
    void Create(SpriteRenderer target)
    {
        source = target;
        var shader = Resources.Load<Shader>("SpriteFlash");
        if (shader == null)
        {
            Debug.LogWarning("DamageOutline: SpriteFlash shader'ı bulunamadı.", this);
            enabled = false;
            return;
        }
        material = new Material(shader);
        for (int i = 0; i < copies.Length; i++)
        {
            var go = new GameObject("Outline");
            go.transform.SetParent(source.transform, false);
            copies[i] = go.AddComponent<SpriteRenderer>();
            copies[i].sharedMaterial = material;
            copies[i].sortingLayerID = source.sortingLayerID;
            copies[i].sortingOrder = source.sortingOrder;
            copies[i].enabled = false;
        }
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }

    void LateUpdate()
    {
        bool show = Visible && source.enabled;
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * PulsesPerSecond * 2f * Mathf.PI);
        float width = Mathf.Lerp(MinWidth, MaxWidth, pulse);
        var color = Color.Lerp(DarkColor, BrightColor, pulse);
        color.a = Alpha;
        material.color = color;

        for (int i = 0; i < copies.Length; i++)
        {
            var copy = copies[i];
            copy.enabled = show;
            if (!show) continue;
            copy.sprite = source.sprite;
            copy.flipX = source.flipX;
            copy.flipY = source.flipY;
            float angle = i * Mathf.PI / 4f;
            // Aynı sıralamada, kameradan biraz daha uzakta: sprite'ın hemen arkasında çizilir.
            copy.transform.localPosition = new Vector3(Mathf.Cos(angle) * width, Mathf.Sin(angle) * width, 0.01f);
        }
    }
}
