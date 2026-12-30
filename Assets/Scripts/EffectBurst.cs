using UnityEngine;

/// <summary>Kodla parçacık efekti oluşturur: tek seferlik patlama ya da hareket eden objenin arkasında kalan iz.</summary>
public static class EffectBurst
{
    static Material material;

    /// <param name="gravity">Negatif değer parçacıkları yukarı süzer.</param>
    public static void Play(Vector3 position, Color color, int count, float speed, float size = 0.12f,
        float gravity = 1f, float radius = 0.2f)
    {
        var particles = Create("Effect Burst", color, speed, size, gravity, radius);
        if (particles == null) return;
        particles.transform.position = position;
        particles.Emit(count);
        Object.Destroy(particles.gameObject, 1.5f);
    }

    /// <summary>Sürekli parçacık bırakan bir iz ekler. Play() ile başlar, Stop() ile durur. Shader yoksa null döner.</summary>
    public static ParticleSystem CreateTrail(Transform parent, Color color, float perSecond, float speed,
        float size = 0.12f, float gravity = 0f, float radius = 0.2f)
    {
        var particles = Create("Effect Trail", color, speed, size, gravity, radius);
        if (particles == null) return null;
        particles.transform.SetParent(parent, false);
        var emission = particles.emission;
        emission.rateOverTime = perSecond;
        emission.enabled = true;
        return particles;
    }

    static ParticleSystem Create(string name, Color color, float speed, float size, float gravity, float radius)
    {
        if (material == null)
        {
            var shader = Resources.Load<Shader>("SpriteFlash");
            if (shader == null) return null;
            material = new Material(shader);
        }

        var go = new GameObject(name);
        var particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = particles.main;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(0.3f, 0.7f);
        main.startSpeed = new ParticleSystem.MinMaxCurve(speed * 0.4f, speed);
        main.startSize = new ParticleSystem.MinMaxCurve(size * 0.5f, size);
        main.startColor = color;
        main.gravityModifier = gravity;

        var emission = particles.emission;
        emission.enabled = false;
        var shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Circle;
        shape.radius = radius;
        var shrink = particles.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0f));

        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = material;
        renderer.sortingOrder = 5;
        return particles;
    }
}
