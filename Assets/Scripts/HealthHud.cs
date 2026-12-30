using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Sol üstte oyuncunun can çubuğu. Hasarda sarsılır ve kaybedilen canı kısa süre gösterir,
/// iyileşince parlar, can azken nabız gibi atar.
/// </summary>
public class HealthHud : MonoBehaviour
{
    [Header("Çubuk parçaları (32x32)")]
    public Sprite barStart;
    public Sprite barMiddle;
    public Sprite barEnd;

    [Header("Görünüm")]
    [Tooltip("1920x1080 ekranda bir sprite pikselinin boyutu")]
    public float pixelScale = 5f;
    public Vector2 margin = new Vector2(24f, 0f);
    public Color fillColor = new Color(0.86f, 0.29f, 0.29f);
    public Color lostColor = new Color(1f, 0.9f, 0.6f);
    public Color healColor = new Color(0.55f, 1f, 0.55f);
    public Color dividerColor = new Color(0.2f, 0.2f, 0.24f);

    // Can alanının sprite pikselleri cinsinden yeri: üç parça yan yana 96 piksel.
    const float FillX = 17f, FillY = 14f, FillWidth = 75f, FillHeight = 2f;

    PlayerHealth player;
    RectTransform bar, fill, lost, dividers;
    Image fillImage;
    int lastHealth, lastMax;
    float shownFill, shownLost, lostDelay, shakeTimer, healTimer;

    void Start()
    {
        player = FindAnyObjectByType<PlayerHealth>();
        if (player == null) { enabled = false; return; }
        Build();
        lastHealth = player.CurrentHealth;
        shownFill = shownLost = HealthRatio;
        Refresh();
    }

    float HealthRatio => Mathf.Clamp01((float)player.CurrentHealth / Mathf.Max(1, player.maxHealth));

    void LateUpdate()
    {
        int health = player.CurrentHealth;
        if (health < lastHealth) { shakeTimer = 0.3f; lostDelay = 0.4f; }
        else if (health > lastHealth) healTimer = 0.5f;
        lastHealth = health;
        Refresh();
    }

    void Refresh()
    {
        if (player.maxHealth != lastMax) BuildDividers();

        float dt = Time.deltaTime;
        float target = HealthRatio;
        shownFill = target < shownFill ? target : Mathf.MoveTowards(shownFill, target, 2f * dt);
        lostDelay -= dt;
        if (lostDelay <= 0f) shownLost = Mathf.MoveTowards(shownLost, shownFill, 1.2f * dt);
        shownLost = Mathf.Max(shownLost, shownFill);
        SetWidth(fill, shownFill);
        SetWidth(lost, shownLost);

        shakeTimer -= dt;
        healTimer -= dt;
        float pulse = player.IsLowHealth ? Mathf.Abs(Mathf.Sin(Time.time * 5f)) : 0f;
        fillImage.color = healTimer > 0f
            ? Color.Lerp(fillColor, healColor, healTimer / 0.5f)
            : Color.Lerp(fillColor, Color.white, pulse * 0.5f);
        bar.localScale = Vector3.one * (1f + pulse * 0.04f);

        Vector2 shake = shakeTimer > 0f ? Random.insideUnitCircle * (10f * shakeTimer / 0.3f) : Vector2.zero;
        bar.anchoredPosition = new Vector2(margin.x, -margin.y) + shake;
    }

    void SetWidth(RectTransform rect, float ratio) =>
        rect.sizeDelta = new Vector2(FillWidth * ratio, FillHeight) * pixelScale;

    void Build()
    {
        var canvasObject = new GameObject("Health Canvas");
        canvasObject.transform.SetParent(transform, false);
        var canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        bar = CreateRect("Health Bar", canvasObject.transform, 0f, 0f, 96f, 32f);
        CreateImage("Start", bar, 0f, 0f, 32f, 32f, barStart, Color.white);
        CreateImage("Middle", bar, 32f, 0f, 32f, 32f, barMiddle, Color.white);
        CreateImage("End", bar, 64f, 0f, 32f, 32f, barEnd, Color.white);
        lost = CreateImage("Lost", bar, FillX, FillY, FillWidth, FillHeight, null, lostColor).rectTransform;
        fillImage = CreateImage("Fill", bar, FillX, FillY, FillWidth, FillHeight, null, fillColor);
        fill = fillImage.rectTransform;
        dividers = CreateRect("Dividers", bar, FillX, FillY, FillWidth, FillHeight);
    }

    // Her can puanı ayrı görünsün diye çubuğu böler.
    void BuildDividers()
    {
        lastMax = player.maxHealth;
        foreach (Transform child in dividers) Destroy(child.gameObject);
        if (lastMax > 20) return;
        for (int i = 1; i < lastMax; i++)
            CreateImage("Divider", dividers, FillWidth * i / lastMax - 0.5f, 0f, 1f, FillHeight, null, dividerColor);
    }

    RectTransform CreateRect(string objectName, Transform parent, float x, float y, float width, float height)
    {
        var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
        rect.anchoredPosition = new Vector2(x, -y) * pixelScale;
        rect.sizeDelta = new Vector2(width, height) * pixelScale;
        return rect;
    }

    Image CreateImage(string objectName, Transform parent, float x, float y, float width, float height, Sprite sprite, Color color)
    {
        var image = CreateRect(objectName, parent, x, y, width, height).gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.color = color;
        image.raycastTarget = false;
        return image;
    }
}
