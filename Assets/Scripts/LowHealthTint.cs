using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Can azalınca ekranı kızıllaştırır: 3 canda hafif, 2 ve altında güçlü. Can artınca kendiliğinden kaybolur.
/// PlayerHealth tarafından eklenir; sahneye eklemek gerekmez.
/// </summary>
public class LowHealthTint : MonoBehaviour
{
    const int LightHealth = 3;  // Bu canda efekt hafiftir.
    const int StrongHealth = 2; // Bu canda ve altında efekt güçlüdür.
    const float LightPower = 0.35f;
    const float FadeSpeed = 2f; // Saniyedeki güç değişimi.

    // Güç 1 iken saydamlıklar. Ortası düşük ki oyun rahat görünsün.
    const float EdgeAlpha = 0.75f;
    const float FillAlpha = 0.16f;

    static readonly Color Red = new Color(0.8f, 0.05f, 0.05f);

    PlayerHealth player;
    Canvas canvas;
    RawImage edges, fill;
    float power;

    void Start()
    {
        player = GetComponent<PlayerHealth>();

        canvas = new GameObject("Low Health Tint").AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -2; // Can çubuğunun, yazıların ve ScreenGlow parlamalarının altında kalsın.
        fill = CreateLayer("Fill", null);
        edges = CreateLayer("Edges", ScreenGlow.EdgeTexture());
        Refresh();
    }

    void OnDestroy()
    {
        if (canvas != null) Destroy(canvas.gameObject);
    }

    void LateUpdate()
    {
        power = Mathf.MoveTowards(power, TargetPower(), FadeSpeed * Time.deltaTime);
        Refresh();
    }

    float TargetPower()
    {
        int health = player.CurrentHealth;
        if (health <= StrongHealth) return 1f;
        return health <= LightHealth ? LightPower : 0f;
    }

    void Refresh()
    {
        canvas.enabled = power > 0f;
        edges.color = new Color(Red.r, Red.g, Red.b, EdgeAlpha * power);
        fill.color = new Color(Red.r, Red.g, Red.b, FillAlpha * power);
    }

    RawImage CreateLayer(string layerName, Texture texture)
    {
        var image = new GameObject(layerName).AddComponent<RawImage>();
        image.texture = texture;
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.SetParent(canvas.transform, false);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        return image;
    }
}
