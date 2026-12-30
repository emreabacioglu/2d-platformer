using UnityEngine;

/// <summary>
/// Sprite karelerini sırayla, döngü halinde oynatır (mum alevi gibi süsler için). Animator gerektirmez.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class SpriteLoop : MonoBehaviour
{
    [Tooltip("Sırayla gösterilecek kareler")]
    public Sprite[] frames;
    [Tooltip("Bir karenin ekranda kalma süresi (saniye)")]
    public float frameTime = 0.1f;
    [Tooltip("Rastgele bir kareden başlar: yan yana duran süsler aynı anda kıpırdamaz")]
    public bool randomStart = true;

    SpriteRenderer sr;
    int index;
    float timer;

    void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
        if (randomStart && frames != null && frames.Length > 0)
        {
            index = Random.Range(0, frames.Length);
            timer = Random.Range(0f, frameTime);
        }
        if (frames != null && frames.Length > 0) sr.sprite = frames[index];
    }

    void Update()
    {
        if (frames == null || frames.Length == 0 || frameTime <= 0f) return;
        timer += Time.deltaTime;
        if (timer < frameTime) return;
        while (timer >= frameTime)
        {
            timer -= frameTime;
            index = (index + 1) % frames.Length;
        }
        sr.sprite = frames[index];
    }
}
