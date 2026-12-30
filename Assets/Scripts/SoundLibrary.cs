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
    [Tooltip("Oyuncunun ölmesi; hasar sesiyle birlikte çalar")]
    public Sound playerDeath = new Sound();
    [Tooltip("Can iksiri alma")]
    public Sound heal = new Sound();
    [Tooltip("Sandıktan kalkan alma")]
    public Sound shieldGain = new Sound();
    [Tooltip("Kalkanın darbeyi engelleyip kırılması")]
    public Sound shieldBreak = new Sound();
    [Tooltip("Kalkanın yenilenmesi")]
    public Sound shieldReady = new Sound();

    [Header("Düşmanlar")]
    [Tooltip("Köpekbalığının hücumu")]
    public Sound sharkDash = new Sound();
    public Sound crabShoot = new Sound();
    [Tooltip("Düşmanın belirmesi")]
    public Sound enemySpawn = new Sound();
    public Sound enemyDeath = new Sound();
    [Tooltip("Yengecin mermisinin ya da top güllesinin kırılması")]
    public Sound projectileBreak = new Sound();

    [Header("Oda")]
    [Tooltip("Yeni dalganın başlaması")]
    public Sound waveStart = new Sound();
    [Tooltip("Altın kafatası toplama")]
    public Sound skullCollect = new Sound();
    public Sound chestAppear = new Sound();
    public Sound chestOpen = new Sound();
    [Tooltip("Kapının açılması ve kapanması")]
    public Sound door = new Sound();
    public Sound cannonShoot = new Sound();
    [Tooltip("Gökten düşen topun yere çarpması")]
    public Sound cannonLand = new Sound();
}
