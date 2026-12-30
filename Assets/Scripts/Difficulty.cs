using UnityEngine;

/// <summary>Ana menüde seçilen zorluk. PlayerPrefs'te saklanır, oyun kapansa da kalır; hiç seçilmediyse zordur.</summary>
public static class Difficulty
{
    const string Key = "EasyMode";

    public static bool IsEasy
    {
        get => PlayerPrefs.GetInt(Key, 0) == 1;
        set { PlayerPrefs.SetInt(Key, value ? 1 : 0); PlayerPrefs.Save(); }
    }

    public static string Name => IsEasy ? "Easy" : "Hard";
}
