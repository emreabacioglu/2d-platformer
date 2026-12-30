using UnityEngine;

/// <summary>
/// Vuruş anında oyunu çok kısa süre dondurur. İlk kullanımda kendini oluşturur, sahneye eklemek gerekmez.
/// Sahne değişse de yok olmaz; böylece oyun donmuş halde kalmaz.
/// </summary>
public class HitStop : MonoBehaviour
{
    static HitStop instance;
    float endTime;

    public static void Play(float duration)
    {
        if (duration <= 0f) return;
        if (instance == null)
        {
            instance = new GameObject("Hit Stop").AddComponent<HitStop>();
            DontDestroyOnLoad(instance.gameObject);
        }
        instance.endTime = Time.realtimeSinceStartup + duration;
        instance.enabled = true;
        Time.timeScale = 0f;
    }

    void Update()
    {
        if (Time.realtimeSinceStartup >= endTime) enabled = false;
    }

    void OnDisable() => Time.timeScale = 1f;
}
