using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > Set Up Room Corridor: çıkış kapısının arkasındaki sağ duvarı açar ve sağa düz bir koridor boyar
/// (zemin, tavan, taşlı kaya arka plan). Açıklığa sadece düşmanları durduran bir engel, koridorun sonuna sahne
/// geçişi tetikleyicisi koyar; kameraya tek yönlü takip ekler ve Room1 ile Room2'yi build listesine ekler.
/// Tekrar çalıştırılınca eskileri silip yeniden kurar.
/// </summary>
public static class RoomCorridorSetup
{
    const string Title = "Set Up Room Corridor";
    const string BackName = "Corridor Back";
    const string BarrierName = "Enemy Barrier";
    const string EndName = "Corridor End";
    const string DoorName = "Exit Door";
    const string NextScene = "Room2";
    const string Art = "Assets/Art/TreasureHunters/Palm Tree Island/Sprites/Terrain/Tiles/Terrain (32x32)_";

    // Koridorun iç yüksekliği (karo). 1 karo: açıklığın üst kenarı sağ platformun alt kenarıyla hizalı,
    // kapının (görünen kısmı ~1.5 birim) arkasında kalır, odadan çentik görünmez. Oyuncunun boyu ~0.82 birim.
    const int OpeningHeight = 1;
    const int CorridorLength = 16; // Duvar hizasından koridor sonu tetikleyicisine (karo)
    const int Padding = 12;        // Tetikleyiciden sonra boyanan karolar: kamera boşluk görmesin
    const float TriggerWidth = 0.5f;

    // Ada tileset'indeki karolar (ArenaBuilder ile aynı numaralar).
    const int TopTile = 1;           // Üstü çimenli zemin
    const int FillTile = 12;         // Düz kaya dolgusu
    const int LeftFaceTile = 11;     // Sol yüzü açık duvar (odanın sağ duvarı)
    const int BottomTile = 24;       // Alt yüzü açık kaya (koridor tavanı)
    const int BottomLeftTile = 23;   // Sol ve alt yüzü açık köşe (açıklığın üst köşesi)

    [MenuItem("Tools/Set Up Room Corridor")]
    static void SetUp()
    {
        var player = Object.FindAnyObjectByType<PlayerHealth>();
        var groundCollider = Object.FindAnyObjectByType<TilemapCollider2D>();
        var ground = Object.FindObjectsByType<PlatformNode>().OrderBy(node => node.SurfaceY).FirstOrDefault();
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (player == null || groundCollider == null || ground == null || cam == null)
        {
            EditorUtility.DisplayDialog(Title, "Open Room1 first: no player, ground tilemap, platform node or camera was found in this scene.", "OK");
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

        var tiles = new Dictionary<int, TileBase>();
        foreach (int index in new[] { TopTile, FillTile, LeftFaceTile, BottomTile, BottomLeftTile })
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
        bool wallFound = map.GetTile(new Vector3Int(wallCol, groundRow + 1, 0)) != null ||
                         GameObject.Find(EndName) != null;
        if (!wallFound || map.GetTile(new Vector3Int(wallCol - 1, groundRow + 1, 0)) != null)
        {
            EditorUtility.DisplayDialog(Title, "The right wall was not found where expected. Was the corridor already built with different settings, or is this not an arena room?", "OK");
            return;
        }

        if (!EditorUtility.DisplayDialog(Title,
                "This opens the right wall behind the exit door, paints a corridor to the right, adds an enemy-only barrier, " +
                "a scene change trigger (loads " + NextScene + ") and one-way camera follow, and adds Room1 and Room2 to the build list. " +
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

        for (int x = wallCol; x <= endCol; x++)
        {
            for (int y = bottomRow; y <= topRow; y++)
            {
                TileBase tile;
                if (y < groundRow) tile = tiles[FillTile];
                else if (y == groundRow) tile = tiles[TopTile];
                else if (y < ceilingRow) tile = null; // koridorun içi
                else if (y == ceilingRow) tile = tiles[x == wallCol ? BottomLeftTile : BottomTile];
                else tile = tiles[x == wallCol ? LeftFaceTile : FillTile];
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
        for (int x = wallCol; x <= endCol; x++)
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

        // ---- Koridor sonu: sahne geçişi ----
        var end = new GameObject(EndName);
        Undo.RegisterCreatedObjectUndo(end, Title);
        end.transform.position = new Vector3(wallX + CorridorLength, (groundY + openingTop) / 2f, 0f);
        var endBox = end.AddComponent<BoxCollider2D>();
        endBox.isTrigger = true;
        endBox.size = new Vector2(TriggerWidth, OpeningHeight);
        var sceneExit = end.AddComponent<SceneExit>();
        sceneExit.nextScene = NextScene;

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

        AddToBuildList(scene.path, "Assets/Scenes/" + NextScene + ".unity");
        Debug.Log($"Room corridor set up: {CorridorLength} tiles long, ends by loading {NextScene}. Save the scene (Ctrl+S) to keep it.");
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
