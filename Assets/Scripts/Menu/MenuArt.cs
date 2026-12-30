using UnityEngine;

/// <summary>Ana menü ile yükleme ekranının ortak görselleri.</summary>
[System.Serializable]
public class MenuArt
{
    [Header("Gökyüzü ve deniz")]
    public Sprite horizon;
    public Sprite bigClouds;
    public Sprite[] smallClouds;
    public Sprite[] bigReflection;
    public Sprite[] smallReflection;
    public Sprite[] waveTop;
    public Sprite waveBody;

    [Header("Ada")]
    public Sprite island;
    public Sprite[] palm;

    [Header("Tekne")]
    public Sprite[] hull;
    public Sprite[] sailIdle;
    public Sprite[] sailRaise;
    public Sprite[] sailWind;
    public Sprite[] captain;
}
