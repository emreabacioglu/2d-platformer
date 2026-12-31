using UnityEngine;

/// <summary>
/// Çıkış kapısı açılınca kapının solunda beliren, sağa bakan ok. Door kendisi oluşturur; sahneye eklemek gerekmez.
/// Sağa doğru gidip gelerek dikkat çeker, oyuncu kapıya varınca kaybolur.
/// </summary>
public class ExitArrow : MonoBehaviour
{
    static readonly Vector3 Offset = new Vector3(-2f, -0.4f, 0f); // Kapının merkezine göre yeri.
    const float MoveDistance = 0.3f;
    const float MovesPerSecond = 1.5f;
    const float FadeTime = 0.25f;

    SpriteRenderer sr;
    Material material;
    Transform player;
    Vector3 start;
    float doorX;
    float age;
    float alpha;

    public static void Show(Transform door)
    {
        var sprite = Resources.Load<Sprite>("ExitArrow");
        if (sprite == null)
        {
            Debug.LogWarning("ExitArrow: Resources/ExitArrow bulunamadı.");
            return;
        }
        var arrow = new GameObject("Exit Arrow").AddComponent<ExitArrow>();
        arrow.Begin(sprite, door.position);
    }

    void Begin(Sprite sprite, Vector3 door)
    {
        doorX = door.x;
        start = door + Offset;
        transform.position = start;

        sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 6; // Zeminin ve süslerin önünde.
        sr.color = new Color(1f, 1f, 1f, 0f);
        // Işıktan etkilenmeyen shader: Room2 karanlık olsa da ok parlak görünsün.
        var shader = Shader.Find("Sprites/Default");
        if (shader != null) sr.sharedMaterial = material = new Material(shader);

        var health = FindAnyObjectByType<PlayerHealth>();
        if (health != null) player = health.transform;
    }

    void Update()
    {
        age += Time.deltaTime;
        float wave = 0.5f - 0.5f * Mathf.Cos(age * MovesPerSecond * 2f * Mathf.PI);
        transform.position = start + Vector3.right * (wave * MoveDistance);

        bool reached = player != null && player.position.x >= doorX;
        alpha = Mathf.MoveTowards(alpha, reached ? 0f : 1f, Time.deltaTime / FadeTime);
        sr.color = new Color(1f, 1f, 1f, alpha);
        if (reached && alpha <= 0f) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
