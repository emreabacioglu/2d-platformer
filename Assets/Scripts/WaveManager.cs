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
/// Sonraki odaya çıkışı (SceneExit) olmayan oda son odadır (Room3, boss adası): varsa dalgalardan sonra boss gelir,
/// boss yenilince çıkan sandık açılınca final sahnesi oynar.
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
    [Tooltip("Son odada sandık açıldıktan sonra final sahnesi başlayana kadar geçen süre")]
    public float endingDelay = 1f;
    [Tooltip("Sunum için: boss'tan önceki odada bu tuş her basışta o anki dalgayı atlar, son dalgadan sonra sandık çıkar; boss odasında boss'u atlar. None seçilirse kapanır.")]
    public Key skipKey = Key.K;
    [Tooltip("Sunum için: boss'tan önceki odada bu tuş doğrudan boss odasına geçirir. None seçilirse kapanır.")]
    public Key bossKey = Key.B;

    [Header("Boss (yalnızca son odada)")]
    [Tooltip("Boss'un sahnesi; atlama tuşları yalnızca bu sahnede ve buraya açılan odada çalışır")]
    public string bossScene = "Room3";
    [Tooltip("Boş bırakılırsa boss gelmez, dalgalardan sonra sandık çıkar")]
    public EnemyBase bossPrefab;
    [Tooltip("Boss gelirken platformlarda çıkan can iksiri sayısı")]
    [Min(0)] public int bossPotions = 2;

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
    SceneExit exit;
    int enemiesLeft;
    int waveNumber;
    int anchorsPlaced;
    bool finished;
    bool bossStarted;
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
        exit = FindAnyObjectByType<SceneExit>();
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
        if (keyboard == null) return;
        // K, oyuncu odaya girip dalgalar başlayınca çalışır (süre o zaman işlemeye başlar); B girmeden de çalışır.
        bool skipOne = Pressed(keyboard, skipKey) && score.Running;
        bool toBoss = Pressed(keyboard, bossKey) && LeadsToBoss;
        if (!skipOne && !toBoss || player == null || player.IsDead) return;
        if (toBoss)
        {
            ClearWave();
            ClearTraps(); // Ekran kapanırken çapa oyuncuyu öldürmesin.
            exit.Leave(player);
        }
        else if (!finished && (LeadsToBoss || IsLastRoom))
        {
            ClearWave();
            StartCoroutine(NextStep());
        }
    }

    static bool Pressed(Keyboard keyboard, Key key) => key != Key.None && keyboard[key].wasPressedThisFrame;

    // Sandığı olan ama sonraki odaya çıkışı olmayan oda.
    bool IsLastRoom => chest != null && exit == null;
    bool LeadsToBoss => exit != null && exit.nextScene == bossScene;
    bool HasBoss => IsLastRoom && bossPrefab != null;

    // Sıradaki adım: dalga, dalgalar bittiyse boss, boss geldiyse (ya da yoksa) sandık.
    IEnumerator NextStep()
    {
        if (bossStarted) return FinishLevel();
        if (waveNumber < waves.Count) return RunWaves();
        return HasBoss ? BossAndFinish() : FinishLevel();
    }

    // O anki dalgayı (ya da boss'u) kaldırır; bölümün devamını çağıran başlatır. Tuzaklar kalır.
    void ClearWave()
    {
        if (entrance != null) entrance.Entered -= OnRoomEntered; // Odaya girmeden basıldıysa dalgalar sonradan başlamasın.
        StopAllCoroutines(); // Dalga akışı ve doğmak üzere olan düşmanlar.
        RunState.Instance.MarkSkipped();
        Clear<EnemyBase>();
        Clear<SpawnPreview>();
        Clear<Collectible>();
        ClearProjectiles();
        EndWave();
    }

    IEnumerator RunLevel()
    {
        score.Running = true;
        yield return new WaitForSeconds(firstWaveDelay);
        yield return RunWaves();
    }

    // Dalgaları kalınan yerden sırayla oynatır, sonra boss'a ya da bölüm sonuna geçer.
    IEnumerator RunWaves()
    {
        while (waveNumber < waves.Count)
        {
            var wave = waves[waveNumber++];
            ui.SetWave(waveNumber, waves.Count);
            GameSounds.Play(GameSounds.Library?.waveStart);
            StartWave(wave);
            yield return new WaitUntil(() => enemiesLeft <= 0 && skulls.All(skull => skull == null));
            EndWave();
            if (waveNumber < waves.Count) yield return new WaitForSeconds(timeBetweenWaves);
        }
        if (HasBoss)
        {
            if (waves.Count > 0) yield return new WaitForSeconds(timeBetweenWaves);
            yield return BossAndFinish();
        }
        else yield return FinishLevel();
    }

    IEnumerator BossAndFinish()
    {
        bossStarted = true;
        ClearTraps(); // Boss dövüşünde çapa ve top olmaz.
        ClearProjectiles();
        ui.SetBoss();
        GameSounds.Play(GameSounds.Library?.waveStart);
        spawner.DropPotions(bossPotions);

        enemiesLeft = 1;
        yield return spawner.Spawn(bossPrefab, BossPosition());
        yield return new WaitUntil(() => enemiesLeft <= 0);
        yield return FinishLevel();
    }

    // Zeminin oyuncuya uzak yarısında, ayakları yere değecek yükseklikte.
    Vector3 BossPosition()
    {
        var nodes = NodesByHeight();
        if (nodes.Count == 0) return Vector3.zero;
        var ground = nodes[nodes.Count - 1];
        bool playerOnRight = player != null && player.transform.position.x > ground.transform.position.x;
        float x = ground.transform.position.x + (playerOnRight ? -0.5f : 0.5f) * ground.halfWidth;
        float feet = 0f;
        if (bossPrefab.TryGetComponent(out BoxCollider2D box))
            feet = (box.size.y / 2f - box.offset.y) * bossPrefab.transform.localScale.y;
        return new Vector3(x, ground.SurfaceY + feet + 0.02f, 0f);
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
        if (IsLastRoom) yield return PlayEnding();
    }

    // Son oda: oyuncu sandığı açınca final sahnesi başlar.
    IEnumerator PlayEnding()
    {
        yield return new WaitUntil(() => chest.Opened);
        yield return new WaitForSeconds(endingDelay);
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
