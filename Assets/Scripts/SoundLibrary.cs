using System;
using UnityEngine;

/// <summary>
/// Oyundaki seslerin listesi. Assets/Resources/SoundLibrary dosyasını seçip Inspector'dan
/// sesleri değiştirebilir, ses seviyelerini ayarlayabilirsin.
/// </summary>
[CreateAssetMenu(fileName = "SoundLibrary", menuName = "Sound Library")]
public class SoundLibrary : ScriptableObject
{
    [Serializable]
    public class Sound
    {
        [Tooltip("Birden fazlaysa her seferinde rastgele biri çalar")]
        public AudioClip[] clips;
        [Range(0f, 1f)] public float volume = 0.6f;
    }

    [Header("Müzik")]
    public AudioClip music;
    [Range(0f, 1f)] public float musicVolume = 0.3f;

    [Header("Oyuncu")]
    public Sound jump = new Sound();
    [Tooltip("Kılıç savurma")]
    public Sound swing = new Sound();
    [Tooltip("Kılıcın düşmana değmesi")]
    public Sound enemyHit = new Sound();
    [Tooltip("Düşmanın kafasına zıplama")]
    public Sound stomp = new Sound();
    [Tooltip("Oyuncunun hasar alması")]
    public Sound hurt = new Sound();
    [Tooltip("Can iksiri alma")]
    public Sound heal = new Sound();

    [Header("Düşmanlar")]
    [Tooltip("Köpekbalığının hücumu")]
    public Sound sharkDash = new Sound();
    public Sound crabShoot = new Sound();
}
