using UnityEngine;

/// <summary>
/// Ekranın solundan kayarak gelen, yerine otururken sallanan öğretici levha.
/// Complete() yazıyı altın rengine çevirip levhayı geri kaydırır, Dismiss() doğrudan geri kaydırır.
/// </summary>
public class TutorialBoard : MonoBehaviour
{
    const float EnterTime = 0.45f;
    const float ShakeTime = 0.7f;
    const float GoldTime = 0.7f;
    const float ExitTime = 0.45f;
    const float LeftMargin = 24f;
    const float IconWidth = 30f;

    RectTransform rect;
    PixelText[] lines;
    float timer;
    float exitTimer;
    float exitDelay;
    bool closing;
    bool placed;
    float y;

    public float Height => rect.sizeDelta.y;
    /// <summary>Yerine oturmuş levhanın sağ kenarının ekranın solundan uzaklığı.</summary>
    public float RightEdge => LeftMargin + rect.sizeDelta.x;
    /// <summary>Levhanın üst kenarının ekranın üstünden uzaklığı.</summary>
    public float Top { get; set; }

    /// <param name="icon">Boş bırakılabilir.</param>
    public static TutorialBoard Create(Transform parent, Sprite[] pieces, float scale, Sprite icon, params string[] texts)
    {
        int textWidth = 0;
        foreach (var text in texts) textWidth = Mathf.Max(textWidth, PixelText.Measure(text));
        float iconSpace = icon != null ? IconWidth : 0f;
        const int frame = 14; // Levhanın kenar tahtaları ve boşluk.
        int columns = Mathf.Max(3, Mathf.CeilToInt((textWidth + iconSpace + frame * 2) / WoodUi.Tile));

        var rect = WoodUi.Board("Tutorial Board", parent, new Vector2(0f, 1f), pieces, columns, 2, scale);
        var board = rect.gameObject.AddComponent<TutorialBoard>();
        board.rect = rect;
        rect.anchoredPosition = new Vector2(-rect.sizeDelta.x, 0f);

        if (icon != null)
            WoodUi.Picture("Icon", rect, new Vector2(0f, 0.5f), new Vector2((frame + IconWidth / 2f - 2f) * scale, 0f), icon, scale);

        const float lineHeight = 11f;
        board.lines = new PixelText[texts.Length];
        for (int i = 0; i < texts.Length; i++)
        {
            float offsetY = ((texts.Length - 1) / 2f - i) * lineHeight * scale;
            board.lines[i] = WoodUi.Text(texts[i], rect, new Vector2(0.5f, 0.5f), new Vector2(iconSpace / 2f * scale, offsetY),
                new Vector2(textWidth * scale, lineHeight * scale), scale, icon != null || texts.Length > 1 ? 0f : 0.5f,
                WoodUi.Cream, WoodUi.Ink);
        }
        return board;
    }

    public void CompleteLine(int index)
    {
        lines[index].color = WoodUi.Gold;
        if (!lines[index].Content.EndsWith("✓")) lines[index].Content += " ✓";
    }

    public void Complete()
    {
        if (closing) return;
        foreach (var line in lines) line.color = WoodUi.Gold;
        closing = true;
        exitDelay = GoldTime;
    }

    public void Dismiss()
    {
        if (closing) return;
        closing = true;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        timer += dt;
        // Üstteki levha gidince alttakiler yukarı kayar.
        float targetY = -Top - Height / 2f;
        y = placed ? Mathf.MoveTowards(y, targetY, 900f * dt) : targetY;
        placed = true;

        float width = rect.sizeDelta.x;
        float shown = LeftMargin + width / 2f;
        float hidden = -width / 2f - 60f;
        float x = shown;
        float angle = 0f;

        if (timer < EnterTime)
        {
            float t = 1f - timer / EnterTime;
            x = Mathf.Lerp(shown, hidden, t * t);
        }
        else
        {
            float shake = WoodUi.Shake(timer - EnterTime, ShakeTime);
            x += shake * 14f;
            angle = shake * 3.5f;

            // Çok erken tamamlansa da önce yerine otursun.
            if (closing && timer >= EnterTime + ShakeTime && (exitDelay -= dt) <= 0f)
            {
                exitTimer += dt;
                float t = exitTimer / ExitTime;
                if (t >= 1f) { Destroy(gameObject); return; }
                // Önce hafifçe sağa gerilir, sonra hızlanarak sola çıkar.
                x = Mathf.LerpUnclamped(shown, hidden, t * t * (2.7f * t - 1.7f));
            }
        }

        rect.anchoredPosition = new Vector2(x, y);
        rect.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
