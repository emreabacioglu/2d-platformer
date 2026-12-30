using System.Collections;
using UnityEngine;

/// <summary>
/// Müzik ve efekt sesleri için tek giriş noktası. Ses düzeyleri PlayerPrefs'te saklanır ve sahneler arasında korunur.
/// Oyundaki sesler de buradan çalınmalı ki ayarlardaki sürgüler onları etkilesin:
/// GameAudio.PlaySfx(klip) ve GameAudio.PlayMusic(klip).
/// </summary>
public static class GameAudio
{
    const string MusicKey = "MusicVolume", SfxKey = "SfxVolume";
    const float DefaultVolume = 0.8f;
    const int Rate = 22050;

    class Host : MonoBehaviour { }

    static Host host;
    static AudioSource music, sfx, ambience;
    static float musicFade = 1f, ambienceFade = 1f, clipVolume = 1f;
    static Coroutine musicRoutine, ambienceRoutine;

    public static float MusicVolume
    {
        get => PlayerPrefs.GetFloat(MusicKey, DefaultVolume);
        set { PlayerPrefs.SetFloat(MusicKey, Mathf.Clamp01(value)); Apply(); }
    }

    public static float SfxVolume
    {
        get => PlayerPrefs.GetFloat(SfxKey, DefaultVolume);
        set { PlayerPrefs.SetFloat(SfxKey, Mathf.Clamp01(value)); Apply(); }
    }

    public static void Save() => PlayerPrefs.Save();

    public static void PlaySfx(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        Prepare();
        sfx.PlayOneShot(clip, volume);
    }

    /// <summary>Döngüde çalar. Aynı müzik zaten çalıyorsa baştan başlatmaz.</summary>
    /// <param name="volume">Bu müziğin kendi seviyesi; ayarlardaki sürgüyle çarpılır.</param>
    public static void PlayMusic(AudioClip clip, float volume = 1f)
    {
        if (clip == null) return;
        Prepare();
        if (musicRoutine != null) host.StopCoroutine(musicRoutine);
        musicRoutine = null;
        musicFade = 1f;
        clipVolume = volume;
        Apply();
        if (music.clip == clip && music.isPlaying) return;
        music.clip = clip;
        music.Play();
    }

    /// <summary>Döngüde çalan ortam sesi (deniz gibi); efekt sürgüsüne bağlıdır.</summary>
    public static void PlayAmbience(AudioClip clip)
    {
        if (clip == null) return;
        Prepare();
        if (ambienceRoutine != null) host.StopCoroutine(ambienceRoutine);
        ambienceRoutine = null;
        ambienceFade = 1f;
        Apply();
        ambience.clip = clip;
        ambience.Play();
    }

    /// <summary>Müziği ve ortam sesini kısarak durdurur.</summary>
    public static void FadeOut(float duration)
    {
        if (host == null) return;
        if (musicRoutine != null) host.StopCoroutine(musicRoutine);
        if (ambienceRoutine != null) host.StopCoroutine(ambienceRoutine);
        musicRoutine = host.StartCoroutine(Fade(music, duration, value => musicFade = value));
        ambienceRoutine = host.StartCoroutine(Fade(ambience, duration, value => ambienceFade = value));
    }

    static IEnumerator Fade(AudioSource source, float duration, System.Action<float> set)
    {
        for (float t = 0f; t < duration; t += Time.unscaledDeltaTime)
        {
            set(1f - t / duration);
            Apply();
            yield return null;
        }
        source.Stop();
    }

    static void Prepare()
    {
        if (host != null) return;
        var go = new GameObject("Game Audio");
        Object.DontDestroyOnLoad(go);
        host = go.AddComponent<Host>();
        music = AddSource(go, true);
        ambience = AddSource(go, true);
        sfx = AddSource(go, false);
        musicFade = ambienceFade = 1f;
        musicRoutine = ambienceRoutine = null;
        Apply();
    }

    static AudioSource AddSource(GameObject go, bool loop)
    {
        var source = go.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = loop;
        source.spatialBlend = 0f;
        return source;
    }

    static void Apply()
    {
        if (host == null) return;
        // Kulak sesi doğrusal algılamaz; karesi sürgüyü daha doğal hissettirir.
        float effects = SfxVolume * SfxVolume;
        music.volume = MusicVolume * MusicVolume * musicFade * clipVolume;
        ambience.volume = effects * ambienceFade;
        sfx.volume = effects;
    }

    // ---- Ses dosyası atanmadığında kullanılan basit sesler ----

    /// <summary>Perdesi kayan kısa bir retro "bip".</summary>
    public static AudioClip Blip(float fromPitch, float toPitch, float length)
    {
        var data = new float[Mathf.CeilToInt(Rate * length)];
        float phase = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)data.Length;
            phase += Mathf.Lerp(fromPitch, toPitch, t) / Rate;
            float wave = Mathf.PingPong(phase * 4f, 2f) - 1f; // Üçgen dalga
            data[i] = wave * (1f - t) * (1f - t) * Mathf.Clamp01(i / 60f) * 0.4f;
        }
        return MakeClip("Blip", data);
    }

    /// <summary>Kabarıp çekilen dalga hışırtısı. Başı ve sonu sessiz olduğu için döngüde çıtlamaz.</summary>
    public static AudioClip Waves()
    {
        const int seconds = 12;
        var data = new float[Rate * seconds];
        var random = new System.Random(7);
        float smooth = 0f;
        for (int i = 0; i < data.Length; i++)
        {
            float t = i / (float)Rate;
            float swell = Mathf.Sin(Mathf.PI * t / 6f);
            swell *= swell;
            float noise = (float)random.NextDouble() * 2f - 1f;
            smooth += (noise - smooth) * Mathf.Lerp(0.03f, 0.14f, swell); // Dalga kabarırken ses parlaklaşır.
            data[i] = smooth * swell * 0.5f;
        }
        return MakeClip("Waves", data);
    }

    static AudioClip MakeClip(string name, float[] data)
    {
        var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
        clip.SetData(data, 0);
        return clip;
    }
}
