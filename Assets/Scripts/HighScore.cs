using UnityEngine;

/// <summary>Seçili zorluğun en yüksek puanı; kolay ve zor ayrı tutulur. PlayerPrefs'te saklanır, oyun kapansa da kalır.</summary>
public static class HighScore
{
    // Zorluk seçimi yokken yapılan rekorlar 7 canlı düşmanlarlaydı; o yüzden eski kayıt zor moda aittir.
    static string Key => Difficulty.IsEasy ? "HighScoreEasy" : "HighScore";

    public static int Best => PlayerPrefs.GetInt(Key, 0);

    /// <summary>Puan rekoru geçtiyse kaydeder ve true döner.</summary>
    public static bool Submit(int score)
    {
        if (score <= Best) return false;
        PlayerPrefs.SetInt(Key, score);
        PlayerPrefs.Save();
        return true;
    }
}
