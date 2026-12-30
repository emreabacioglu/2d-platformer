using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

/// <summary>
/// Bölümün akışı: dalgaları sırayla başlatır, hepsi bitince ya da oyuncu ölünce sonucu gösterir.
/// Sahnede bir sandık varsa (oda sahneleri) bölüm sonunda sonuç ekranı yerine sandık çıkar.
/// Sonraki odaya çıkışı (SceneExit) olmayan oda son odadır: sandıktan sonra koridorda ilerleyince final sahnesi oynar.
/// Oda sahnelerinde oyuncu ölünce sonuç ekranı çıkmaz; oda, oyuncu en yüksek canının yarısıyla baştan başlar.
/// Tuzaklar çıktıkları dalgadan bölümün sonuna kadar kalır.
/// Bir dalga, bütün düşmanları ölünce ve bütün kafatasları toplanınca (ya da kaybolunca) biter.
/// </summary>
[DefaultExecutionOrder(-200)] // Sahneye deneme için konmuş objeler çalışmaya başlamadan kaldırılmalı.
[RequireComponent(typeof(EnemySpawner), typeof(ScoreTracker), typeof(GameUi))]
public class WaveManager : MonoBehaviour
{
    [Serializable]
    public class Wave
    {
        public int sharks;
        public int crabs;
        public int skulls;
        [Tooltip("Kafataslarının kalma süresi; 0 ise toplanana kadar kaybolmazlar")]
        public float skullLifetime;
        [Tooltip("Bu dalgada eklenecek çapa sayısı; öncekiler kalmaya devam eder")]
        public int anchors;
        [Tooltip("Gökten bir top düşer")]
        public bool cannon;
        [Tooltip("Hareket, zıplama ve saldırı tuşlarını gösterir")]
        public bool showControls;
        public string message;
    }

    [Header("Dalgalar")]
    public List<Wave> waves = new List<Wave>
    {
        new Wave { sharks = 1, showControls = true },
        new Wave { sharks = 2 },
        new Wave { sharks = 1, crabs = 1 },
        new Wave { sharks = 1, crabs = 2 },
        new Wave { skulls = 1, anchors = 1, message = "Get golden skulls for a higher score!" },
        new Wave { sharks = 2, crabs = 1, skulls = 1, skullLifetime = 5f },
        new Wave { sharks = 1, crabs = 1, skulls = 2, skullLifetime = 5f, anchors = 2 },
        new Wave { sharks = 2, crabs = 2, skulls = 1, skullLifetime = 5f },
        new Wave { sharks = 1, crabs = 2, skulls = 2, skullLifetime = 5f },
        new Wave { sharks = 2, crabs = 2, skulls = 1, skullLifetime = 5f, cannon = true },
    };
    public float firstWaveDelay = 0.5f;
    public float timeBetweenWaves = 2f;
    [Tooltip("Aynı dalgadaki düşmanların belirme aralığı")]
    public float spawnInterval = 0.5f;
    [Tooltip("Sahneye elle konmuş düşman, tuzak ve kafataslarını oyun başlarken kaldırır")]
    public bool clearPlacedObjects = true;
    [Tooltip("Son odada, çıkış kapısından bu kadar uzaklaşınca final sahnesi başlar (yalnızca sonraki odası olmayan odada)")]
    public float endingDistance = 11f;
    [Tooltip("Sunum için: son odada bu tuş bütün dalgaları bitmiş sayar ve sandığı çıkarır. None seçilirse kapanır.")]
    public Key skipKey = Key.K;

    [Header("Prefablar")]
    public EnemyBase sharkPrefab;
    public EnemyBase crabPrefab;
    public Collectible skullPrefab;
    public AnchorTrap anchorPrefab;
    public CannonTrap cannonPrefab;

    // Çapanın dümeni platformun üst yüzeyinden bu kadar aşağıda, platformun içindedir.
    const float HubDepth = 0.2f;
    const float CannonDropHeight = 9f;
    // Kafatasının görselini, süre çubuğunu ve süzülmesini kapsayan yarıçap.
    const float SkullMargin = 0.8f;

    EnemySpawner spawner;
    ScoreTracker score;
    GameUi ui;
    PlayerHealth player;
    RoomEntrance entrance;
    Chest chest;
    int enemiesLeft;
    int waveNumber;
    int anchorsPlaced;
    bool finished;
    readonly List<Collectible> skulls = new List<Collectible>();
    readonly List<GameObject> traps = new List<GameObject>();

    void Awake()
    {
        spawner = GetComponent<EnemySpawner>();
        score = GetComponent<ScoreTracker>();
        ui = GetComponent<GameUi>();
        player = FindAnyObjectByType<PlayerHealth>();
        if (player != null) player.respawnAfterDeath = false;

        if (!clearPlacedObjects) return;
        Clear<EnemyBase>();
        Clear<AnchorTrap>();
        Clear<CannonTrap>();
        Clear<Collectible>();
    }

    static void Clear<T>() where T : MonoBehaviour
    {
        foreach (var placed in FindObjectsByType<T>())
        {
            placed.gameObject.SetActive(false);
            Destroy(placed.gameObject);
        }
    }

    void OnEnable()
    {
        EnemyBase.Died += OnEnemyDied;
        if (player != null) player.Died += OnPlayerDied;
    }

    void OnDisable()
    {
        EnemyBase.Died -= OnEnemyDied;
        if (player != null) player.Died -= OnPlayerDied;
        if (entrance != null) entrance.Entered -= OnRoomEntered;
    }

    void OnEnemyDied(EnemyBase enemy) => enemiesLeft--;

    // Sahnede bir oda girişi varsa dalgalar oyuncu oradan geçince başlar; yoksa (Level1) hemen başlar.
    void Start()
    {
        entrance = FindAnyObjectByType<RoomEntrance>();
        chest = FindAnyObjectByType<Chest>();
        if (entrance != null) entrance.Entered += OnRoomEntered;
        else StartCoroutine(RunLevel());
    }

    void OnRoomEntered()
    {
        entrance.Entered -= OnRoomEntered;
        StartCoroutine(RunLevel());
    }

    void Update()
    {
        var keyboard = Keyboard.current;
        if (skipKey == Key.None || keyboard == null || !keyboard[skipKey].wasPressedThisFrame) return;
        // Yalnızca son odada çalışır (sandığı olan ama sonraki odaya çıkışı olmayan oda).
        if (finished || chest == null || player == null || player.IsDead || FindAnyObjectByType<SceneExit>() != null) return;
        SkipToEnd();
    }

    // Kalan dalgaları atlar; sandık, çıkış ve final sahnesi normaldeki gibi devam eder.
    void SkipToEnd()
    {
        if (entrance != null) entrance.Entered -= OnRoomEntered; // Odaya girmeden basıldıysa dalgalar sonradan başlamasın.
        StopAllCoroutines(); // Dalga akışı ve doğmak üzere olan düşmanlar.
        RunState.Instance.MarkSkipped();
        Clear<EnemyBase>();
        Clear<Collectible>();
        EndWave();
        waveNumber = waves.Count;
        ui.SetWave(waveNumber, waves.Count);
        StartCoroutine(FinishLevel());
    }

    IEnumerator RunLevel()
    {
        score.Running = true;
        yield return new WaitForSeconds(firstWaveDelay);

        foreach (var wave in waves)
        {
            waveNumber++;
            ui.SetWave(waveNumber, waves.Count);
            GameSounds.Play(GameSounds.Library?.waveStart);
            StartWave(wave);
            yield return new WaitUntil(() => enemiesLeft <= 0 && skulls.All(skull => skull == null));
            EndWave();
            if (waveNumber < waves.Count) yield return new WaitForSeconds(timeBetweenWaves);
        }
        yield return FinishLevel();
    }

    IEnumerator FinishLevel()
    {
        finished = true;
        score.Running = false;
        ClearTraps();
        ClearProjectiles();
        yield return new WaitForSeconds(1f);
        if (chest == null)
        {
            ui.ShowResults(true, waveNumber, waves.Count);
            yield break;
        }
        chest.Appear();
        if (FindAnyObjectByType<SceneExit>() == null) yield return PlayEnding();
    }

    // Son oda: oyuncu sandığı açıp çıkış koridorunda ilerleyince final sahnesi başlar.
    IEnumerator PlayEnding()
    {
        if (chest.exitDoor == null || player == null)
        {
            Debug.LogWarning("Final sahnesi başlayamıyor: sandığın Exit Door alanı ya da oyuncu eksik.");
            yield break;
        }
        float endingX = chest.exitDoor.transform.position.x + endingDistance;
        yield return new WaitUntil(() => player.transform.position.x > endingX);
        if (!EndingScreen.Play(score, player)) ui.ShowResults(true, waveNumber, waves.Count);
    }

    void StartWave(Wave wave)
    {
        if (wave.showControls) ui.ShowControls();
        if (!string.IsNullOrEmpty(wave.message)) ui.ShowMessage(wave.message, wave.skulls > 0 ? skullPrefab.idleSprites[0] : null);

        SpawnAnchors(wave.anchors);
        if (wave.cannon) DropCannon();
        SpawnSkulls(wave);

        enemiesLeft = wave.sharks + wave.crabs;
        StartCoroutine(SpawnEnemies(wave));
    }

    IEnumerator SpawnEnemies(Wave wave)
    {
        for (int i = 0; i < wave.sharks + wave.crabs; i++)
        {
            StartCoroutine(spawner.Spawn(i < wave.sharks ? sharkPrefab : crabPrefab));
            yield return new WaitForSeconds(spawnInterval);
        }
    }

    void EndWave()
    {
        ui.HideMessage();
        skulls.Clear();
    }

    void ClearTraps()
    {
        foreach (var trap in traps)
        {
            if (trap == null) continue;
            EffectBurst.Play(trap.transform.position, Color.white, 20, 4f);
            Destroy(trap);
        }
        traps.Clear();
    }

    // Bölüm bittiğinde havada kalan mermiler (örneğin topun son güllesi) de kaybolur.
    static void ClearProjectiles()
    {
        foreach (var projectile in FindObjectsByType<EnemyProjectile>())
        {
            EffectBurst.Play(projectile.transform.position, Color.white, 10, 3f);
            Destroy(projectile.gameObject);
        }
    }

    // Sahnede oda girişi ya da sandık varsa bu bir oda sahnesidir (Level1'de ikisi de yok).
    bool IsRoom => entrance != null || chest != null;

    void OnPlayerDied()
    {
        // Level1'de bölüm bittikten sonra havadaki bir mermi sonucu değiştirmesin.
        // Odalarda ise oyuncu ölü kalıp takılmasın diye her ölüm odayı yeniden başlatır.
        if (finished && !IsRoom) return;
        StopAllCoroutines();
        score.Running = false;
        ui.HideMessage();
        StartCoroutine(IsRoom ? RestartRoom() : GameOver());
    }

    IEnumerator GameOver()
    {
        yield return new WaitForSeconds(player.deathDelay);
        ui.ShowResults(false, waveNumber, waves.Count);
    }

    // Ölüm animasyonundan sonra oda sahnesi baştan yüklenir; oyuncu en yüksek canının yarısıyla (yukarı yuvarlanır) döner.
    IEnumerator RestartRoom()
    {
        yield return new WaitForSeconds(player.deathDelay);
        score.SaveFailedAttempt();
        RunState.Instance.SaveHealth(player.maxHealth, (player.maxHealth + 1) / 2);

        var scene = SceneManager.GetActiveScene();
#if UNITY_EDITOR
        // Sahne build listesinde olmasa da editörde çalışsın.
        UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
        SceneManager.LoadScene(scene.buildIndex);
#endif
    }

    // ---- Yerleştirme ----

    // Yüksekten alçağa platformlar; en alttaki zemindir.
    static List<PlatformNode> NodesByHeight() =>
        PlatformNode.Nodes.OrderByDescending(node => node.SurfaceY).ThenBy(node => node.transform.position.x).ToList();

    // Her çapanın dümeni bir platformun ortasındadır: önce en yüksek platform, sonra soldan sağa diğerleri.
    // Karşılıklı platformlardaki çapalar birbirinin aynadaki görüntüsü gibi ters yönlere döner.
    void SpawnAnchors(int count)
    {
        var nodes = NodesByHeight();
        for (int i = 0; i < count && anchorsPlaced < nodes.Count - 1; i++) // Son düğüm zemindir.
        {
            var node = nodes[anchorsPlaced++];
            var anchor = Instantiate(anchorPrefab, node.transform.position + Vector3.down * HubDepth, Quaternion.identity);
            if (node.transform.position.x < nodes[nodes.Count - 1].transform.position.x - 0.1f) anchor.spinSpeed = -anchor.spinSpeed;
            traps.Add(anchor.gameObject);
        }
    }

    void SpawnSkulls(Wave wave)
    {
        var nodes = NodesByHeight();
        if (nodes.Count == 0) return;
        // Süresiz kafatası uygun olan en yüksek platformun sağ kenarında durur; süreliler rastgele platformlarda çıkar.
        int first = wave.skullLifetime > 0f ? UnityEngine.Random.Range(0, nodes.Count) : 0;
        // Öğretici levhanın altında kalan yerler atlanır, sıradaki platform denenir.
        var free = new List<Vector3>();
        var covered = new List<Vector3>();
        for (int i = 0; i < nodes.Count; i++)
        {
            var node = nodes[(first + i) % nodes.Count];
            float x = wave.skullLifetime <= 0f ? node.Right - 0.3f : UnityEngine.Random.Range(node.Left + 0.5f, node.Right - 0.5f);
            var position = new Vector3(x, node.SurfaceY + 0.8f, 0f);
            (ui.IsUnderBoard(position, SkullMargin) ? covered : free).Add(position);
        }
        var spots = free.Count > 0 ? free : covered;
        for (int i = 0; i < wave.skulls; i++)
        {
            var skull = Instantiate(skullPrefab, spots[i % spots.Count], Quaternion.identity);
            skull.expires = wave.skullLifetime > 0f;
            if (skull.expires) skull.lifetime = wave.skullLifetime;
            skulls.Add(skull);
        }
    }

    // Top, zeminin oyuncuya uzak ucuna düşer ve arenanın ortasına doğru ateş eder.
    void DropCannon()
    {
        var nodes = NodesByHeight();
        if (nodes.Count == 0) return;
        var ground = nodes[nodes.Count - 1];
        bool onLeft = player != null && player.transform.position.x > ground.transform.position.x;
        float x = onLeft ? ground.Left + 0.8f : ground.Right - 0.8f;
        var cannon = Instantiate(cannonPrefab, new Vector3(x, ground.SurfaceY + 0.4f, 0f), Quaternion.identity);
        cannon.Drop(CannonDropHeight, onLeft);
        traps.Add(cannon.gameObject);
    }
}
