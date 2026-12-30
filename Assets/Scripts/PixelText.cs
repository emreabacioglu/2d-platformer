using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// "Wood and Paper UI" paketindeki piksel harflerle yazı çizer (Resources/PixelFont).
/// Küçük harfler beyazdır ve color ile boyanır; büyük harfler (big) kendi renklerini kullanır.
/// Özel simgeler: ✓ onay, ☠ kafatası, ⌛ kum saati.
/// </summary>
[RequireComponent(typeof(CanvasRenderer))]
public class PixelText : MaskableGraphic
{
    const string SmallChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890-+*/=()#@!?.,:'$✓☠⌛";
    const string BigChars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ1234567890";
    const string Widths = "5555555555555555555555555555555555555555555553522225886"; // Küçük harflerin genişlikleri.
    const int BigWidth = 10, SmallHeight = 6, BigHeight = 11, LineGap = 4;
    const int Cell = 12, Columns = 10;

    static Texture2D fontTexture;

    string content = "";
    float scale = 4f;
    float align = 0.5f;
    bool big;
    Color shadow;

    public string Content
    {
        get => content;
        set
        {
            value = value.ToUpperInvariant();
            if (content == value) return;
            content = value;
            SetVerticesDirty();
        }
    }

    public override Texture mainTexture
    {
        get
        {
            if (fontTexture == null) fontTexture = Resources.Load<Texture2D>("PixelFont");
            return fontTexture != null ? fontTexture : s_WhiteTexture;
        }
    }

    /// <param name="alignment">0 sol, 0.5 orta, 1 sağ</param>
    /// <param name="shadowColor">Saydamsa gölge çizilmez.</param>
    public void Setup(string text, float pixelScale, float alignment, bool useBig, Color textColor, Color shadowColor)
    {
        content = text.ToUpperInvariant();
        scale = pixelScale;
        align = alignment;
        big = useBig;
        shadow = shadowColor;
        color = textColor;
        raycastTarget = false;
        SetAllDirty();
    }

    /// <summary>En uzun satırın sprite pikseli cinsinden genişliği.</summary>
    public static int Measure(string text, bool useBig = false)
    {
        int widest = 0;
        foreach (var line in text.ToUpperInvariant().Split('\n')) widest = Mathf.Max(widest, LineWidth(line, useBig));
        return widest;
    }

    /// <summary>Metni verilen genişliği (sprite pikseli) aşmayacak şekilde satırlara böler.</summary>
    public static string Wrap(string text, int maxWidth)
    {
        string result = "", line = "";
        foreach (var word in text.Split(' '))
        {
            string longer = line == "" ? word : line + " " + word;
            if (line != "" && Measure(longer) > maxWidth) { result += line + "\n"; line = word; }
            else line = longer;
        }
        return result + line;
    }

    static int LineWidth(string line, bool useBig)
    {
        int width = 0;
        foreach (char c in line) width += Advance(c, useBig);
        return useBig ? width : Mathf.Max(0, width - 1);
    }

    static int Advance(char c, bool useBig)
    {
        int index = (useBig ? BigChars : SmallChars).IndexOf(c);
        if (useBig) return index < 0 ? 6 : BigWidth;
        return (index < 0 ? 3 : Widths[index] - '0') + 1;
    }

    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if (string.IsNullOrEmpty(content)) return;
        if (shadow.a > 0f)
        {
            var shadowColor = shadow;
            shadowColor.a *= color.a;
            AddText(vh, new Vector2(scale, -scale), shadowColor);
        }
        AddText(vh, Vector2.zero, color);
    }

    void AddText(VertexHelper vh, Vector2 offset, Color32 textColor)
    {
        var rect = rectTransform.rect;
        var lines = content.Split('\n');
        int height = big ? BigHeight : SmallHeight;
        float total = (lines.Length * height + (lines.Length - 1) * LineGap) * scale;
        float top = rect.center.y + total / 2f + offset.y;

        foreach (var line in lines)
        {
            float x = Mathf.Lerp(rect.xMin, rect.xMax - LineWidth(line, big) * scale, align) + offset.x;
            foreach (char c in line)
            {
                int index = (big ? BigChars : SmallChars).IndexOf(c);
                if (index >= 0)
                {
                    int width = big ? BigWidth : Widths[index] - '0';
                    AddGlyph(vh, big ? index + SmallChars.Length : index, x, top, width, height, textColor);
                }
                x += Advance(c, big) * scale;
            }
            top -= (height + LineGap) * scale;
        }
    }

    void AddGlyph(VertexHelper vh, int cell, float x, float top, int width, int height, Color32 glyphColor)
    {
        const float size = 128f; // PixelFont.png'nin kenarı.
        float u = cell % Columns * Cell / size;
        float v = 1f - cell / Columns * Cell / size;
        float u2 = u + width / size;
        float v2 = v - height / size;
        float right = x + width * scale;
        float bottom = top - height * scale;

        int first = vh.currentVertCount;
        vh.AddVert(new Vector3(x, bottom), glyphColor, new Vector2(u, v2));
        vh.AddVert(new Vector3(x, top), glyphColor, new Vector2(u, v));
        vh.AddVert(new Vector3(right, top), glyphColor, new Vector2(u2, v));
        vh.AddVert(new Vector3(right, bottom), glyphColor, new Vector2(u2, v2));
        vh.AddTriangle(first, first + 1, first + 2);
        vh.AddTriangle(first + 2, first + 3, first);
    }
}
