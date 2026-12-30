using UnityEngine;

/// <summary>
/// Müziği ve ses efektlerini çalar. Oyun başlarken kendini oluşturur, sahneye eklemek gerekmez.
/// Sahne değişince yok olmaz, böylece müzik kesilmez.
/// </summary>
public class GameAudio : MonoBehaviour
{
    static GameAudio instance;

    SoundLibrary library;
    AudioSource music;
    AudioSource effects;

    /// <summary>Ses listesi; SoundLibrary dosyası bulunamadıysa null.</summary>
    public static SoundLibrary Library => instance != null ? instance.library : null;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var library = Resources.Load<SoundLibrary>("SoundLibrary");
        if (library == null)
        {
            Debug.LogWarning("GameAudio: Assets/Resources/SoundLibrary bulunamadı, oyun sessiz çalışacak.");
            return;
        }

        var go = new GameObject("Game Audio");
        DontDestroyOnLoad(go);
        instance = go.AddComponent<GameAudio>();
        instance.library = library;
        instance.effects = go.AddComponent<AudioSource>();
        instance.effects.playOnAwake = false;
        instance.music = go.AddComponent<AudioSource>();
        instance.music.clip = library.music;
        instance.music.loop = true;
        instance.music.volume = library.musicVolume;
        instance.music.Play();
    }

    // Oyun çalışırken Inspector'dan değiştirilen müzik seviyesi hemen duyulsun.
    void Update() => music.volume = library.musicVolume;

    public static void Play(SoundLibrary.Sound sound)
    {
        if (instance == null || sound == null || sound.clips == null || sound.clips.Length == 0) return;
        var clip = sound.clips[Random.Range(0, sound.clips.Length)];
        if (clip != null) instance.effects.PlayOneShot(clip, sound.volume);
    }
}
