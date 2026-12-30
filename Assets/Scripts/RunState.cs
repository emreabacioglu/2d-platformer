using UnityEngine;

/// <summary>
/// Oyun boyunca (sahne değişse de) yaşayan tek nesne. Oyuncunun canını, en yüksek canını ve kalkanını taşır.
/// İlk erişildiğinde kendini oluşturur; sahneye eklemek gerekmez.
/// Değerler static değil, nesnenin alanlarında tutulur: domain reload kapalıyken Play'den çıkınca nesne yok olur
/// ve sonraki Play temiz başlar.
/// </summary>
public class RunState : MonoBehaviour
{
    static RunState instance;

    public static RunState Instance
    {
        get
        {
            if (instance == null)
            {
                var go = new GameObject("Run State");
                instance = go.AddComponent<RunState>();
                DontDestroyOnLoad(go);
            }
            return instance;
        }
    }

    public bool HasHealth { get; private set; }
    public int MaxHealth { get; private set; }
    public int CurrentHealth { get; private set; }
    public bool HasShield { get; private set; }
    /// <summary>Kırılan kalkanın yenileneceği an (Time.time); geçmişteyse kalkan hazırdır.</summary>
    public float ShieldReadyTime { get; private set; }

    // Oda oda biriken koşu toplamları; final ekranındaki puan bunlardan hesaplanır.
    public int Hits { get; private set; }
    public int Skulls { get; private set; }
    public int SkullPoints { get; private set; }
    public float Elapsed { get; private set; }
    /// <summary>Bu koşuda dalgalar tuşla atlandı; puanı rekor sayılmaz.</summary>
    public bool Skipped { get; private set; }

    void Awake()
    {
        if (instance != null && instance != this) { Destroy(gameObject); return; }
        instance = this;
    }

    /// <summary>Koşunun ilk sahnesinde değerleri oyuncudan alır.</summary>
    public void InitHealth(int max, int current) => SaveHealth(max, current);

    /// <summary>Sahneden çıkarken o anki değerleri kaydeder.</summary>
    public void SaveHealth(int max, int current)
    {
        MaxHealth = Mathf.Max(1, max);
        CurrentHealth = Mathf.Clamp(current, 1, MaxHealth);
        HasHealth = true;
    }

    /// <summary>Bir odanın (ya da ölümle biten bir denemenin) sayılarını koşunun toplamına ekler.</summary>
    public void AddScore(int hits, int skulls, int skullPoints, float elapsed)
    {
        Hits += hits;
        Skulls += skulls;
        SkullPoints += skullPoints;
        Elapsed += elapsed;
    }

    public void MarkSkipped() => Skipped = true;

    /// <summary>Kalkanı kazandırır; hazır başlar.</summary>
    public void GainShield()
    {
        HasShield = true;
        ShieldReadyTime = 0f;
    }

    /// <summary>Kalkan kırıldı; verilen saniye sonra yenilenir.</summary>
    public void UseShield(float rechargeTime) => ShieldReadyTime = Time.time + rechargeTime;

    /// <summary>Yeni oyun için kaydı siler.</summary>
    public void Clear()
    {
        HasHealth = false;
        MaxHealth = 0;
        CurrentHealth = 0;
        HasShield = false;
        ShieldReadyTime = 0f;
        Hits = Skulls = SkullPoints = 0;
        Elapsed = 0f;
        Skipped = false;
    }
}
