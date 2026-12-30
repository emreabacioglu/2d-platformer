using System;
using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

/// <summary>
/// Ana menü. Arayüzü ve arka planı sahne açılınca kodla kurar; MainMenu sahnesinde bu bileşenden ve kameradan başka bir şey gerekmez.
/// </summary>
public class MainMenu : MonoBehaviour
{
    [Tooltip("Tabelada yazan oyun adı (yalnızca harf ve rakam)")]
    public string title = "Treasure Island";
    [Tooltip("Zorluk seçilince yüklenen sahne (Assets/Scenes içindeki adı)")]
    public string levelScene = "Level1";

    [Header("Sesler (boş bırakılan efektler kodla üretilir, boş müzik çalmaz)")]
    public AudioClip music;
    public AudioClip oceanSound;
    public AudioClip selectSound;
    public AudioClip clickSound;

    [Header("Arka plan")]
    public MenuArt art;

    [Header("Wood and Paper UI parçaları")]
    [Tooltip("Levha parçaları 1-12")]
    public Sprite[] board;
    [Tooltip("Sol, orta, sağ")]
    public Sprite[] button;
    public Sprite[] buttonSelected;
    public Sprite[] sliderTrack;
    public Sprite sliderHandle;

    const float ButtonX = 320f; // Düğmelerin merkezinin ekranın sol kenarından uzaklığı.
    const float HiddenX = -340f;
    const float TitleY = -130f, TitleHiddenY = 160f;
    const float PanelHiddenY = 1000f;

    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
    static readonly Vector2 Top = new Vector2(0.5f, 1f);
    static readonly Vector2 Left = new Vector2(0f, 0.5f);

    RectTransform canvas, sign, panel;
    CanvasGroup buttonGroup, difficultyGroup, panelGroup;
    MenuButton[] buttons, difficultyButtons;
    Slider musicSlider, sfxSlider;
    PixelText musicLabel, sfxLabel;
    Image shade;
    MenuOcean ocean;
    GameObject lastSelected;
    float nextSliderSound;
    bool optionsOpen, difficultyOpen, busy, muteSelect;

    void Start()
    {
        if (oceanSound == null) oceanSound = GameAudio.Waves();
        if (selectSound == null) selectSound = GameAudio.Blip(520f, 640f, 0.06f);
        if (clickSound == null) clickSound = GameAudio.Blip(420f, 880f, 0.14f);

        canvas = CreateCanvas("Menu Canvas", transform, 0);
        canvas.gameObject.AddComponent<GraphicRaycaster>();
        if (EventSystem.current == null)
            new GameObject("Event System", typeof(EventSystem), typeof(InputSystemUIInputModule)).transform.SetParent(transform, false);

        ocean = MenuOcean.Create(canvas, art);
        BuildMenu();
        BuildOptions();

        GameAudio.PlayMusic(music);
        GameAudio.PlayAmbience(oceanSound);
        MenuButton.Selected += OnButtonSelected;
        StartCoroutine(Intro());
    }

    void OnDestroy()
    {
        MenuButton.Selected -= OnButtonSelected;
        GameAudio.Save();
    }

    void Update()
    {
        // Boş yere tıklanınca seçim kaybolmasın; klavye ve gamepad hep çalışsın.
        var events = EventSystem.current;
        if (events != null)
        {
            if (events.currentSelectedGameObject != null) lastSelected = events.currentSelectedGameObject;
            else if (!busy && lastSelected != null) Select(lastSelected);

            var selected = events.currentSelectedGameObject;
            musicLabel.color = selected == musicSlider.gameObject ? WoodUi.Gold : WoodUi.Cream;
            sfxLabel.color = selected == sfxSlider.gameObject ? WoodUi.Gold : WoodUi.Cream;
        }

        bool back = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame
            || Gamepad.current != null && Gamepad.current.buttonEast.wasPressedThisFrame;
        if (back && optionsOpen) CloseOptions();
        else if (back && difficultyOpen) CloseDifficulty();
    }

    // ---- Akış ----

    IEnumerator Intro()
    {
        busy = true;
        yield return new WaitForSecondsRealtime(0.3f);
        StartCoroutine(Slide(sign, new Vector2(0f, TitleY), 0.55f, true));
        yield return new WaitForSecondsRealtime(0.35f);
        yield return SlideButtons(buttons, true);
        busy = false;
        SetActive(buttonGroup, true);
        Select(buttons[0].gameObject);
    }

    void OpenDifficulty()
    {
        if (busy) return;
        GameAudio.PlaySfx(clickSound);
        StartCoroutine(SwitchDifficulty(true));
    }

    void CloseDifficulty()
    {
        if (busy) return;
        GameAudio.PlaySfx(clickSound);
        StartCoroutine(SwitchDifficulty(false));
    }

    // Ana düğmelerle zorluk düğmeleri yer değiştirir.
    IEnumerator SwitchDifficulty(bool open)
    {
        busy = true;
        SetActive(buttonGroup, false);
        SetActive(difficultyGroup, false);
        yield return SlideButtons(open ? buttons : difficultyButtons, false);
        yield return SlideButtons(open ? difficultyButtons : buttons, true);
        difficultyOpen = open;
        busy = false;
        SetActive(open ? difficultyGroup : buttonGroup, true);
        // Son seçilen zorluk işaretli gelir.
        Select(open ? difficultyButtons[Difficulty.IsEasy ? 0 : 1].gameObject : buttons[0].gameObject);
    }

    void Play(bool easy)
    {
        if (busy) return;
        Difficulty.IsEasy = easy;
        GameAudio.PlaySfx(clickSound);
        StartCoroutine(Depart());
    }

    IEnumerator Depart()
    {
        busy = true;
        SetActive(difficultyGroup, false);
        StartCoroutine(SlideButtons(difficultyButtons, false));
        StartCoroutine(Slide(sign, new Vector2(0f, TitleHiddenY), 0.45f, false));
        yield return ocean.Sail();
        GameAudio.FadeOut(1.2f);
        LoadingScreen.Load(levelScene, art);
    }

    void OpenOptions()
    {
        if (busy) return;
        GameAudio.PlaySfx(clickSound);
        StartCoroutine(SwitchOptions(true));
    }

    void CloseOptions()
    {
        if (busy) return;
        GameAudio.PlaySfx(clickSound);
        GameAudio.Save();
        StartCoroutine(SwitchOptions(false));
    }

    IEnumerator SwitchOptions(bool open)
    {
        busy = true;
        SetActive(buttonGroup, false);
        SetActive(panelGroup, false);
        StartCoroutine(FadeShade(open ? 0.45f : 0f, 0.4f));
        if (open)
        {
            StartCoroutine(Slide(sign, new Vector2(0f, TitleHiddenY), 0.35f, false));
            yield return SlideButtons(buttons, false);
            yield return Slide(panel, Vector2.zero, 0.45f, true);
        }
        else
        {
            yield return Slide(panel, new Vector2(0f, PanelHiddenY), 0.35f, false);
            StartCoroutine(Slide(sign, new Vector2(0f, TitleY), 0.45f, true));
            yield return SlideButtons(buttons, true);
        }
        optionsOpen = open;
        busy = false;
        SetActive(open ? panelGroup : buttonGroup, true);
        Select(open ? musicSlider.gameObject : buttons[1].gameObject);
    }

    void Quit()
    {
        if (busy) return;
        GameAudio.Save();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // Kodla yapılan seçimler ses çıkarmaz.
    void Select(GameObject target)
    {
        if (EventSystem.current == null) return;
        muteSelect = true;
        EventSystem.current.SetSelectedGameObject(target);
        muteSelect = false;
    }

    void OnButtonSelected()
    {
        if (!muteSelect && !busy) GameAudio.PlaySfx(selectSound, 0.7f);
    }

    static void SetActive(CanvasGroup group, bool active) => group.interactable = group.blocksRaycasts = active;

    // ---- Animasyon ----

    IEnumerator SlideButtons(MenuButton[] buttons, bool show)
    {
        for (int i = 0; i < buttons.Length; i++)
        {
            var target = new Vector2(show ? ButtonX : HiddenX, buttons[i].Rect.anchoredPosition.y);
            var slide = Slide(buttons[i].Rect, target, show ? 0.4f : 0.3f, false);
            if (i == buttons.Length - 1) yield return slide;
            else
            {
                StartCoroutine(slide);
                yield return new WaitForSecondsRealtime(0.08f);
            }
        }
    }

    // shake: yerine otururken tahta levha gibi sallanır.
    static IEnumerator Slide(RectTransform rect, Vector2 to, float duration, bool shake)
    {
        const float shakeTime = 0.6f;
        Vector2 from = rect.anchoredPosition;
        float end = duration + (shake ? shakeTime : 0f);
        for (float t = 0f; t < end; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            float left = Mathf.Clamp01(1f - t / duration);
            float swing = shake && t > duration ? WoodUi.Shake(t - duration, shakeTime) : 0f;
            rect.anchoredPosition = Vector2.Lerp(to, from, left * left * left) + new Vector2(0f, swing * 12f);
            rect.localRotation = Quaternion.Euler(0f, 0f, swing * 1.8f);
            yield return null;
        }
        rect.anchoredPosition = to;
        rect.localRotation = Quaternion.identity;
    }

    IEnumerator FadeShade(float to, float duration)
    {
        float from = shade.color.a;
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            shade.color = new Color(0.08f, 0.08f, 0.14f, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        shade.color = new Color(0.08f, 0.08f, 0.14f, to);
    }

    // ---- Kurulum ----

    public const float ViewHeight = 1080f;
    /// <summary>Ekranın tuval birimiyle genişliği. CanvasScaler ilk karede henüz çalışmadığı için tuvalin rect değeri yerine bu kullanılır.</summary>
    public static float ViewWidth => ViewHeight * Screen.width / Mathf.Max(1, Screen.height);

    /// <summary>1080 birim yüksekliğe göre ölçeklenen, ekranı kaplayan tuval.</summary>
    public static RectTransform CreateCanvas(string name, Transform parent, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        var component = go.AddComponent<Canvas>();
        component.renderMode = RenderMode.ScreenSpaceOverlay;
        component.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 1f;
        return (RectTransform)go.transform;
    }

    static RectTransform Layer(string name, Transform parent)
    {
        var rect = WoodUi.Rect(name, parent, Middle, Vector2.zero, Vector2.zero);
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        return rect;
    }

    void BuildMenu()
    {
        const float signScale = 6f;
        int columns = Mathf.Max(3, Mathf.CeilToInt((PixelText.Measure(title, true) + 30f) / WoodUi.Tile));
        sign = WoodUi.Board("Sign", canvas, Top, board, columns, 1, signScale);
        sign.anchoredPosition = new Vector2(0f, TitleHiddenY);
        WoodUi.Text(title, sign, Middle, Vector2.zero, sign.sizeDelta, signScale, 0.5f, Color.white, big: true);

        var layer = Layer("Buttons", canvas);
        buttonGroup = layer.gameObject.AddComponent<CanvasGroup>();
        SetActive(buttonGroup, false);
        buttons = new[]
        {
            AddButton(layer, 150f, "Play", OpenDifficulty),
            AddButton(layer, 42f, "Options", OpenOptions),
            AddButton(layer, -66f, "Quit", Quit)
        };

        layer = Layer("Difficulty Buttons", canvas);
        difficultyGroup = layer.gameObject.AddComponent<CanvasGroup>();
        SetActive(difficultyGroup, false);
        difficultyButtons = new[]
        {
            AddButton(layer, 150f, "Easy", () => Play(true)),
            AddButton(layer, 42f, "Hard", () => Play(false)),
            AddButton(layer, -66f, "Back", CloseDifficulty)
        };
    }

    MenuButton AddButton(Transform parent, float y, string text, Action onClick) =>
        MenuButton.Create(parent, Left, new Vector2(HiddenX, y), text, button, buttonSelected, 5, 6f, onClick);

    void BuildOptions()
    {
        shade = Layer("Shade", canvas).gameObject.AddComponent<Image>();
        shade.color = Color.clear;
        shade.raycastTarget = false;

        const float scale = 5f;
        panel = WoodUi.Board("Options", canvas, Middle, board, 6, 4, scale);
        panel.anchoredPosition = new Vector2(0f, PanelHiddenY);
        panelGroup = panel.gameObject.AddComponent<CanvasGroup>();
        SetActive(panelGroup, false);

        WoodUi.Text("Options", panel, Top, new Vector2(0f, -100f), new Vector2(800f, 80f), scale, 0.5f, Color.white, big: true);
        musicSlider = AddSlider("Music", -185f, scale, GameAudio.MusicVolume, value => GameAudio.MusicVolume = value, out musicLabel);
        sfxSlider = AddSlider("Sound effects", -330f, scale, GameAudio.SfxVolume, value =>
        {
            GameAudio.SfxVolume = value;
            // Yeni düzeyi duyur; sürüklerken üst üste binmesin.
            if (Time.unscaledTime < nextSliderSound) return;
            nextSliderSound = Time.unscaledTime + 0.1f;
            GameAudio.PlaySfx(selectSound);
        }, out sfxLabel);
        MenuButton.Create(panel, new Vector2(0.5f, 0f), new Vector2(0f, 110f), "Back", button, buttonSelected, 4, scale, CloseOptions);
    }

    Slider AddSlider(string text, float y, float scale, float value, Action<float> onChange, out PixelText label)
    {
        const int columns = 11, piece = 12;
        float size = piece * scale;
        float width = columns * size;
        var textArea = new Vector2(width, 40f);
        label = WoodUi.Text(text, panel, Top, new Vector2(0f, y), textArea, scale, 0f, WoodUi.Cream, WoodUi.Ink);
        var percent = WoodUi.Text("", panel, Top, new Vector2(0f, y), textArea, scale, 1f, WoodUi.Gold, WoodUi.Ink);

        var rect = WoodUi.Rect(text + " Slider", panel, Top, new Vector2(0f, y - 60f), new Vector2(width, size));
        rect.gameObject.AddComponent<Image>().color = Color.clear; // Tıklama alanı
        for (int i = 0; i < columns; i++)
            WoodUi.Picture("Track", rect, Left, new Vector2((i + 0.5f) * size, 0f),
                sliderTrack[i == 0 ? 0 : i == columns - 1 ? 2 : 1], scale);

        // Rayın içindeki oluk iki piksel yüksekliğindedir.
        float inner = width - size;
        var fillArea = WoodUi.Rect("Fill Area", rect, Middle, Vector2.zero, new Vector2(inner, 2f * scale));
        var fill = WoodUi.Picture("Fill", fillArea, Middle, Vector2.zero, null, 1f);
        fill.color = WoodUi.Gold;
        var handleArea = WoodUi.Rect("Handle Area", rect, Middle, Vector2.zero, new Vector2(inner, size));
        var handle = WoodUi.Picture("Handle", handleArea, Middle, Vector2.zero, sliderHandle, scale);
        handle.rectTransform.sizeDelta = new Vector2(size, 0f); // Yüksekliği alanından alır.

        var slider = rect.gameObject.AddComponent<Slider>();
        slider.transition = Selectable.Transition.None;
        slider.fillRect = fill.rectTransform;
        slider.handleRect = handle.rectTransform;
        slider.value = value;
        percent.Content = $"{Mathf.RoundToInt(value * 100f)}";
        slider.onValueChanged.AddListener(v =>
        {
            percent.Content = $"{Mathf.RoundToInt(v * 100f)}";
            onChange(v);
        });
        return slider;
    }
}
