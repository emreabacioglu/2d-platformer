using UnityEngine;

/// <summary>
/// Hasar alan düşmanı kısa süre beyazlatır ve parçacık saçar.
/// Her düşmanda kullanılabilir: hasar alınca Play() çağrılması yeterli.
/// </summary>
[DefaultExecutionOrder(100)] // Düşman kendi görselini güncelledikten sonra çalışsın.
public class DamageFeedback : MonoBehaviour
{
    [Header("Beyaz parlama")]
    [Range(0f, 1f)] public float flashStrength = 0.6f;
    public float flashTime = 0.15f;

    [Header("Parçacıklar")]
    public int particleCount = 10;
    public Color particleColor = Color.white;
    public float particleSpeed = 3f;
    public float particleSize = 0.1f;

    /// <summary>Parlamanın takip edeceği, o an görünen sprite.</summary>
    public SpriteRenderer Target { get; set; }

    SpriteRenderer flash;
    Material flashMaterial;
    Material particleMaterial;
    ParticleSystem particles;
    float flashTimer;

    void Awake()
    {
        if (Target == null) Target = GetComponentInChildren<SpriteRenderer>();
        var shader = Resources.Load<Shader>("SpriteFlash");
        if (Target == null || shader == null)
        {
            Debug.LogWarning("DamageFeedback: SpriteRenderer veya SpriteFlash shader'ı bulunamadı.", this);
            enabled = false;
            return;
        }
        flashMaterial = new Material(shader);
        particleMaterial = new Material(shader);
        CreateFlash();
        CreateParticles();
    }

    void OnDestroy()
    {
        Destroy(flashMaterial);
        Destroy(particleMaterial);
    }

    public void Play()
    {
        if (!enabled) return;
        flashTimer = flashTime;
        particles.transform.position = Target.bounds.center;
        particles.Emit(particleCount);
    }

    void LateUpdate()
    {
        flash.enabled = flashTimer > 0f;
        if (!flash.enabled) return;

        flash.sprite = Target.sprite;
        flash.transform.SetPositionAndRotation(Target.transform.position, Target.transform.rotation);
        flash.transform.localScale = new Vector3(Target.flipX ? -1f : 1f, 1f, 1f);
        flashMaterial.color = new Color(1f, 1f, 1f, flashStrength * flashTimer / flashTime);
        flashTimer -= Time.deltaTime;
    }

    void CreateFlash()
    {
        var go = new GameObject("Damage Flash");
        go.transform.SetParent(transform, false);
        flash = go.AddComponent<SpriteRenderer>();
        flash.sharedMaterial = flashMaterial;
        flash.sortingLayerID = Target.sortingLayerID;
        flash.sortingOrder = Target.sortingOrder + 1;
        flash.enabled = false;
    }

    void CreateParticles()
    {
        var go = new GameObject("Damage Particles");
        go.transform.SetParent(transform, false);
        particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particles.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(particleSpeed * 0.5f, particleSpeed);
        main.startSize = new ParticleSystem.MinMaxCurve(particleSize * 0.5f, particleSize);
        main.startColor = particleColor;
        main.gravityModifier = 1f;

        // Parçacıklar yalnızca Play() ile saçılır.
        var emission = particles.emission;
        emission.enabled = false;

        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = 0.15f;

        var particleRenderer = go.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = particleMaterial;
        particleRenderer.sortingLayerID = Target.sortingLayerID;
        particleRenderer.sortingOrder = Target.sortingOrder + 2;
    }
}
