using UnityEngine;

/// <summary>Toz karelerini bir kez oynatır, sonra kendini yok eder.</summary>
public class DustEffect : MonoBehaviour
{
    Sprite[] frames;
    float frameTime;
    float timer;
    SpriteRenderer sr;

    /// <param name="ground">Tozun oturacağı zemin noktası.</param>
    /// <param name="like">Toz bu sprite'ın hemen önünde, aynı katmanda çizilir.</param>
    public static void Play(Sprite[] frames, float frameTime, Vector2 ground, bool flipX, SpriteRenderer like)
    {
        if (frames == null || frames.Length == 0 || frames[0] == null || like == null) return;
        var dust = new GameObject("Dust").AddComponent<DustEffect>();
        dust.frames = frames;
        dust.frameTime = frameTime;
        dust.sr = dust.gameObject.AddComponent<SpriteRenderer>();
        dust.sr.sprite = frames[0];
        dust.sr.flipX = flipX;
        dust.sr.sharedMaterial = like.sharedMaterial;
        dust.sr.sortingLayerID = like.sortingLayerID;
        dust.sr.sortingOrder = like.sortingOrder + 1;
        // Karelerin alt kenarı zemine otursun.
        dust.transform.position = new Vector3(ground.x, ground.y - frames[0].bounds.min.y, like.transform.position.z);
    }

    void Update()
    {
        timer += Time.deltaTime;
        int index = (int)(timer / frameTime);
        if (index >= frames.Length) Destroy(gameObject);
        else sr.sprite = frames[index];
    }
}
