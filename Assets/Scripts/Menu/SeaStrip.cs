using UnityEngine;
using UnityEngine.UI;

/// <summary>Yan yana dizilen parçalarla sola doğru sonsuz kayan şerit: dalga sırası ya da bulut kümesi.</summary>
public class SeaStrip : MonoBehaviour
{
    RectTransform rect;
    Image[] tiles;
    Sprite[] frames;
    float tileWidth;
    float speed;
    float offset;
    float y;

    /// <summary>Kayma hızının çarpanı.</summary>
    public float SpeedScale { get; set; } = 1f;
    /// <summary>Fare paralaksı için ek yatay kayma.</summary>
    public float Shift { get; set; }

    /// <param name="y">Şeridin merkezinin, ekranın alt ortasına göre yüksekliği.</param>
    /// <param name="body">Şeridin altını dolduran görsel; boş bırakılabilir.</param>
    public static SeaStrip Create(Transform parent, Sprite[] frames, Sprite body, float y, float scale, float speed, Color color, float viewWidth)
    {
        var rect = WoodUi.Rect("Strip", parent, new Vector2(0.5f, 0f), new Vector2(0f, y), Vector2.zero);
        var strip = rect.gameObject.AddComponent<SeaStrip>();
        strip.rect = rect;
        strip.frames = frames;
        strip.speed = speed;
        strip.y = y;
        strip.tileWidth = frames[0].rect.width * scale;

        var middle = new Vector2(0.5f, 0.5f);
        strip.tiles = new Image[Mathf.CeilToInt(viewWidth / strip.tileWidth) + 3];
        for (int i = 0; i < strip.tiles.Length; i++)
        {
            var position = new Vector2((i - strip.tiles.Length / 2) * strip.tileWidth, 0f);
            strip.tiles[i] = WoodUi.Picture("Tile", rect, middle, position, frames[0], scale);
            strip.tiles[i].color = color;
        }

        float bottom = y - frames[0].rect.height * scale / 2f;
        if (body != null && bottom > 0f)
        {
            var fill = WoodUi.Picture("Body", rect, middle, new Vector2(0f, -y + bottom / 2f), body, 1f);
            fill.rectTransform.sizeDelta = new Vector2((strip.tiles.Length + 1) * strip.tileWidth, bottom);
            fill.color = color;
        }
        return strip;
    }

    void Update()
    {
        offset = Mathf.Repeat(offset + speed * SpeedScale * Time.unscaledDeltaTime, tileWidth);
        rect.anchoredPosition = new Vector2(Shift - offset, y);

        if (frames.Length < 2) return;
        var frame = frames[(int)(Time.unscaledTime * 6f) % frames.Length];
        foreach (var tile in tiles) tile.sprite = frame;
    }
}
