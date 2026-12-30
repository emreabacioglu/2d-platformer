using UnityEngine;

/// <summary>
/// Doğacak düşmanın çerçevesini gösterir ve bir çubuk gibi aşağıdan yukarıya doldurur. Süre bitince kendini siler.
/// </summary>
public class SpawnPreview : MonoBehaviour
{
    // Sürenin bu kadarında yalnızca boş çerçeve belirir, kalanında içi dolar.
    const float OutlinePart = 0.2f;

    static readonly int LineColorId = Shader.PropertyToID("_LineColor");
    static readonly int FillColorId = Shader.PropertyToID("_FillColor");
    static readonly int FillYId = Shader.PropertyToID("_FillY");

    Material material;
    Color color;
    float duration;
    float timer;
    float bottom;
    float top;

    public static void Show(EnemyBase prefab, Vector3 position, Color color, float duration)
    {
        var source = prefab.GetComponentInChildren<SpriteRenderer>();
        var shader = Resources.Load<Shader>("SpawnFill");
        if (source == null || source.sprite == null || shader == null)
        {
            Debug.LogWarning("SpawnPreview: düşman sprite'ı veya SpawnFill shader'ı bulunamadı.", prefab);
            return;
        }

        var go = new GameObject("Spawn Preview");
        go.transform.position = position + (source.transform.position - prefab.transform.position);
        go.transform.localScale = source.transform.lossyScale;
        go.AddComponent<SpawnPreview>().Begin(source, new Material(shader), color, duration);
    }

    void Begin(SpriteRenderer source, Material previewMaterial, Color previewColor, float time)
    {
        material = previewMaterial;
        color = previewColor;
        duration = Mathf.Max(0.01f, time);

        var sr = gameObject.AddComponent<SpriteRenderer>();
        sr.sprite = source.sprite;
        sr.flipX = source.flipX;
        sr.sortingLayerID = source.sortingLayerID;
        sr.sortingOrder = source.sortingOrder + 1;
        sr.sharedMaterial = material;

        // Sprite'ın boş kenar payları değil, çizili kısmı dolsun.
        bottom = float.MaxValue;
        top = float.MinValue;
        foreach (var vertex in source.sprite.vertices)
        {
            float y = transform.TransformPoint(vertex).y;
            bottom = Mathf.Min(bottom, y);
            top = Mathf.Max(top, y);
        }
        Refresh();
    }

    void Update()
    {
        timer += Time.deltaTime;
        if (timer >= duration) { Destroy(gameObject); return; }
        Refresh();
    }

    void Refresh()
    {
        float t = timer / duration;
        var line = Color.Lerp(color, Color.white, 0.5f);
        line.a = Mathf.Clamp01(t / OutlinePart);
        var fill = color;
        fill.a = 0.75f;
        material.SetColor(LineColorId, line);
        material.SetColor(FillColorId, fill);
        material.SetFloat(FillYId, Mathf.Lerp(bottom, top, Mathf.InverseLerp(OutlinePart, 1f, t)));
    }

    void OnDestroy()
    {
        if (material != null) Destroy(material);
    }
}
