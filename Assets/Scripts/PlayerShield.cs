using UnityEngine;

/// <summary>
/// Sandıktan çıkan kalkan: hazırken gelen ilk darbeyi engelleyip kırılır, RechargeTime saniye sonra yenilenir.
/// Kalkanın kendisi ve ne zaman yenileneceği RunState'te durur, böylece odalar arasında taşınır.
/// PlayerHealth ekler; sahneye elle eklemek gerekmez.
/// </summary>
public class PlayerShield : MonoBehaviour
{
    /// <summary>Kırıldıktan kaç saniye sonra yenilenir.</summary>
    public const float RechargeTime = 30f;

    static readonly Color Blue = new Color(0.45f, 0.85f, 1f);

    const float PopTime = 0.3f;

    RunState run;
    PlayerHealth player;
    Collider2D body;
    SpriteRenderer bubble;
    bool wasReady;
    float popTimer;

    public static Sprite Icon => Resources.Load<Sprite>("ShieldIcon");

    public bool Owned => run.HasShield;
    public bool IsReady => run.HasShield && Time.time >= run.ShieldReadyTime;
    public float SecondsLeft => Mathf.Max(0f, run.ShieldReadyTime - Time.time);

    void Awake()
    {
        run = RunState.Instance;
        player = GetComponent<PlayerHealth>();
        body = GetComponent<Collider2D>();

        // Oyuncunun yönü ya da boyutu değişince etkilenmesin diye oyuncunun çocuğu değildir.
        bubble = new GameObject("Shield Bubble").AddComponent<SpriteRenderer>();
        bubble.sprite = Resources.Load<Sprite>("ShieldBubble");
        bubble.sortingOrder = 4;
        bubble.enabled = false;

        wasReady = IsReady;
        ShieldHud.Create(this);
    }

    void OnDestroy()
    {
        if (bubble != null) Destroy(bubble.gameObject);
    }

    /// <summary>Kalkan hazırsa darbeyi engeller, kırılır ve true döner.</summary>
    public bool TryBlock()
    {
        if (!IsReady) return false;
        run.UseShield(RechargeTime);
        wasReady = false;
        GameSounds.Play(GameSounds.Library?.shieldBreak);
        EffectBurst.Play(Center, Blue, 28, 5f, 0.16f, radius: 0.5f);
        return true;
    }

    Vector3 Center => body != null ? body.bounds.center : transform.position;

    void LateUpdate()
    {
        bool ready = IsReady;
        if (ready && !wasReady)
        {
            popTimer = PopTime;
            GameSounds.Play(GameSounds.Library?.shieldReady);
            EffectBurst.Play(Center, Blue, 16, 2f, gravity: 0f, radius: 0.5f);
            if (!player.IsDead) ScreenGlow.Play(ScreenGlow.Shield, transform);
        }
        wasReady = ready;

        bubble.enabled = ready && !player.IsDead;
        if (!bubble.enabled) return;
        popTimer = Mathf.Max(0f, popTimer - Time.deltaTime);
        float pulse = Mathf.Sin(Time.time * 3f);
        bubble.transform.position = Center;
        bubble.transform.localScale = Vector3.one * (1f + pulse * 0.02f + 0.5f * popTimer / PopTime);
        bubble.color = new Color(1f, 1f, 1f, 0.7f + pulse * 0.1f);
    }
}
