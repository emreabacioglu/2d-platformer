using UnityEngine;

/// <summary>Alınan darbeleri, toplanan kafataslarını ve süreyi sayar; bölüm sonu puanını hesaplar.</summary>
public class ScoreTracker : MonoBehaviour
{
    [Header("Darbe puanı")]
    public int noHitBonus = 1000;
    [Tooltip("Alınan her darbede bonustan düşülen puan")]
    public int penaltyPerHit = 100;

    [Header("Süre puanı")]
    [Tooltip("Bu saniyeden erken bitirilen her saniye puan kazandırır")]
    public float targetTime = 480f;
    public int pointsPerSecond = 5;

    [Header("Derece için gereken puanlar")]
    public int rankS = 3500;
    public int rankA = 2700;
    public int rankB = 1800;

    public int Hits { get; private set; }
    public int Skulls { get; private set; }
    public int SkullPoints { get; private set; }
    public float Elapsed { get; private set; }
    public bool Running { get; set; }

    public int HitPoints => Mathf.Max(0, noHitBonus - Hits * penaltyPerHit);
    public int TimePoints => Mathf.Max(0, Mathf.FloorToInt(targetTime - Elapsed) * pointsPerSecond);
    public int Total => HitPoints + SkullPoints + TimePoints;
    public string Rank => Total >= rankS ? "S" : Total >= rankA ? "A" : Total >= rankB ? "B" : "C";
    public string TimeText => $"{(int)Elapsed / 60}:{(int)Elapsed % 60:00}";

    PlayerHealth player;

    void Awake() => player = FindAnyObjectByType<PlayerHealth>();

    void OnEnable()
    {
        Collectible.Collected += OnCollected;
        if (player != null) player.Damaged += OnDamaged;
    }

    void OnDisable()
    {
        Collectible.Collected -= OnCollected;
        if (player != null) player.Damaged -= OnDamaged;
    }

    void Update()
    {
        if (Running) Elapsed += Time.deltaTime;
    }

    void OnDamaged()
    {
        if (Running) Hits++;
    }

    void OnCollected(Collectible collectible)
    {
        Skulls++;
        SkullPoints += collectible.value;
    }
}
