using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>Ahşap menü düğmesi. Seçilince yeşile döner ve büyür, basılınca içe çöker; fare, klavye ve gamepad ile çalışır.</summary>
public class MenuButton : MonoBehaviour, IPointerEnterHandler, IPointerDownHandler, IPointerUpHandler, ISelectHandler, IDeselectHandler
{
    const int Piece = 14; // Düğme parçasının kenarı (sprite pikseli).

    Sprite[] normal, highlighted;
    Image[] pieces;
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
        menuButton.pieces = new Image[columns];
        for (int i = 0; i < columns; i++)
            menuButton.pieces[i] = WoodUi.Picture("Piece", rect, new Vector2(0f, 0.5f), new Vector2((i + 0.5f) * size, 0f), normal[0], scale);
        // Alt kenardaki gölge payı yüzünden yazı bir piksel yukarıda durur.
        menuButton.label = WoodUi.Text(text, rect, new Vector2(0.5f, 0.5f), new Vector2(0f, scale), rect.sizeDelta, scale, 0.5f, WoodUi.Ink);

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
    }

    void Update()
    {
        float target = pressed ? 0.94f : selected ? 1.07f + Mathf.Sin(Time.unscaledTime * 4f) * 0.012f : 1f;
        float scale = Mathf.Lerp(Rect.localScale.x, target, 1f - Mathf.Exp(-18f * Time.unscaledDeltaTime));
        Rect.localScale = Vector3.one * scale;
    }

    public void OnPointerEnter(PointerEventData data)
    {
        if (button.IsInteractable()) button.Select();
    }

    public void OnPointerDown(PointerEventData data) => pressed = button.IsInteractable();
    public void OnPointerUp(PointerEventData data) => pressed = false;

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
