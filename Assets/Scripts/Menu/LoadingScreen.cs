using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Bulutlar yükselip ekranı kapatır, tekne yükleme ilerledikçe adaya yaklaşır, sahne hazır olunca bulutlar yukarı açılır.
/// Sahneler arasında yaşar ve işi bitince kendini yok eder.
/// </summary>
public class LoadingScreen : MonoBehaviour
{
    /// <summary>Bulutların ekranı tamamen kapatma süresi.</summary>
    public const float CoverTime = 0.8f;
    const float MinimumTime = 2.2f; // Küçük sahneler anında yüklense de animasyon görülsün.
    const float FadeTime = 0.25f;
    const float SeaTop = 330f;

    static LoadingScreen current;

    MenuArt art;
    RectTransform canvas, cover;
    CanvasGroup content;
    MenuBoat boat;
    PixelText label;
    float height, cloudHeight;

    /// <param name="sceneName">Assets/Scenes içindeki sahnenin adı.</param>
    public static void Load(string sceneName, MenuArt art)
    {
        if (current != null) return;
        var go = new GameObject("Loading Screen");
        DontDestroyOnLoad(go);
        current = go.AddComponent<LoadingScreen>();
        current.art = art;
        current.Build();
        current.StartCoroutine(current.Run(sceneName));
    }

    IEnumerator Run(string sceneName)
    {
        yield return MoveCover(-(height + cloudHeight), 0f);

        var operation = StartLoading(sceneName);
        if (operation == null)
        {
            Debug.LogError($"Sahne yüklenemedi: {sceneName}. Build listesinde mi? (Tools > Add Menu Scenes To Build)");
            Destroy(gameObject);
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
            yield break;
        }
        operation.allowSceneActivation = false;

        // Etkinleştirme beklerken Unity'nin ilerlemesi 0.9'da durur.
        float shown = 0f, time = 0f;
        while (shown < 1f)
        {
            float dt = Step();
            time += dt;
            shown = Mathf.MoveTowards(shown, operation.progress / 0.9f, dt / MinimumTime);
            content.alpha = Mathf.Clamp01(time / FadeTime);
            ShowProgress(shown, time);
            yield return null;
        }

        for (float t = 0f; t < FadeTime; t += Step())
        {
            content.alpha = 1f - t / FadeTime;
            yield return null;
        }
        content.gameObject.SetActive(false);

        operation.allowSceneActivation = true;
        while (!operation.isDone) yield return null;
        yield return null; // Sahnenin ağır ilk karesi bulutların arkasında kalsın.
        yield return null;

        yield return MoveCover(0f, height + cloudHeight);
        Destroy(gameObject);
    }

    static AsyncOperation StartLoading(string sceneName)
    {
#if UNITY_EDITOR
        // Sahne build listesinde olmasa da editörde çalışsın.
        return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode(
            $"Assets/Scenes/{sceneName}.unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
        return SceneManager.LoadSceneAsync(sceneName);
#endif
    }

    void ShowProgress(float progress, float time)
    {
        float edge = MainMenu.ViewWidth / 2f;
        boat.Rect.anchoredPosition = new Vector2(Mathf.Lerp(-edge - 100f, edge - 700f, Mathf.SmoothStep(0f, 1f, progress)), SeaTop + 12f);
        // Metin sola hizalı; noktalar eklenirken yazı kaymaz.
        label.Content = "Loading" + new string('.', (int)(time * 3f) % 4);
    }

    IEnumerator MoveCover(float from, float to)
    {
        for (float t = 0f; t < CoverTime; t += Step())
        {
            cover.anchoredPosition = new Vector2(0f, Mathf.SmoothStep(from, to, t / CoverTime) + height / 2f);
            yield return null;
        }
        cover.anchoredPosition = new Vector2(0f, to + height / 2f);
    }

    // Yükleme sırasında takılan uzun kareler animasyonu atlatmasın.
    static float Step() => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

    void OnDestroy()
    {
        if (current == this) current = null;
    }

    // ---- Kurulum ----

    void Build()
    {
        canvas = MainMenu.CreateCanvas("Loading Canvas", transform, 100);
        height = MainMenu.ViewHeight;
        float viewWidth = MainMenu.ViewWidth + 100f;
        cloudHeight = art.bigClouds.rect.height * 4f;

        var middle = new Vector2(0.5f, 0.5f);
        cover = WoodUi.Rect("Cover", canvas, new Vector2(0.5f, 0f), new Vector2(0f, -height), new Vector2(viewWidth, height));

        // Bulutların kendi rengiyle dolu perde; üstünde ve altında bulut kenarı var.
        var fill = WoodUi.Picture("Fill", cover, middle, Vector2.zero, null, 1f);
        fill.rectTransform.sizeDelta = new Vector2(viewWidth, height + 4f);
        fill.color = new Color32(245, 241, 222, 255);
        var clouds = new[] { art.bigClouds };
        SeaStrip.Create(cover, clouds, null, height + cloudHeight / 2f, 4f, 60f, Color.white, viewWidth);
        var lower = SeaStrip.Create(cover, clouds, null, -cloudHeight / 2f, 4f, 60f, Color.white, viewWidth);
        lower.transform.localScale = new Vector3(1f, -1f, 1f);

        var contentRect = WoodUi.Rect("Content", cover, new Vector2(0.5f, 0f), Vector2.zero, Vector2.zero);
        content = contentRect.gameObject.AddComponent<CanvasGroup>();
        content.alpha = 0f;

        var island = WoodUi.Picture("Island", contentRect, middle,
            new Vector2(MainMenu.ViewWidth / 2f - 290f, SeaTop + 70f), art.island, 4f);
        island.color = Color.white;
        boat = MenuBoat.Create(contentRect, art, Vector2.zero);
        boat.Rect.localScale = Vector3.one * 0.7f;
        boat.RaiseSail();
        SeaStrip.Create(contentRect, art.waveTop, art.waveBody, SeaTop - 70f, 4f, 70f, Color.white, viewWidth);
        SeaStrip.Create(contentRect, art.waveTop, art.waveBody, SeaTop - 190f, 6f, 130f, new Color(0.8f, 0.86f, 0.93f), viewWidth);

        const float textScale = 9f;
        label = WoodUi.Text("Loading", contentRect, middle, new Vector2(0f, height * 0.68f),
            new Vector2(PixelText.Measure("Loading...") * textScale, 100f), textScale, 0f, WoodUi.Ink);
        ShowProgress(0f, 0f);
    }
}
