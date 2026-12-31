using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Ekranın altında boss'un adı ve can barı. Oyuncunun can çubuğunun parçalarını kullanır; hasarda sarsılır ve
/// kaybedilen canı kısa süre gösterir. Kendini oluşturur, boss yok olunca kaybolur; sahneye eklemek gerekmez.
/// </summary>
public class BossHud : MonoBehaviour
{
    const float PixelScale = 5f; // Oyuncunun can çubuğuyla aynı piksel boyutu.
    const int Pieces = 6;
    const float Width = Pieces * 32f, Height = 32f;
    // Can alanının sprite pikselleri cinsinden yeri; HealthHud ile aynı kenar boşlukları.
    const float FillX = 17f, FillY = 14f, FillWidth = Width - 21f, FillHeight = 2f;
    const float ShakeTime = 0.25f;
    const float IntroTime = 0.8f; // Bar belirirken bu sürede dolar.

    static readonly Vector2 Position = new Vector2(0f, 90f); // Barın ortası, ekranın alt ortasından.
    static readonly Vector2 TopLeft = new Vector2(0f, 1f);
    static readonly Color FillColor = new Color(0.86f, 0.29f, 0.29f);
    static readonly Color LostColor = new Color(1f, 0.9f, 0.6f);

    EnemyBase boss;
    RectTransform root, fill, lost;
    int lastHealth;
    float shownFill, shownLost, lostDelay, shakeTimer, intro;

    public static void Create(EnemyBase boss, string bossName)
    {
        var go = new GameObject("Boss Canvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<BossHud>().Build(boss, bossName);
    }

    void Build(EnemyBase owner, string bossName)
    {
        boss = owner;
        lastHealth = boss.CurrentHealth;
        root = WoodUi.Rect("Boss Bar", transform, new Vector2(0.5f, 0f), Position, new Vector2(Width, Height) * PixelScale);

        var playerBar = FindAnyObjectByType<HealthHud>();
        if (playerBar != null)
        {
            for (int i = 0; i < Pieces; i++)
            {
                var sprite = i == 0 ? playerBar.barStart : i == Pieces - 1 ? playerBar.barEnd : playerBar.barMiddle;
                WoodUi.Picture("Piece", root, TopLeft, new Vector2(i * 32f + 16f, -16f) * PixelScale, sprite, PixelScale);
            }
        }
        lost = AddFill("Lost", LostColor);
        fill = AddFill("Fill", FillColor);
        WoodUi.Text(bossName, root, new Vector2(0.5f, 0.5f), new Vector2(0f, 60f), new Vector2(900f, 50f), PixelScale, 0.5f,
            WoodUi.Cream, WoodUi.Ink);
        Refresh();
    }

    RectTransform AddFill(string objectName, Color color)
    {
        var rect = WoodUi.Rect(objectName, root, TopLeft, Vector2.zero, Vector2.zero);
        rect.pivot = TopLeft;
        rect.anchoredPosition = new Vector2(FillX, -FillY) * PixelScale;
        var image = rect.gameObject.AddComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        return rect;
    }

    void LateUpdate()
    {
        if (boss == null) { Destroy(gameObject); return; }
        if (boss.CurrentHealth < lastHealth) { shakeTimer = ShakeTime; lostDelay = 0.4f; }
        lastHealth = boss.CurrentHealth;
        Refresh();
    }

    void Refresh()
    {
        float dt = Time.deltaTime;
        intro = Mathf.Min(1f, intro + dt / IntroTime);
        shownFill = Mathf.Min(intro, (float)boss.CurrentHealth / boss.maxHealth);
        lostDelay -= dt;
        if (lostDelay <= 0f) shownLost = Mathf.MoveTowards(shownLost, shownFill, 0.6f * dt);
        shownLost = Mathf.Max(shownLost, shownFill);
        fill.sizeDelta = new Vector2(FillWidth * shownFill, FillHeight) * PixelScale;
        lost.sizeDelta = new Vector2(FillWidth * shownLost, FillHeight) * PixelScale;

        shakeTimer = Mathf.Max(0f, shakeTimer - dt);
        root.anchoredPosition = Position + Random.insideUnitCircle * (8f * shakeTimer / ShakeTime);
    }
}
