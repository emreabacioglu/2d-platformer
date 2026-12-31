using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > Set Up Room Corridor: çıkış kapısının arkasındaki sağ duvarı açar ve sağa düz bir koridor boyar
/// (zemin, tavan, taşlı kaya arka plan). Açıklığa sadece düşmanları durduran bir engel, koridorun sonuna sahne
/// geçişi tetikleyicisi koyar (odanın sonraki sahnesi varsa); kameraya tek yönlü takip ekler ve sahneleri build
/// listesine ekler. Tekrar çalıştırılınca eskileri silip yeniden kurar.
/// </summary>
public static class RoomCorridorSetup
{
    const string Title = "Set Up Room Corridor";
    const string BackName = "Corridor Back";
    const string BarrierName = "Enemy Barrier";
    const string EndName = "Corridor End";
    const string DoorName = "Exit Door";

    // Her odanın koridor sonunda yüklenecek sahne. null: koridor kurulur ama sonunda sahne geçişi olmaz.
    // Room3 (boss adası) koridorsuzdur, bu araçla kurulmaz.
    static readonly Dictionary<string, string> NextScenes = new Dictionary<string, string>
    {
        { "Room1", "Room2" },
        { "Room2", "Room3" },
    };

    const string Art = "Assets/Art/TreasureHunters/Palm Tree Island/Sprites/Terrain/Tiles/Terrain (32x32)_";

    // Koridorun iç yüksekliği (karo). 1 karo: açıklığın üst kenarı sağ platformun alt kenarıyla hizalı,
    // kapının (görünen kısmı ~1.5 birim) arkasında kalır, odadan çentik görünmez. Oyuncunun boyu ~0.82 birim.
    const int OpeningHeight = 1;
    const int CorridorLength = 16; // Duvar hizasından koridor sonu tetikleyicisine (karo)
    const int Padding = 12;        // Tetikleyiciden sonra boyanan karolar: kamera boşluk görmesin
    const float TriggerWidth = 0.5f;

    // Ada tileset'indeki karolar (ArenaBuilder ile aynı numaralar). Mağara odası da aynı karoları kullanır.
    const int TopTile = 1;           // Üstü çimenli zemin
    const int FillTile = 12;         // Düz kaya dolgusu
    const int LeftFaceTile = 11;     // Sol yüzü açık duvar (odanın sağ duvarı)
    const int BottomTile = 24;       // Alt yüzü açık kaya (koridor tavanı)
    const int BottomLeftTile = 23;   // Sol ve alt yüzü açık köşe (açıklığın üst köşesi)
    const int GroundRightWallTile = 16; // Zeminin sağdaki duvarla birleştiği köşe (ArenaBuilder'daki sağ duvar dibi)

    [MenuItem("Tools/Set Up Room Corridor")]
    static void SetUp()
    {
        var player = Object.FindAnyObjectByType<PlayerHealth>();
        // Zemin: Ground katmanındaki collider'lı tilemap (sahnede başka collider'lı tilemap olabilir).
        int groundLayer = LayerMask.NameToLayer("Ground");
        var groundCollider = Object.FindObjectsByType<TilemapCollider2D>().FirstOrDefault(c => c.gameObject.layer == groundLayer);
        var ground = Object.FindObjectsByType<PlatformNode>().OrderBy(node => node.SurfaceY).FirstOrDefault();
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (player == null || groundCollider == null || ground == null || cam == null)
        {
            EditorUtility.DisplayDialog(Title, "Open a room scene first: no player, ground tilemap (on the Ground layer), platform node or camera was found in this scene.", "OK");
            return;
        }

        var scene = player.gameObject.scene;
        if (scene.name == "Level1")
        {
            EditorUtility.DisplayDialog(Title, "Level1 is the backup scene. Open Room1 and run this there.", "OK");
            return;
        }

        var exitDoor = GameObject.Find(DoorName);
        if (exitDoor == null || exitDoor.GetComponent<Door>() == null)
        {
            EditorUtility.DisplayDialog(Title, "No Exit Door found. Run Tools > Set Up Room Exit first.", "OK");
            return;
        }

        if (!NextScenes.TryGetValue(scene.name, out string nextScene))
        {
            EditorUtility.DisplayDialog(Title, "No next scene is set for " + scene.name + " in this tool. Add it to NextScenes in RoomCorridorSetup.cs.", "OK");
            return;
        }

        var tiles = new Dictionary<int, TileBase>();
        foreach (int index in new[] { TopTile, FillTile, LeftFaceTile, BottomTile, BottomLeftTile, GroundRightWallTile })
        {
            tiles[index] = AssetDatabase.LoadAssetAtPath<TileBase>(Art + index + ".asset");
            if (tiles[index] == null)
            {
                EditorUtility.DisplayDialog(Title, "Tile not found: " + Art + index + ".asset", "OK");
                return;
            }
        }

        // Ölçüler sahneden: zemin yüksekliği ve sağ duvar hizası en alçak düğümden.
        var map = groundCollider.GetComponent<Tilemap>();
        float groundY = ground.SurfaceY;
        float wallX = ground.Right;
        var wallCell = map.WorldToCell(new Vector3(wallX + 0.5f, groundY - 0.5f, 0f));
        int wallCol = wallCell.x;
        int groundRow = wallCell.y;
        // Oda içi hücre boş olmalı; duvar hücresi dolu olmalı (koridor önceden kurulduysa açıklık zaten boştur).
        // Sonunda sahne geçişi olmayan koridorda Corridor End yoktur; arka plan her koridorda vardır.
        bool wallFound = map.GetTile(new Vector3Int(wallCol, groundRow + 1, 0)) != null ||
                         GameObject.Find(EndName) != null || GameObject.Find(BackName) != null;
        if (!wallFound || map.GetTile(new Vector3Int(wallCol - 1, groundRow + 1, 0)) != null)
        {
            EditorUtility.DisplayDialog(Title, "The right wall was not found where expected. Was the corridor already built with different settings, or is this not an arena room?", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog(Title,
                "This opens the right wall behind the exit door, paints a corridor to the right, adds an enemy-only barrier, " +
                (nextScene != null ? "a scene change trigger (loads " + nextScene + ")" : "no scene change at the end (none set for this room yet)") +
                " and one-way camera follow, and adds the scenes to the build list. " +
                "You can undo the scene changes with Ctrl+Z (not the build list).", "Set Up", "Cancel"))
            return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(Title);

        // Tekrar çalıştırılınca eskileri silip yeniden kurar.
        foreach (var name in new[] { BackName, BarrierName, EndName })
        {
            var old = GameObject.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        // ---- Duvar açıklığı ve koridor karoları ----
        Undo.RegisterCompleteObjectUndo(map, Title);
        map.CompressBounds();
        int bottomRow = map.cellBounds.yMin;
        int topRow = map.cellBounds.yMax - 1;
        int ceilingRow = groundRow + OpeningHeight + 1;
        int endCol = wallCol + CorridorLength + Padding;
        // Sonraki sahne yoksa koridor, tetikleyicinin olacağı yerde bir duvarla kapanır: oyuncu boyanmış karoların
        // bittiği yerden boşluğa yürüyemez.
        int deadEndCol = nextScene == null ? wallCol + CorridorLength : int.MaxValue;

        for (int x = wallCol; x <= endCol; x++)
        {
            for (int y = bottomRow; y <= topRow; y++)
            {
                TileBase tile;
                if (y < groundRow) tile = tiles[FillTile];
                else if (x == deadEndCol) tile = tiles[y == groundRow ? GroundRightWallTile : LeftFaceTile];
                else if (x > deadEndCol) tile = tiles[FillTile];
                else if (y == groundRow) tile = tiles[TopTile];
                else if (y < ceilingRow) tile = null; // koridorun içi
                else if (y == ceilingRow) tile = tiles[x == wallCol ? BottomLeftTile : BottomTile];
                // Duvar sütununda sol yüz sadece solu boşsa (oda içi) görünür; mağaranın tavanına bitişik hücreler dolgu olur.
                else tile = tiles[x == wallCol && map.GetTile(new Vector3Int(x - 1, y, 0)) == null ? LeftFaceTile : FillTile];
                map.SetTile(new Vector3Int(x, y, 0), tile);
            }
        }
        groundCollider.ProcessTilemapChanges();
        if (groundCollider.TryGetComponent(out CompositeCollider2D composite)) composite.GenerateGeometry();

        // ---- Koridorun arka planı: duvar içiyle aynı taşlı kaya karoları, collider'sız ayrı tilemap, kapının arkasında ----
        var back = new GameObject(BackName);
        Undo.RegisterCreatedObjectUndo(back, Title);
        back.transform.SetParent(map.transform.parent, false);
        back.transform.localPosition = map.transform.localPosition;
        var backMap = back.AddComponent<Tilemap>();
        var backRenderer = back.AddComponent<TilemapRenderer>();
        var groundRenderer = map.GetComponent<TilemapRenderer>();
        if (groundRenderer != null)
        {
            backRenderer.sharedMaterial = groundRenderer.sharedMaterial;
            backRenderer.sortingLayerID = groundRenderer.sortingLayerID;
            // Çıkış kapısı (sortingOrder - 1) bunun önünde çizilir.
            backRenderer.sortingOrder = groundRenderer.sortingOrder - 2;
        }
        // İlk sütun duvarın sol yüzünü (taş kenar) açıklığın arkasında da sürdürür: duvar oyulmuş gibi görünür.
        for (int x = wallCol; x <= endCol && x < deadEndCol; x++)
            for (int y = groundRow + 1; y < ceilingRow; y++)
                backMap.SetTile(new Vector3Int(x, y, 0), tiles[x == wallCol ? LeftFaceTile : FillTile]);

        // ---- Düşman engeli: eski duvarın yerinde, açıklık boyunca ----
        float openingTop = groundY + OpeningHeight;
        var barrier = new GameObject(BarrierName);
        Undo.RegisterCreatedObjectUndo(barrier, Title);
        // Ground katmanında değil: zemin kontrolleri onu zemin saymasın, mermiler içinden geçsin.
        barrier.layer = LayerMask.NameToLayer("Default");
        barrier.transform.position = new Vector3(wallX + 0.5f, (groundY + openingTop) / 2f, 0f);
        var barrierBox = barrier.AddComponent<BoxCollider2D>();
        barrierBox.size = new Vector2(1f, OpeningHeight);
        barrier.AddComponent<EnemyBarrier>();

        // ---- Koridor sonu: sahne geçişi (sadece sonraki sahne varsa) ----
        if (nextScene != null)
        {
            var end = new GameObject(EndName);
            Undo.RegisterCreatedObjectUndo(end, Title);
            end.transform.position = new Vector3(wallX + CorridorLength, (groundY + openingTop) / 2f, 0f);
            var endBox = end.AddComponent<BoxCollider2D>();
            endBox.isTrigger = true;
            endBox.size = new Vector2(TriggerWidth, OpeningHeight);
            var sceneExit = end.AddComponent<SceneExit>();
            sceneExit.nextScene = nextScene;
        }

        // ---- Kamera: oda içinde sabit, duvarı geçince tek yönlü takip ----
        var follow = cam.GetComponent<CameraFollow>();
        if (follow == null) follow = Undo.AddComponent<CameraFollow>(cam.gameObject);
        else Undo.RecordObject(follow, Title);
        follow.target = player.transform;
        follow.offset = Vector2.zero;
        follow.useBounds = false;
        follow.oneWay = true;
        follow.startFollowX = wallX;
        follow.blockLeftEdge = true;
        PrefabUtility.RecordPrefabInstancePropertyModifications(follow);

        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
        EditorSceneManager.MarkSceneDirty(scene);

        if (nextScene != null) AddToBuildList(scene.path, "Assets/Scenes/" + nextScene + ".unity");
        else AddToBuildList(scene.path);
        Debug.Log($"Room corridor set up: {CorridorLength} tiles long, " +
                  (nextScene != null ? $"ends by loading {nextScene}." : "ends in a wall (no next scene yet).") +
                  " Save the scene (Ctrl+S) to keep it.");
    }

    // Eksik sahneleri build listesinin sonuna ekler; var olanlara dokunmaz.
    static void AddToBuildList(params string[] paths)
    {
        var scenes = EditorBuildSettings.scenes.ToList();
        bool changed = false;
        foreach (var path in paths)
        {
            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(path) == null)
            {
                Debug.LogWarning("Scene not found, not added to the build list: " + path);
                continue;
            }
            if (scenes.Any(s => s.path == path)) continue;
            scenes.Add(new EditorBuildSettingsScene(path, true));
            changed = true;
        }
        if (changed) EditorBuildSettings.scenes = scenes.ToArray();
    }
}
