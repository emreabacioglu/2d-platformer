using UnityEngine;
using UnityEngine.UI;

/// <summary>Kaptanıyla birlikte dalgada sallanan tekne. Boyutu localScale ile değiştirilir.</summary>
public class MenuBoat : MonoBehaviour
{
    const float PixelScale = 5f;
    const float FrameRate = 9f;

    MenuArt art;
    RectTransform body;
    Image hull, sail, captain, foam;
    float sailTimer = -1f;

    public RectTransform Rect { get; private set; }

    /// <summary>Teknenin dibini örten köpük; öndeki dalga artık gövdeyi kapatmadığında gösterilir.</summary>
    public float Foam { set => foam.color = new Color(1f, 1f, 1f, value); }

    public static MenuBoat Create(Transform parent, MenuArt art, Vector2 position)
    {
        var rect = WoodUi.Rect("Boat", parent, new Vector2(0.5f, 0f), position, Vector2.zero);
        var boat = rect.gameObject.AddComponent<MenuBoat>();
        boat.Rect = rect;
        boat.art = art;

        var middle = new Vector2(0.5f, 0.5f);
        boat.body = WoodUi.Rect("Body", rect, middle, Vector2.zero, Vector2.zero);
        boat.sail = WoodUi.Picture("Sail", boat.body, middle, new Vector2(-6f, 33f) * PixelScale, art.sailIdle[0], PixelScale);
        boat.captain = WoodUi.Picture("Captain", boat.body, middle, new Vector2(16f, 19f) * PixelScale, art.captain[0], PixelScale);
        boat.hull = WoodUi.Picture("Hull", boat.body, middle, Vector2.zero, art.hull[0], PixelScale);
        boat.foam = WoodUi.Picture("Foam", rect, middle, new Vector2(-6f, -11f) * PixelScale, art.smallReflection[0], PixelScale * 1.3f);
        boat.Foam = 0f;
        return boat;
    }

    /// <summary>Teknenin arka tarafına yük (hazine sandığı) koyar.</summary>
    public void AddCargo(Sprite sprite)
    {
        var cargo = WoodUi.Picture("Cargo", body, new Vector2(0.5f, 0.5f), new Vector2(-22f, 24f) * PixelScale, sprite, PixelScale);
        cargo.transform.SetSiblingIndex(sail.transform.GetSiblingIndex() + 1); // Yelkenin önünde, gövdenin arkasında.
    }

    /// <summary>Yelkeni açar; sonrasında rüzgârla dolu kalır.</summary>
    public void RaiseSail()
    {
        if (sailTimer < 0f) sailTimer = 0f;
    }

    void Update()
    {
        float time = Time.unscaledTime;
        body.anchoredPosition = new Vector2(0f, Mathf.Sin(time * 1.9f) * 7f);
        body.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(time * 1.4f + 0.6f) * 2.2f);

        hull.sprite = Loop(art.hull, time);
        captain.sprite = Loop(art.captain, time);

        if (sailTimer < 0f)
        {
            sail.sprite = Loop(art.sailIdle, time);
            return;
        }
        sailTimer += Time.unscaledDeltaTime;
        int frame = (int)(sailTimer * FrameRate);
        sail.sprite = frame < art.sailRaise.Length ? art.sailRaise[frame] : Loop(art.sailWind, sailTimer);
    }

    static Sprite Loop(Sprite[] frames, float time) => frames[(int)(time * FrameRate) % frames.Length];
}
