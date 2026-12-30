using UnityEngine;

/// <summary>
/// Oyuncunun ayaklarından çıkan toz efektlerinin kareleri. Dosyası: Assets/Resources/DustLibrary.
/// </summary>
[CreateAssetMenu(fileName = "DustLibrary", menuName = "Dust Library")]
public class DustLibrary : ScriptableObject
{
    public Sprite[] jump;
    public Sprite[] land;
    [Tooltip("Koşarken ve dönerken çıkar. Sağa giden oyuncu için çizilmiştir; sola giderken aynalanır")]
    public Sprite[] turn;
    [Tooltip("Bir karenin ekranda kalma süresi (saniye)")]
    [Min(0.01f)] public float frameTime = 0.06f;

    static DustLibrary loaded;

    /// <summary>Dosya bulunamazsa uyarı yazar ve null döner.</summary>
    public static DustLibrary Load()
    {
        if (loaded == null) loaded = Resources.Load<DustLibrary>("DustLibrary");
        if (loaded == null) Debug.LogWarning("Assets/Resources/DustLibrary bulunamadı, toz efektleri görünmeyecek.");
        return loaded;
    }
}
