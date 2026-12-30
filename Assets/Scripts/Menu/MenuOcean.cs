using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Ana menünün arka planı: farklı hızlarda kayan bulut ve dalga katmanları, uzaktaki ada ve tekne.
/// Bütün konumlar ekranın alt ortasına göredir (1080 birim yükseklik).
/// </summary>
public class MenuOcean : MonoBehaviour
{
    const float Horizon = 430f;
    const float SpriteScale = 4f;
    const float SailTime = 3.6f;
    const float SailZoom = 1.5f;
    const float FarBoatScale = 0.24f;

    static readonly Vector2 BoatStart = new Vector2(-60f, 215f);
    static readonly Vector2 Bottom = new Vector2(0.5f, 0f);

    // Tek başına sürüklenen parçalar: küçük bulutlar ve sudaki yansımalar.
    class Drifter
    {
        public RectTransform rect;
        public float x, y, speed, depth, span;
        public Image image;
        public Sprite[] frames;
    }

    class Bubble
    {
        public Image image;
        public Vector2 velocity;
        public float age, size;
    }

    MenuArt art;
    RectTransform world, wake, island;
    MenuBoat boat;
    readonly List<Drifter> drifters = new List<Drifter>();
    readonly List<(SeaStrip strip, float depth)> strips = new List<(SeaStrip, float)>();
    readonly List<Image> palms = new List<Image>();
    readonly List<Bubble> bubbles = new List<Bubble>();
    float viewWidth;
    float islandX;
    float look;
    float flow = 1f;
    float bubbleTimer;
    bool sailing, homeward;
    Vector2 boatHome = BoatStart;

    public static MenuOcean Create(RectTransform canvas, MenuArt art)
    {
        var world = WoodUi.Rect("Ocean", canvas, Bottom, Vector2.zero, Vector2.zero);
        var ocean = world.gameObject.AddComponent<MenuOcean>();
        ocean.world = world;
        ocean.art = art;
        ocean.viewWidth = Mathf.Max(MainMenu.ViewWidth, 2600f) + 200f; // Pencere genişlerse de kenar görünmesin.
        ocean.islandX = MainMenu.ViewWidth * 0.29f;
        ocean.Build();
        return ocean;
    }

    void Build()
    {
        Fill("Sky", new Color32(221, 198, 161, 255), Horizon, 1200f);
        Fill("Sea", new Color32(146, 169, 206, 255), -200f, Horizon + 200f);
        // Ufuk çizgisi görselin altından 41 piksel yukarıdadır.
        var horizon = WoodUi.Picture("Horizon", world, Bottom, new Vector2(0f, Horizon + (64f - 41f) * SpriteScale), art.horizon, SpriteScale);
        horizon.rectTransform.sizeDelta = new Vector2(viewWidth, horizon.rectTransform.sizeDelta.y);

        float cloudY = Horizon + 4f + art.bigClouds.rect.height * SpriteScale / 2f;
        AddStrip(new[] { art.bigClouds }, null, cloudY, SpriteScale, 5f, new Color(1f, 1f, 1f, 0.75f), 4f);

        AddDrifter(new[] { art.smallClouds[1] }, -620f, 800f, 4f, 13f, 9f);
        AddDrifter(new[] { art.smallClouds[0] }, 90f, 900f, 3f, 9f, 6f);
        AddDrifter(new[] { art.smallClouds[2] }, 900f, 850f, 3.5f, 11f, 8f);

        BuildIsland();

        AddDrifter(art.bigReflection, -300f, 372f, 4f, 18f, 12f);
        AddDrifter(art.smallReflection, 420f, 392f, 4f, 14f, 10f);
        AddDrifter(art.smallReflection, -900f, 395f, 4f, 14f, 10f);
        AddDrifter(art.bigReflection, 760f, 325f, 4f, 26f, 15f);
        AddDrifter(art.smallReflection, -640f, 318f, 5f, 28f, 16f);

        // Yakındaki dalgalar daha büyük, daha koyu ve daha hızlıdır.
        AddStrip(art.waveTop, art.waveBody, 230f, 3f, 45f, new Color(0.95f, 0.97f, 1f), 18f);
        wake = WoodUi.Rect("Wake", world, Bottom, Vector2.zero, Vector2.zero);
        boat = MenuBoat.Create(world, art, BoatStart);
        AddStrip(art.waveTop, art.waveBody, 110f, 5f, 95f, new Color(0.8f, 0.86f, 0.93f), 34f);
        AddStrip(art.waveTop, art.waveBody, 0f, 7f, 170f, new Color(0.64f, 0.73f, 0.84f), 60f);
    }

    void BuildIsland()
    {
        island = WoodUi.Rect("Island", world, Bottom, new Vector2(islandX, Horizon - 14f), Vector2.zero);
        var middle = new Vector2(0.5f, 0.5f);
        WoodUi.Picture("Land", island, middle, new Vector2(0f, art.island.rect.height * SpriteScale / 2f), art.island, SpriteScale);
        // x: adanın ortasından, y: suyun yüzeyinden uzaklık (ada pikseli).
        foreach (var spot in new[] { new Vector2(-54f, 3f), new Vector2(-40f, 6f), new Vector2(38f, 9f), new Vector2(53f, 3f) })
            palms.Add(WoodUi.Picture("Palm", island, middle, new Vector2(spot.x, spot.y + 15f) * SpriteScale, art.palm[0], 2f));
    }

    void Fill(string name, Color color, float y, float height)
    {
        var fill = WoodUi.Picture(name, world, Bottom, new Vector2(0f, y + height / 2f), null, 1f);
        fill.rectTransform.sizeDelta = new Vector2(viewWidth, height);
        fill.color = color;
    }

    void AddStrip(Sprite[] frames, Sprite body, float y, float scale, float speed, Color color, float depth)
    {
        strips.Add((SeaStrip.Create(world, frames, body, y, scale, speed, color, viewWidth), depth));
    }

    void AddDrifter(Sprite[] frames, float x, float y, float scale, float speed, float depth)
    {
        var picture = WoodUi.Picture("Drifter", world, Bottom, new Vector2(x, y), frames[0], scale);
        drifters.Add(new Drifter
        {
            rect = picture.rectTransform, x = x, y = y, speed = speed, depth = depth,
            span = viewWidth + frames[0].rect.width * scale,
            image = picture, frames = frames
        });
    }

    void Update()
    {
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float time = Time.unscaledTime;

        // Eve dönerken tekne sola gider, deniz ters yöne akar.
        flow = Mathf.MoveTowards(flow, (sailing ? 3f : 1f) * (homeward ? -1f : 1f), dt * 1.5f);
        look = Mathf.Lerp(look, sailing ? 0f : MouseLook(), 1f - Mathf.Exp(-4f * dt));

        foreach (var (strip, depth) in strips)
        {
            strip.SpeedScale = flow;
            strip.Shift = -look * depth;
        }
        foreach (var drifter in drifters)
        {
            drifter.x = Mathf.Repeat(drifter.x - drifter.speed * flow * dt + drifter.span / 2f, drifter.span) - drifter.span / 2f;
            drifter.rect.anchoredPosition = new Vector2(drifter.x - look * drifter.depth, drifter.y);
            drifter.image.sprite = drifter.frames[(int)(time * 5f + drifter.y) % drifter.frames.Length];
        }
        island.anchoredPosition = new Vector2(islandX - look * 7f, Horizon - 14f);
        if (!sailing) boat.Rect.anchoredPosition = boatHome - new Vector2(look * 26f, 0f);

        for (int i = 0; i < palms.Count; i++)
            palms[i].sprite = art.palm[(int)(time * 6f + i * 1.7f) % art.palm.Length];

        UpdateWake(dt);
    }

    // Farenin ekrandaki yeri: sol kenarda -1, sağ kenarda 1.
    static float MouseLook()
    {
        if (Mouse.current == null || Screen.width == 0) return 0f;
        return Mathf.Clamp(Mouse.current.position.ReadValue().x / Screen.width * 2f - 1f, -1f, 1f);
    }

    // ---- Adaya yolculuk ----

    /// <summary>Tekne ufka doğru küçülerek adaya yaklaşırken görüntü adaya yakınlaşır.</summary>
    public IEnumerator Sail()
    {
        boat.RaiseSail();
        yield return new WaitForSecondsRealtime(0.35f);
        sailing = true;

        Vector2 start = boat.Rect.anchoredPosition;
        var end = new Vector2(islandX - 270f, Horizon - 2f);
        var focus = new Vector2(islandX - 120f, Horizon);

        for (float t = 0f; t < SailTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            float p = Mathf.SmoothStep(0f, 1f, t / SailTime);
            // Düz denizde ufka yaklaşma ile küçülme aynı oranda ilerler; ikisi de aynı p ile değişir.
            boat.Rect.anchoredPosition = Vector2.Lerp(start, end, p);
            boat.Rect.localScale = Vector3.one * Mathf.Lerp(1f, FarBoatScale, p);
            boat.Foam = Mathf.Clamp01(p * 6f) * 0.8f;

            float zoom = Mathf.Lerp(1f, SailZoom, p * p);
            world.localScale = Vector3.one * zoom;
            world.anchoredPosition = focus * (1f - zoom);
            yield return null;
        }
    }

    /// <summary>Sail'in tersi: hazineyi yükleyen tekne adadan ayrılıp öne, verilen yere gelir ve orada kalır.</summary>
    public IEnumerator SailHome(Vector2 destination, Sprite cargo)
    {
        if (cargo != null) boat.AddCargo(cargo);
        boat.RaiseSail();
        boatHome = destination;
        homeward = sailing = true;
        flow = -3f;

        var start = new Vector2(islandX - 270f, Horizon - 2f);
        var focus = new Vector2(islandX - 120f, Horizon);
        for (float t = 0f; t < SailTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            float left = 1f - Mathf.SmoothStep(0f, 1f, t / SailTime);
            float size = Mathf.Lerp(1f, FarBoatScale, left);
            boat.Rect.anchoredPosition = Vector2.Lerp(destination, start, left);
            boat.Rect.localScale = new Vector3(-size, size, 1f); // Sola bakar.
            boat.Foam = Mathf.Clamp01(left * 6f) * 0.8f;

            float zoom = Mathf.Lerp(1f, SailZoom, left * left);
            world.localScale = Vector3.one * zoom;
            world.anchoredPosition = focus * (1f - zoom);
            yield return null;
        }
        boat.Rect.localScale = new Vector3(-1f, 1f, 1f);
        boat.Foam = 0f;
        world.localScale = Vector3.one;
        world.anchoredPosition = Vector2.zero;
        sailing = false;
    }

    // Teknenin arkasında bıraktığı köpük.
    void UpdateWake(float dt)
    {
        const float life = 0.9f;
        if (sailing && (bubbleTimer -= dt) <= 0f)
        {
            bubbleTimer = 0.035f;
            float scale = boat.Rect.localScale.y;
            var side = new Vector2(boat.Rect.localScale.x, scale); // Tekne sola bakıyorsa x eksidir.
            var stern = boat.Rect.anchoredPosition + new Vector2(-150f + Random.Range(-20f, 20f), -52f + Random.Range(-10f, 8f)) * side;
            var image = WoodUi.Picture("Bubble", wake, Bottom, stern, null, 1f);
            bubbles.Add(new Bubble
            {
                image = image, size = Random.Range(8f, 20f) * scale,
                velocity = new Vector2(Random.Range(-150f, -50f), Random.Range(-12f, 25f)) * side
            });
        }

        for (int i = bubbles.Count - 1; i >= 0; i--)
        {
            var bubble = bubbles[i];
            bubble.age += dt;
            if (bubble.age >= life)
            {
                Destroy(bubble.image.gameObject);
                bubbles.RemoveAt(i);
                continue;
            }
            float left = 1f - bubble.age / life;
            bubble.image.rectTransform.anchoredPosition += bubble.velocity * dt;
            bubble.image.rectTransform.sizeDelta = Vector2.one * bubble.size * left;
            bubble.image.color = new Color(1f, 1f, 1f, 0.85f * left);
        }
    }
}
