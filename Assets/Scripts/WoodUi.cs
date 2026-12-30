using UnityEngine;
using UnityEngine.UI;

/// <summary>Kodla arayüz parçaları oluşturan yardımcılar: tahta levha, piksel yazı, resim.</summary>
public static class WoodUi
{
    public const int Tile = 32;

    public static readonly Color Cream = new Color(1f, 0.94f, 0.8f);
    public static readonly Color Gold = new Color(1f, 0.8f, 0.2f);
    public static readonly Color Ink = new Color(0.2f, 0.2f, 0.24f);

    public static RectTransform Rect(string name, Transform parent, Vector2 anchor, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        return rect;
    }

    public static Image Picture(string name, Transform parent, Vector2 anchor, Vector2 position, Sprite sprite, float scale)
    {
        var rect = Rect(name, parent, anchor, position, sprite != null ? sprite.rect.size * scale : Vector2.zero);
        var image = rect.gameObject.AddComponent<Image>();
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    public static PixelText Text(string content, Transform parent, Vector2 anchor, Vector2 position, Vector2 size,
        float scale, float alignment, Color color, Color shadow = default, bool big = false)
    {
        var text = Rect("Text", parent, anchor, position, size).gameObject.AddComponent<PixelText>();
        text.Setup(content, scale, alignment, big, color, shadow);
        return text;
    }

    /// <summary>
    /// Paketteki 1-16 numaralı parçalardan levha kurar: 1-9 üç satırlı ızgara, 10-12 tek satırlık levha.
    /// Boyutlar 32 piksellik parça sayısıdır; merkezi pivottur.
    /// </summary>
    public static RectTransform Board(string name, Transform parent, Vector2 anchor, Sprite[] pieces, int columns, int rows, float scale)
    {
        float size = Tile * scale;
        var board = Rect(name, parent, anchor, Vector2.zero, new Vector2(columns, rows) * size);
        for (int y = 0; y < rows; y++)
        {
            int row = rows == 1 ? 9 : y == 0 ? 0 : y == rows - 1 ? 6 : 3;
            for (int x = 0; x < columns; x++)
            {
                int piece = row + (x == 0 ? 0 : x == columns - 1 ? 2 : 1);
                if (piece >= pieces.Length) continue;
                Picture("Piece", board, new Vector2(0f, 1f), new Vector2((x + 0.5f) * size, -(y + 0.5f) * size), pieces[piece], scale);
            }
        }
        return board;
    }

    /// <summary>Yerine oturan levhanın sönümlenen sallanması; t saniye, süre sonunda sıfırlanır.</summary>
    public static float Shake(float t, float duration)
    {
        float left = Mathf.Clamp01(1f - t / duration);
        return Mathf.Sin(t * 38f) * left * left;
    }
}
