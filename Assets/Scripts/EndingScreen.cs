using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// Final sahnesi: ekran kararır, kaptan hazineyle adadan ayrılır, sonra levhada puan satır satır hesaplanır
/// ve en yüksek puanla karşılaştırılır. Onaylanınca ana menüye döner. Kendini kodla kurar, sahneye eklemek gerekmez.
/// </summary>
public class EndingScreen : MonoBehaviour
{
    const float FadeTime = 0.6f;
    const float PanelScale = 5f;
    const float PanelHiddenY = 1000f;
    const string MenuScene = "MainMenu";

    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);
    static readonly Vector2 Top = new Vector2(0.5f, 1f);

    MenuArtLibrary library;
    ScoreTracker score;
    PlayerHealth player;
    RectTransform canvas, panel;
    Image shade;
    PixelText totalText;
    AudioClip tick;
    int total;

    /// <summary>Görseller bulunamazsa hiçbir şey yapmadan false döner.</summary>
    public static bool Play(ScoreTracker score, PlayerHealth player)
    {
        var library = MenuArtLibrary.Load();
        if (library == null) return false;
        var ending = new GameObject("Ending Screen").AddComponent<EndingScreen>();
        ending.library = library;
        ending.score = score;
        ending.player = player;
        ending.StartCoroutine(ending.Run());
        return true;
    }

    IEnumerator Run()
    {
        score.SaveRoom();
        var controller = player.GetComponent<PlayerController>();
        if (controller != null) controller.SetControls(false); // Son hızıyla yürümeyi sürdürür.
        tick = GameAudio.Blip(520f, 760f, 0.08f);

        canvas = MainMenu.CreateCanvas("Ending Canvas", transform, 90); // Yükleme ekranının (100) altında, oyun arayüzünün üstünde.
        shade = WoodUi.Picture("Shade", canvas, Middle, Vector2.zero, null, 1f);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        yield return Fade(0f, 1f);
        player.GetComponent<Rigidbody2D>().simulated = false;

        // Tekne solda durur, levha sağa iner.
        float edge = MainMenu.ViewWidth / 2f;
        var ocean = MenuOcean.Create(canvas, library.art);
        var title = WoodUi.Text("Treasure found", canvas, Top, new Vector2(0f, -170f), new Vector2(1600f, 120f), 8f, 0.5f, Color.white, big: true);
        shade.transform.SetAsLastSibling();
        GameAudio.PlayAmbience(GameAudio.Waves());
        StartCoroutine(Fade(1f, 0f));
        yield return ocean.SailHome(new Vector2(-edge + 330f, 215f), library.treasure);
        Destroy(title.gameObject);

        yield return DropPanel(edge);
        yield return ShowScore();

        yield return new WaitUntil(ConfirmPressed);
        GameAudio.PlaySfx(tick);
        GameAudio.FadeOut(0.7f);
        RunState.Instance.Clear(); // Sonraki oyun tam canla ve sıfır puanla başlasın.
        LoadingScreen.Load(MenuScene, library.art);
    }

    IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < FadeTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            shade.color = new Color(0.08f, 0.08f, 0.14f, Mathf.Lerp(from, to, t / FadeTime));
            yield return null;
        }
        shade.color = new Color(0.08f, 0.08f, 0.14f, to);
    }

    IEnumerator DropPanel(float edge)
    {
        const float dropTime = 0.5f, shakeTime = 0.7f;
        panel = WoodUi.Board("Score Board", canvas, Middle, library.board, 7, 5, PanelScale);
        float x = edge - panel.sizeDelta.x / 2f - 30f;
        for (float t = 0f; t < dropTime + shakeTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f))
        {
            float left = Mathf.Clamp01(1f - t / dropTime);
            float shake = t > dropTime ? WoodUi.Shake(t - dropTime, shakeTime) : 0f;
            panel.anchoredPosition = new Vector2(x, PanelHiddenY * left * left + shake * 14f);
            panel.localRotation = Quaternion.Euler(0f, 0f, shake * 2f);
            yield return null;
        }
        panel.anchoredPosition = new Vector2(x, 0f);
        panel.localRotation = Quaternion.identity;
    }

    IEnumerator ShowScore()
    {
        var run = RunState.Instance;
        AddLine(26f, "Your score", 0.5f, Color.white, true);
        totalText = AddLine(90f, "0", 0.5f, Color.white, true);
        yield return Wait(0.4f);

        yield return AddRow(45f, $"Hits taken: {run.Hits}", score.HitPointsFor(run.Hits));
        yield return AddRow(57f, $"Golden skulls: {run.Skulls}", run.SkullPoints);
        yield return AddRow(69f, $"Time: {ScoreTracker.FormatTime(run.Elapsed)}", score.TimePointsFor(run.Elapsed));

        AddLine(106f, $"Rank {score.RankFor(total)}", 0.5f, Color.white, true);
        GameAudio.PlaySfx(tick);
        yield return Wait(0.5f);

        bool record = !run.Skipped && HighScore.Submit(total); // Dalgalar atlandıysa rekor kaydedilmez.
        AddLine(121f, record ? $"New high score! ({Difficulty.Name})" : $"High score ({Difficulty.Name}): {HighScore.Best}", 0.5f, record ? WoodUi.Gold : WoodUi.Cream);
        if (record) GameSounds.Play(GameSounds.Library?.chestAppear);
        yield return Wait(0.5f);
        AddLine(136f, "Press Enter for main menu", 0.5f, WoodUi.Gold);
    }

    // Satır yazılır, puanı toplama sayarak eklenir.
    IEnumerator AddRow(float y, string label, int points)
    {
        const float countTime = 0.5f;
        AddLine(y, label, 0f, WoodUi.Cream);
        AddLine(y, $"+{points}", 1f, WoodUi.Gold);
        GameAudio.PlaySfx(tick);
        for (float t = 0f; t < countTime; t += Time.unscaledDeltaTime)
        {
            totalText.Content = $"{total + Mathf.RoundToInt(points * t / countTime)}";
            yield return null;
        }
        total += points;
        totalText.Content = $"{total}";
        yield return Wait(0.3f);
    }

    static WaitForSecondsRealtime Wait(float seconds) => new WaitForSecondsRealtime(seconds);

    // y: levhanın üstünden sprite pikseli cinsinden uzaklık.
    PixelText AddLine(float y, string content, float alignment, Color color, bool big = false)
    {
        var size = new Vector2(panel.sizeDelta.x - 48f * PanelScale, 14f * PanelScale);
        return WoodUi.Text(content, panel, Top, new Vector2(0f, -y * PanelScale), size, PanelScale, alignment, color,
            big ? Color.clear : WoodUi.Ink, big);
    }

    static bool ConfirmPressed()
    {
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        return keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            || gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
    }
}
