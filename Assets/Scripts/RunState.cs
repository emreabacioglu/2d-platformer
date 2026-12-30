using UnityEngine;

/// <summary>
/// Oyun boyunca (sahne değişse de) yaşayan tek nesne. Oyuncunun canını ve en yüksek canını taşır.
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

    /// <summary>Yeni oyun için kaydı siler.</summary>
    public void Clear()
    {
        HasHealth = false;
        MaxHealth = 0;
        CurrentHealth = 0;
    }
}
