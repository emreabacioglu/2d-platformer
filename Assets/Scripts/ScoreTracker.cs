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

    public int HitPoints => HitPointsFor(Hits);
    public int TimePoints => TimePointsFor(Elapsed);
    public int Total => HitPoints + SkullPoints + TimePoints;
    public string Rank => RankFor(Total);
    public string TimeText => FormatTime(Elapsed);

    public int HitPointsFor(int hits) => Mathf.Max(0, noHitBonus - hits * penaltyPerHit);
    public int TimePointsFor(float seconds) => Mathf.Max(0, Mathf.FloorToInt(targetTime - seconds) * pointsPerSecond);
    public string RankFor(int total) => total >= rankS ? "S" : total >= rankA ? "A" : total >= rankB ? "B" : "C";
    public static string FormatTime(float seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

    /// <summary>Oda bitip oyuncu çıkarken sayılanları koşunun toplamına ekler.</summary>
    public void SaveRoom() => RunState.Instance.AddScore(Hits, Skulls, SkullPoints, Elapsed);

    /// <summary>
    /// Oyuncu ölüp oda baştan başlarken çağrılır. Darbeler ve süre toplama eklenir ki ölmek puan kazandırmasın;
    /// kafatasları eklenmez, çünkü odada yeniden çıkarlar.
    /// </summary>
    public void SaveFailedAttempt() => RunState.Instance.AddScore(Hits, 0, 0, Elapsed);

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
