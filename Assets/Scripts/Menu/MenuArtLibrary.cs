using UnityEngine;

/// <summary>
/// Menü görsellerinin ana menü dışında da (oda geçişleri, final sahnesi) kullanılabilen kopyası.
/// Dosyası: Assets/Resources/MenuArt.
/// </summary>
[CreateAssetMenu(fileName = "MenuArt", menuName = "Menu Art Library")]
public class MenuArtLibrary : ScriptableObject
{
    public MenuArt art;

    [Tooltip("Seçili menü düğmesinin yanında dönen işaretin kareleri")]
    public Sprite[] marker;

    [Header("Final sahnesi")]
    [Tooltip("Levha parçaları 1-12")]
    public Sprite[] board;
    [Tooltip("Teknedeki hazine sandığı")]
    public Sprite treasure;

    static MenuArtLibrary loaded;

    /// <summary>Dosya bulunamazsa hata yazar ve null döner.</summary>
    public static MenuArtLibrary Load()
    {
        if (loaded == null) loaded = Resources.Load<MenuArtLibrary>("MenuArt");
        if (loaded == null) Debug.LogError("Assets/Resources/MenuArt bulunamadı.");
        return loaded;
    }
}
