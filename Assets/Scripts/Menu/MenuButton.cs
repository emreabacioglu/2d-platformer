using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Ahşap menü düğmesi. Seçilince yeşile döner ve solunda altın kafatası belirir, basılınca bir piksel aşağı iner; boyutu hiç değişmez; fare, klavye ve gamepad ile çalışır.</summary>
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    const int Piece = 14; // Düğme parçasının kenarı (sprite pikseli).

    Sprite[] normal, highlighted;
    const float MarkerFrameTime = 0.1f;

    Sprite[] markerFrames;
    Image[] pieces;
    Image marker;
    RectTransform body;
    float pressDepth;
    PixelText label;
    Button button;
    bool selected, pressed;

    /// <summary>Herhangi bir düğme seçildiğinde çağrılır.</summary>
    public static event Action Selected;

    public RectTransform Rect { get; private set; }

    /// <param name="normal">Sol, orta ve sağ parça.</param>
    public static MenuButton Create(Transform parent, Vector2 anchor, Vector2 position, string text, Sprite[] normal,
        Sprite[] highlighted, int columns, float scale, Action onClick)
    {
        float size = Piece * scale;
        var rect = WoodUi.Rect(text + " Button", parent, anchor, position, new Vector2(columns * size, size));
        var hitArea = rect.gameObject.AddComponent<Image>();
        hitArea.color = Color.clear;

        var menuButton = rect.gameObject.AddComponent<MenuButton>();
        menuButton.Rect = rect;
        menuButton.normal = normal;
        menuButton.highlighted = highlighted;
        // Görünen her şey gövdede: basılınca yalnızca o kayar, tıklama alanı yerinde kalır.
        menuButton.body = WoodUi.Rect("Body", rect, new Vector2(0.5f, 0.5f), Vector2.zero, rect.sizeDelta);
        menuButton.pressDepth = scale;
        menuButton.pieces = new Image[columns];
        for (int i = 0; i < columns; i++)
            menuButton.pieces[i] = WoodUi.Picture("Piece", menuButton.body, new Vector2(0f, 0.5f), new Vector2((i + 0.5f) * size, 0f), normal[0], scale);
        // Alt kenardaki gölge payı yüzünden yazı bir piksel yukarıda durur.
        menuButton.label = WoodUi.Text(text, menuButton.body, new Vector2(0.5f, 0.5f), new Vector2(0f, scale), rect.sizeDelta, scale, 0.5f, WoodUi.Ink);

        var library = MenuArtLibrary.Load();
        if (library != null && library.marker.Length > 0)
        {
            const float markerScale = 3f, gap = 6f;
            menuButton.markerFrames = library.marker;
            float markerWidth = library.marker[0].rect.width * markerScale;
            menuButton.marker = WoodUi.Picture("Marker", rect, new Vector2(0f, 0.5f), new Vector2(-gap - markerWidth / 2f, 0f), library.marker[0], markerScale);
        }

        menuButton.button = rect.gameObject.AddComponent<Button>();
        menuButton.button.transition = Selectable.Transition.None;
        menuButton.button.onClick.AddListener(() => onClick());
        menuButton.Refresh();
        return menuButton;
    }

    void Refresh()
    {
        var set = selected ? highlighted : normal;
        for (int i = 0; i < pieces.Length; i++)
            pieces[i].sprite = set[i == 0 ? 0 : i == pieces.Length - 1 ? 2 : 1];
        label.color = selected ? WoodUi.Cream : WoodUi.Ink;
        body.anchoredPosition = pressed ? new Vector2(0f, -pressDepth) : Vector2.zero;
        if (marker != null) marker.enabled = selected;
    }

    void Update()
    {
        if (selected && marker != null)
            marker.sprite = markerFrames[(int)(Time.unscaledTime / MarkerFrameTime) % markerFrames.Length];
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (button.IsInteractable()) button.Select();
    }

    public void OnPointerDown(PointerEventData data)
    {
        pressed = button.IsInteractable();
        Refresh();
    }

    public void OnPointerUp(PointerEventData data)
    {
        pressed = false;
        Refresh();
    }

    public void OnSelect(BaseEventData data)
    {
        selected = true;
        Refresh();
        Selected?.Invoke();
    }

    public void OnDeselect(BaseEventData data)
    {
        selected = pressed = false;
        Refresh();
    }
}
