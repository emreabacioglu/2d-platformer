using System.Collections;
using UnityEngine;

/// <summary>
/// WaveManager'ın istediği düşmanları oyuncudan uzak bir platformda, önceden haber vererek oluşturur.
/// Oyuncunun canı azken ölen düşmanlar can iksiri düşürebilir.
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    [Header("Doğma")]
    [Tooltip("Düşman belirmeden önce çerçevesinin görünüp dolacağı süre")]
    public float warningTime = 1f;
    [Tooltip("Oyuncuya bundan yakın bir yerde doğmamaya çalışır")]
    public float minPlayerDistance = 5f;
    public Color spawnColor = new Color(0.7f, 0.5f, 1f);

    [Header("Can iksiri")]
    public HealthPickup healthPickupPrefab;
    [Tooltip("Oyuncunun canı azken ölen düşmanın iksir düşürme olasılığı")]
    [Range(0f, 1f)] public float dropChance = 0.5f;

    PlayerHealth player;

    void Awake() => player = FindAnyObjectByType<PlayerHealth>();
    void OnEnable() => EnemyBase.Died += OnEnemyDied;
    void OnDisable() => EnemyBase.Died -= OnEnemyDied;

    void OnEnemyDied(EnemyBase enemy)
    {
        Vector3 position = enemy.transform.position;
        EffectBurst.Play(position, Color.white, 20, 5f);
        if (healthPickupPrefab != null && player != null && player.IsLowHealth && Random.value < dropChance)
            Instantiate(healthPickupPrefab, position, Quaternion.identity);
    }

    public IEnumerator Spawn(EnemyBase prefab)
    {
        Vector3 position = PickPosition();
        SpawnPreview.Show(prefab, position, spawnColor, warningTime);
        for (float t = 0f; t < warningTime; t += 0.15f)
        {
            EffectBurst.Play(position, spawnColor, 4, 1.2f, gravity: -0.3f, radius: 0.4f);
            yield return new WaitForSeconds(0.15f);
        }
        Instantiate(prefab, position, Quaternion.identity);
        GameSounds.Play(GameSounds.Library?.enemySpawn);
        EffectBurst.Play(position, spawnColor, 20, 4f, gravity: 0f);
    }

    // Birkaç rastgele nokta dener; yeterince uzak olan ilkini, yoksa en uzağını seçer.
    Vector3 PickPosition()
    {
        var nodes = PlatformNode.Nodes;
        Vector3 best = Vector3.zero;
        if (nodes.Count == 0 || player == null) return best;

        float bestDistance = -1f;
        for (int i = 0; i < 15; i++)
        {
            var node = nodes[Random.Range(0, nodes.Count)];
            float x = Random.Range(node.Left + 0.7f, node.Right - 0.7f);
            var candidate = new Vector3(x, node.SurfaceY + 0.37f, 0f);
            float distance = Vector2.Distance(candidate, player.transform.position);
            if (distance >= minPlayerDistance) return candidate;
            if (distance > bestDistance) { best = candidate; bestDistance = distance; }
        }
        return best;
    }
}
