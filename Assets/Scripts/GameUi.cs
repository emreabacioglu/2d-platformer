using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Öğretici yazılar, dalga ve puan göstergeleri ile sonuç ekranı.</summary>
public class GameUi : MonoBehaviour
{
    public Color textColor = Color.white;
    public Color goldColor = new Color(1f, 0.8f, 0.25f);
    [Tooltip("Öğretici yazıların ekran ortasından yüksekliği (1920x1080 ekranda piksel)")]
    public float tutorialHeight = 170f;
    [Tooltip("Tuşa basılınca yazının altın rengiyle kaybolma süresi")]
    public float fadeTime = 0.9f;

    ScoreTracker score;
    PlayerController controls;
    Font font;
    RectTransform canvas, tutorial;
    Text waveText, statsText, bannerText, message;
    Text moveText, jumpText, attackText;
    bool resultsShown;

    void Awake()
    {
        score = GetComponent<ScoreTracker>();
        controls = FindAnyObjectByType<PlayerController>();
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        BuildCanvas();
    }

    void Update()
    {
        statsText.text = $"Skulls  {score.Skulls}     Time  {score.TimeText}";
        tutorial.anchoredPosition = new Vector2(0f, tutorialHeight + Mathf.Sin(Time.time * 2.5f) * 8f);

        if (controls != null)
        {
            if (moveText != null && controls.ReadHorizontal() != 0f) Complete(ref moveText);
            if (jumpText != null && controls.ReadJumpPressed()) Complete(ref jumpText);
            if (attackText != null && controls.ReadAttackPressed()) Complete(ref attackText);
        }
        if (resultsShown && RestartPressed()) Restart();
    }

    // ---- Öğretici ----

    public void ShowControls()
    {
        moveText = CreateText("Move Hint", tutorial, "A / D  or  Arrow Keys  to move", 44, new Vector2(0f, 70f));
        jumpText = CreateText("Jump Hint", tutorial, "Space  to jump", 44, Vector2.zero);
        attackText = CreateText("Attack Hint", tutorial, "J  to attack", 44, new Vector2(0f, -70f));
    }

    public void ShowMessage(string text)
    {
        HideMessage();
        // Kullanılmamış tuş ipuçları mesajın üzerine binmesin.
        if (moveText != null) Complete(ref moveText);
        if (jumpText != null) Complete(ref jumpText);
        if (attackText != null) Complete(ref attackText);
        message = CreateText("Message", tutorial, text, 48, Vector2.zero);
    }

    public void HideMessage()
    {
        if (message != null) Complete(ref message);
    }

    void Complete(ref Text text)
    {
        text.color = goldColor;
        StartCoroutine(FadeAndDestroy(text, fadeTime));
        text = null;
    }

    IEnumerator FadeAndDestroy(Text text, float duration)
    {
        var group = text.gameObject.AddComponent<CanvasGroup>();
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            // Önce altın rengi görünsün, sonra solsun.
            group.alpha = 1f - Mathf.InverseLerp(0.3f, 1f, t / duration);
            text.rectTransform.localScale = Vector3.one * (1f + 0.15f * t / duration);
            yield return null;
        }
        Destroy(text.gameObject);
    }

    // ---- Göstergeler ----

    public void SetWave(int number, int total)
    {
        waveText.text = $"Wave {number} / {total}";
        if (bannerText != null) Destroy(bannerText.gameObject);
        bannerText = CreateText("Wave Banner", canvas, number == total ? "FINAL WAVE" : $"WAVE {number}", 80, new Vector2(0f, 350f));
        StartCoroutine(FadeAndDestroy(bannerText, 2f));
    }

    // ---- Sonuç ekranı ----

    public void ShowResults(bool won, int wave, int totalWaves)
    {
        var panel = CreateRect("Results", canvas);
        panel.anchorMin = Vector2.zero;
        panel.anchorMax = Vector2.one;
        panel.sizeDelta = Vector2.zero;
        var background = panel.gameObject.AddComponent<Image>();
        background.color = new Color(0.08f, 0.08f, 0.14f, 0.85f);
        background.raycastTarget = false;
        StartCoroutine(RevealResults(panel, won, wave, totalWaves));
    }

    IEnumerator RevealResults(RectTransform panel, bool won, int wave, int totalWaves)
    {
        var pause = new WaitForSeconds(0.4f);
        CreateText("Title", panel, won ? "LEVEL COMPLETE!" : "GAME OVER", 100, new Vector2(0f, 330f)).color = goldColor;
        yield return pause;

        if (!won)
        {
            CreateText("Wave", panel, $"You reached wave {wave} of {totalWaves}", 48, new Vector2(0f, 170f));
            yield return pause;
        }
        AddRow(panel, 70f, $"Hits taken:  {score.Hits}", won, score.HitPoints);
        yield return pause;
        AddRow(panel, 0f, $"Golden skulls:  {score.Skulls}", won, score.SkullPoints);
        yield return pause;
        AddRow(panel, -70f, $"Time:  {score.TimeText}", won, score.TimePoints);
        yield return pause;

        if (won)
        {
            CreateText("Total", panel, $"Score:  {score.Total}", 64, new Vector2(0f, -180f)).color = goldColor;
            yield return pause;
            CreateText("Rank", panel, $"Rank  {score.Rank}", 90, new Vector2(0f, -285f)).color = goldColor;
            yield return pause;
        }
        CreateText("Restart", panel, "Press R to play again", 40, new Vector2(0f, -420f));
        resultsShown = true;
    }

    void AddRow(RectTransform panel, float y, string label, bool showPoints, int points)
    {
        CreateText("Row", panel, showPoints ? $"{label}     +{points}" : label, 48, new Vector2(0f, y));
    }

    static bool RestartPressed()
    {
#if ENABLE_INPUT_SYSTEM
        return Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame;
#else
        return Input.GetKeyDown(KeyCode.R);
#endif
    }

    static void Restart()
    {
        var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        // Sahne build listesinde olmasa da editörde çalışsın.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    // ---- Kurulum ----

    void BuildCanvas()
    {
        var go = new GameObject("Game Canvas");
        go.transform.SetParent(transform, false);
        var canvasComponent = go.AddComponent<Canvas>();
        canvasComponent.renderMode = RenderMode.ScreenSpaceOverlay;
        canvasComponent.sortingOrder = 10;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        canvas = (RectTransform)go.transform;

        tutorial = CreateRect("Tutorial", canvas);
        waveText = CreateText("Wave", canvas, "", 40, new Vector2(0f, -45f));
        Anchor(waveText, new Vector2(0.5f, 1f), TextAnchor.MiddleCenter);
        statsText = CreateText("Stats", canvas, "", 36, new Vector2(-40f, -45f));
        Anchor(statsText, new Vector2(1f, 1f), TextAnchor.MiddleRight);
    }

    static void Anchor(Text text, Vector2 corner, TextAnchor alignment)
    {
        var rect = text.rectTransform;
        rect.anchorMin = rect.anchorMax = corner;
        rect.pivot = new Vector2(corner.x, 0.5f);
        text.alignment = alignment;
    }

    static RectTransform CreateRect(string objectName, Transform parent)
    {
        var rect = new GameObject(objectName, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        return rect;
    }

    Text CreateText(string objectName, Transform parent, string content, int size, Vector2 position)
    {
        var rect = CreateRect(objectName, parent);
        rect.anchoredPosition = position;
        rect.sizeDelta = new Vector2(1400f, size * 1.5f);
        var text = rect.gameObject.AddComponent<Text>();
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.color = textColor;
        text.raycastTarget = false;
        text.text = content;
        // Açık renkli gökyüzü önünde de okunsun.
        var outline = rect.gameObject.AddComponent<Outline>();
        outline.effectColor = new Color(0.1f, 0.1f, 0.18f, 0.9f);
        outline.effectDistance = new Vector2(3f, -3f);
        return text;
    }
}
