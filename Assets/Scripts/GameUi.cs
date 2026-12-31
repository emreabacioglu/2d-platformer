using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

/// <summary>Öğretici levhalar, dalga ve puan göstergeleri ile sonuç ekranı.</summary>
public class GameUi : MonoBehaviour
{
    [Header("Wood and Paper UI parçaları (1-12)")]
    public Sprite[] tutorialBoard;
    public Sprite[] panelBoard;
    [Tooltip("Şeridin sol ucu, ortası ve sağ ucu")]
    public Sprite[] ribbon;

    [Header("Boyut")]
    [Tooltip("1920x1080 ekranda bir sprite pikselinin boyutu")]
    public float pixelScale = 4f;
    [Tooltip("İlk öğretici levhanın ekranın üstünden uzaklığı (can çubuğunun altı)")]
    public float tutorialTop = 150f;

    [Tooltip("Sağ üstteki kafatası ve süre levhası. Kapalıysa gizlenir; puan arka planda sayılmaya devam eder.")]
    public bool showScoreUi = true;

    [Header("Can iksiri öğreticisi")]
    public Sprite potionIcon;
    public string potionMessage = "Fallen enemies can drop health potions!";
    [Tooltip("Boss dövüşünde yukarıdakinin yerine geçer; orada iksirler tahtaların üstünde çıkar")]
    public string bossPotionMessage = "Grab the health potions on the planks!";

    const float BoardGap = 8f;
    const float PotionBoardRight = 6.2f; // İksir levhasının sağ kenarı (levha parçası cinsinden, sol boşluk dahil).
    const int MessageWidth = 115; // Öğretici satırlarının en fazla genişliği (sprite pikseli).

    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

    ScoreTracker score;
    PlayerController controls;
    RectTransform canvas;
    PixelText waveText, skullText, timeText, waveBanner;
    readonly List<TutorialBoard> boards = new List<TutorialBoard>();
    TutorialBoard controlsBoard, messageBoard, potionBoard;
    readonly bool[] controlsDone = new bool[3];
    HealthPickup firstPotion;
    bool potionLearned;
    bool resultsOpen;
    bool canRestart;

    void Awake()
    {
        score = GetComponent<ScoreTracker>();
        controls = FindAnyObjectByType<PlayerController>();
        BuildCanvas();
    }

    void OnEnable()
    {
        HealthPickup.Appeared += OnPotionAppeared;
        HealthPickup.Collected += OnPotionCollected;
    }

    void OnDisable()
    {
        HealthPickup.Appeared -= OnPotionAppeared;
        HealthPickup.Collected -= OnPotionCollected;
    }

    void Update()
    {
        skullText.Content = $"☠ {score.Skulls}";
        timeText.Content = $"⌛ {score.TimeText}";
        UpdateControls();

        // İlk iksir alınmadan kaybolduysa levha gider, bir sonraki iksirde yeniden gelir.
        if (potionBoard != null && firstPotion == null)
        {
            potionBoard.Dismiss();
            potionBoard = null;
        }

        StackBoards();
        if (canRestart && RestartPressed()) Restart();
    }

    // ---- Öğretici ----

    public void ShowControls()
    {
        controlsBoard = AddBoard(null, "A/D or arrows: move", "Space: jump", "J: attack");
    }

    void UpdateControls()
    {
        if (controlsBoard == null || controls == null) return;
        CheckControl(0, controls.ReadHorizontal() != 0f);
        CheckControl(1, controls.ReadJumpPressed());
        CheckControl(2, controls.ReadAttackPressed());
        if (!controlsDone[0] || !controlsDone[1] || !controlsDone[2]) return;
        controlsBoard.Complete();
        controlsBoard = null;
    }

    void CheckControl(int index, bool pressed)
    {
        if (controlsDone[index] || !pressed) return;
        controlsDone[index] = true;
        controlsBoard.CompleteLine(index);
    }

    public void ShowMessage(string text, Sprite icon)
    {
        HideMessage();
        messageBoard = AddBoard(icon, PixelText.Wrap(text, MessageWidth).Split('\n'));
    }

    public void HideMessage()
    {
        if (messageBoard != null) messageBoard.Complete();
        messageBoard = null;
    }

    void OnPotionAppeared(HealthPickup potion)
    {
        if (potionLearned || potionBoard != null || resultsOpen) return;
        firstPotion = potion;
        potionBoard = AddBoard(potionIcon, PixelText.Wrap(potionMessage, MessageWidth).Split('\n'));
    }

    void OnPotionCollected(HealthPickup potion)
    {
        potionLearned = true;
        if (potionBoard != null) potionBoard.Complete();
        potionBoard = null;
    }

    TutorialBoard AddBoard(Sprite icon, params string[] lines)
    {
        var board = TutorialBoard.Create(canvas, tutorialBoard, pixelScale, icon, lines);
        boards.Add(board);
        StackBoards();
        return board;
    }

    /// <summary>
    /// Dünyadaki bu nokta (çevresindeki margin kadar boşlukla) öğretici levhaların altında kalır mı?
    /// İksir levhası henüz gösterilmediyse her an çıkabileceği için onun yeri de dolu sayılır.
    /// </summary>
    public bool IsUnderBoard(Vector3 worldPosition, float margin)
    {
        var cam = Camera.main;
        if (cam == null) return false;
        float scale = canvas.GetComponent<Canvas>().scaleFactor;
        Vector2 min = cam.WorldToScreenPoint(worldPosition - new Vector3(margin, margin, 0f)) / scale;
        Vector2 max = cam.WorldToScreenPoint(worldPosition + new Vector3(margin, margin, 0f)) / scale;
        float screenTop = Screen.height / scale;

        float top = tutorialTop;
        foreach (var board in boards)
        {
            if (board == null) continue;
            if (Covers(top, board.Height, board.RightEdge)) return true;
            top += board.Height + BoardGap;
        }
        float tile = WoodUi.Tile * pixelScale;
        return !potionLearned && potionBoard == null && Covers(top, 2f * tile, PotionBoardRight * tile);

        bool Covers(float boardTop, float height, float right) =>
            min.x < right && max.y > screenTop - boardTop - height && min.y < screenTop - boardTop;
    }

    // Aynı anda açık levhalar alt alta dizilir.
    void StackBoards()
    {
        boards.RemoveAll(board => board == null);
        float top = tutorialTop;
        foreach (var board in boards)
        {
            board.Top = top;
            top += board.Height + BoardGap;
        }
    }

    // ---- Göstergeler ----

    public void SetWave(int number, int total)
    {
        waveText.Content = $"Wave {number}/{total}";
        ShowBanner(number == total ? "Final wave" : $"Wave {number}");
    }

    public void SetBoss()
    {
        waveText.Content = "Boss";
        potionMessage = bossPotionMessage;
        ShowBanner("Boss fight");
    }

    void ShowBanner(string text)
    {
        if (waveBanner != null) Destroy(waveBanner.gameObject);
        waveBanner = WoodUi.Text(text, canvas, Middle, new Vector2(0f, 230f),
            new Vector2(1600f, 200f), pixelScale * 2f, 0.5f, Color.white, big: true);
        StartCoroutine(PlayWaveBanner(waveBanner));
    }

    IEnumerator PlayWaveBanner(PixelText banner)
    {
        const float popTime = 0.25f, holdTime = 1.3f, fadeTime = 0.5f;
        for (float t = 0f; t < popTime + holdTime + fadeTime; t += Time.deltaTime)
        {
            if (banner == null) yield break;
            float pop = Mathf.Clamp01(t / popTime);
            banner.rectTransform.localScale = Vector3.one * Mathf.Lerp(2f, 1f, 1f - (1f - pop) * (1f - pop));
            banner.color = new Color(1f, 1f, 1f, Mathf.Min(pop, Mathf.Clamp01((popTime + holdTime + fadeTime - t) / fadeTime)));
            yield return null;
        }
        if (banner != null) Destroy(banner.gameObject);
    }

    // ---- Sonuç ekranı ----

    public void ShowResults(bool won, int wave, int totalWaves)
    {
        resultsOpen = true;
        foreach (var board in boards) if (board != null) board.Dismiss();
        controlsBoard = messageBoard = potionBoard = null;
        StartCoroutine(PlayResults(won, wave, totalWaves));
    }

    IEnumerator PlayResults(bool won, int wave, int totalWaves)
    {
        var shade = WoodUi.Picture("Shade", canvas, Middle, Vector2.zero, null, 1f);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;

        float scale = pixelScale * 1.25f;
        var panel = WoodUi.Board("Results", canvas, Middle, panelBoard, 7, 5, scale);
        const float dropTime = 0.5f, shakeTime = 0.7f;
        for (float t = 0f; t < dropTime + shakeTime; t += Time.deltaTime)
        {
            float left = Mathf.Clamp01(1f - t / dropTime);
            float shake = t > dropTime ? WoodUi.Shake(t - dropTime, shakeTime) : 0f;
            shade.color = new Color(0.08f, 0.08f, 0.14f, 0.6f * (1f - left));
            panel.anchoredPosition = new Vector2(0f, 1100f * left * left + shake * 14f);
            panel.localRotation = Quaternion.Euler(0f, 0f, shake * 2f);
            yield return null;
        }
        panel.anchoredPosition = Vector2.zero;
        panel.localRotation = Quaternion.identity;

        var pause = new WaitForSeconds(0.35f);
        AddLine(panel, scale, 26f, won ? "Level complete" : "Game over", 0.5f, Color.white, true);
        yield return pause;
        if (!won)
        {
            AddLine(panel, scale, 47f, $"You reached wave {wave} of {totalWaves}", 0.5f, WoodUi.Cream);
            yield return pause;
        }
        AddRow(panel, scale, 62f, $"Hits taken: {score.Hits}", won, score.HitPoints);
        yield return pause;
        AddRow(panel, scale, 75f, $"Golden skulls: {score.Skulls}", won, score.SkullPoints);
        yield return pause;
        AddRow(panel, scale, 88f, $"Time: {score.TimeText}", won, score.TimePoints);
        yield return pause;
        if (won)
        {
            AddLine(panel, scale, 106f, $"Score {score.Total}", 0.5f, Color.white, true);
            yield return pause;
            AddLine(panel, scale, 121f, $"Rank {score.Rank}", 0.5f, Color.white, true);
            yield return pause;
        }
        AddLine(panel, scale, 138f, "Press R to play again", 0.5f, WoodUi.Gold);
        canRestart = true;
    }

    static void AddRow(RectTransform panel, float scale, float y, string label, bool showPoints, int points)
    {
        AddLine(panel, scale, y, label, showPoints ? 0f : 0.5f, WoodUi.Cream);
        if (showPoints) AddLine(panel, scale, y, $"+{points}", 1f, WoodUi.Gold);
    }

    // y: levhanın üstünden sprite pikseli cinsinden uzaklık.
    static void AddLine(RectTransform panel, float scale, float y, string content, float alignment, Color color, bool big = false)
    {
        var size = new Vector2(panel.sizeDelta.x - 48f * scale, 14f * scale);
        WoodUi.Text(content, panel, new Vector2(0.5f, 1f), new Vector2(0f, -y * scale), size, scale, alignment, color,
            big ? Color.clear : WoodUi.Ink, big);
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

        // Üst ortada dalga şeridi.
        float tile = WoodUi.Tile * pixelScale;
        var top = new Vector2(0.5f, 1f);
        for (int i = 0; i < ribbon.Length; i++)
            WoodUi.Picture("Ribbon", canvas, top, new Vector2((i - (ribbon.Length - 1) / 2f) * tile, -64f), ribbon[i], pixelScale);
        waveText = WoodUi.Text("", canvas, top, new Vector2(0f, -64f + pixelScale * 1.5f), new Vector2(tile * 3f, tile), pixelScale, 0.5f, WoodUi.Ink);

        // Sağ üstte kafatası ve süre levhası.
        var stats = WoodUi.Board("Stats", canvas, Vector2.one, panelBoard, 4, 1, pixelScale);
        stats.anchoredPosition = new Vector2(-stats.sizeDelta.x / 2f - 4f, -stats.sizeDelta.y / 2f - 8f);
        var textArea = new Vector2(stats.sizeDelta.x - 40f * pixelScale, tile);
        skullText = WoodUi.Text("", stats, Middle, Vector2.zero, textArea, pixelScale, 0f, WoodUi.Gold, WoodUi.Ink);
        timeText = WoodUi.Text("", stats, Middle, Vector2.zero, textArea, pixelScale, 1f, WoodUi.Cream, WoodUi.Ink);
        stats.gameObject.SetActive(showScoreUi);
    }
}
