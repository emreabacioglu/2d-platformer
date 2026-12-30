using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// SoundLibrary'deki müziği ve efektleri GameAudio üzerinden çalar; böylece menüdeki ses ayarları bunları da etkiler.
/// Oyun başlarken kendini hazırlar, sahneye eklemek gerekmez.
/// </summary>
public static class GameSounds
{
    /// <summary>Ses listesi; SoundLibrary dosyası bulunamadıysa null.</summary>
    public static SoundLibrary Library { get; private set; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Init()
    {
        Library = Resources.Load<SoundLibrary>("SoundLibrary");
        if (Library == null) Debug.LogWarning("GameSounds: Assets/Resources/SoundLibrary bulunamadı, oyun sesleri çalmayacak.");
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    // Müzik yalnızca oyuncunun olduğu sahnelerde başlar; ana menü kendi müziğini yönetir.
    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (Library != null && Object.FindAnyObjectByType<PlayerController>() != null)
            GameAudio.PlayMusic(Library.music, Library.musicVolume);
    }

    public static void Play(SoundLibrary.Sound sound)
    {
        if (sound == null || sound.clips == null || sound.clips.Length == 0) return;
        GameAudio.PlaySfx(sound.clips[Random.Range(0, sound.clips.Length)], sound.volume);
    }
}
