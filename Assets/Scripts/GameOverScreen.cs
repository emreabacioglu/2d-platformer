using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Oyuncu bir odada ölünce ekran kararır, büyük "Game over" yazısı çıkar ve oyun ana menüye döner.
/// Koşu sıfırlanır: sonraki oyun Room1'den tam canla başlar. Kendini kodla kurar, sahneye eklemek gerekmez.
/// </summary>
public class GameOverScreen : MonoBehaviour
{
    const float FadeTime = 0.6f;
    const float PopTime = 0.3f;
    const float HoldTime = 2.5f; // Enter'a basılmazsa yazının ekranda kalma süresi.
    const float TextScale = 14f;
    const string MenuScene = "MainMenu";

    static readonly Vector2 Middle = new Vector2(0.5f, 0.5f);

    public static void Play()
    {
        var screen = new GameObject("Game Over Screen").AddComponent<GameOverScreen>();
        screen.StartCoroutine(screen.Run());
    }

    IEnumerator Run()
    {
        GameAudio.FadeOut(FadeTime);
        var canvas = MainMenu.CreateCanvas("Game Over Canvas", transform, 90); // Yükleme ekranının (100) altında, oyun arayüzünün üstünde.
        var shade = WoodUi.Picture("Shade", canvas, Middle, Vector2.zero, null, 1f);
        shade.rectTransform.anchorMin = Vector2.zero;
        shade.rectTransform.anchorMax = Vector2.one;
        for (float t = 0f; t < FadeTime; t += Step())
        {
            shade.color = new Color(0.08f, 0.08f, 0.14f, t / FadeTime);
            yield return null;
        }
        shade.color = new Color(0.08f, 0.08f, 0.14f, 1f);

        // Yazı büyükten küçülerek yerine oturur.
        var title = WoodUi.Text("Game over", canvas, Middle, Vector2.zero, new Vector2(1600f, 200f), TextScale, 0.5f, Color.white, big: true);
        for (float t = 0f; t < PopTime; t += Step())
        {
            float left = 1f - t / PopTime;
            title.rectTransform.localScale = Vector3.one * (1f + left * left);
            title.color = new Color(1f, 1f, 1f, 1f - left);
            yield return null;
        }
        title.rectTransform.localScale = Vector3.one;
        title.color = Color.white;

        for (float t = 0f; t < HoldTime && !ConfirmPressed(); t += Step()) yield return null;

        RunState.Instance.Clear(); // Can, kalkan ve puan sıfırlanır; rekorlar ve zorluk PlayerPrefs'te kalır.
        var library = MenuArtLibrary.Load();
        if (library != null) LoadingScreen.Load(MenuScene, library.art);
        else SceneManager.LoadScene(MenuScene);
    }

    static float Step() => Mathf.Min(Time.unscaledDeltaTime, 0.05f);

    static bool ConfirmPressed()
    {
        var keyboard = Keyboard.current;
        var gamepad = Gamepad.current;
        return keyboard != null && (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)
            || gamepad != null && gamepad.buttonSouth.wasPressedThisFrame;
    }
}
