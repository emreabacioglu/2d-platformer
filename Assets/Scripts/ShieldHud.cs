using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Can çubuğunun sağındaki kalkan simgesi. Kalkan kırılınca kararır, üstünde kalan saniyeyi sayar ve
/// alttan yukarı dolar; yenilenince parlayıp büyür.
/// </summary>
public class ShieldHud : MonoBehaviour
{
    const float PixelScale = 5f; // Can çubuğuyla aynı piksel boyutu.
    const float PopTime = 0.4f;
    static readonly Vector2 Position = new Vector2(560f, -76f); // Simgenin ortası, ekranın sol üstünden.
    static readonly Color EmptyColor = new Color(0.22f, 0.24f, 0.32f, 0.9f);
    static readonly Color FillingColor = new Color(0.55f, 0.6f, 0.7f);

    PlayerShield shield;
    RectTransform root;
    Image fill;
    PixelText countdown;
    bool wasReady;
    float popTimer;

    public static void Create(PlayerShield shield)
    {
        var go = new GameObject("Shield Canvas");
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        go.AddComponent<ShieldHud>().Build(shield);
    }

    void Build(PlayerShield owner)
    {
        shield = owner;
        wasReady = shield.IsReady;
        var icon = PlayerShield.Icon;
        var middle = new Vector2(0.5f, 0.5f);

        root = WoodUi.Rect("Shield", transform, new Vector2(0f, 1f), Position, Vector2.zero);
        WoodUi.Picture("Empty", root, middle, Vector2.zero, icon, PixelScale).color = EmptyColor;
        fill = WoodUi.Picture("Fill", root, middle, Vector2.zero, icon, PixelScale);
        fill.type = Image.Type.Filled;
        fill.fillMethod = Image.FillMethod.Vertical;
        fill.fillOrigin = (int)Image.OriginVertical.Bottom;
        countdown = WoodUi.Text("", root, middle, Vector2.zero, new Vector2(120f, 60f), PixelScale, 0.5f, Color.white, WoodUi.Ink);
        Refresh();
    }

    void LateUpdate()
    {
        if (shield == null) { Destroy(gameObject); return; }
        Refresh();
    }

    void Refresh()
    {
        root.gameObject.SetActive(shield.Owned);
        bool ready = shield.IsReady;
        if (ready && !wasReady) popTimer = PopTime;
        wasReady = ready;
        popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);

        fill.fillAmount = 1f - shield.SecondsLeft / PlayerShield.RechargeTime;
        fill.color = ready ? Color.white : FillingColor;
        countdown.Content = ready ? "" : Mathf.CeilToInt(shield.SecondsLeft).ToString();
        root.localScale = Vector3.one * (1f + 0.5f * popTimer / PopTime);
    }
}
