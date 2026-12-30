using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > Set Up Room Exit: açık sahneye oda sonu sandığını ve çıkış kapısını kurar.
/// Sandık en yüksek platformun ortasına, kapı sağ duvara dayalı (kapalı başlar) konur; sandık kapıya bağlanır
/// ve bu sahnenin Game Systems'inde skor levhası kapatılır. Tekrar çalıştırılınca eskileri silip yeniden kurar.
/// </summary>
public static class RoomExitSetup
{
    const string Title = "Set Up Room Exit";
    const string ChestName = "Room Chest";
    const string DoorName = "Exit Door";
    const string DoorFrames = "Assets/Art/TreasureHunters/Pirate Ship/Sprites/Decorations/Door/Opening/";
    const string ChestFrames = "Assets/Art/TreasureHunters/Palm Tree Island/Sprites/Objects/Chest/Chest Open ";
    const int DoorFrameCount = 5;
    const int ChestFrameCount = 7; // 08-10 sandığı yeniden kapatır, kullanılmaz.

    const float BlockerWidth = 0.3f; // RoomEntranceSetup ile aynı: kapının duvar tarafındaki ince engel

    [MenuItem("Tools/Set Up Room Exit")]
    static void SetUp()
    {
        var player = Object.FindAnyObjectByType<PlayerHealth>();
        var waveManager = Object.FindAnyObjectByType<WaveManager>();
        // Zemin: Ground katmanındaki collider'lı tilemap (sahnede başka collider'lı tilemap olabilir).
        int groundLayer = LayerMask.NameToLayer("Ground");
        var groundCollider = Object.FindObjectsByType<TilemapCollider2D>().FirstOrDefault(c => c.gameObject.layer == groundLayer);
        var nodes = Object.FindObjectsByType<PlatformNode>().OrderBy(node => node.SurfaceY).ToList();
        if (player == null || waveManager == null || groundCollider == null || nodes.Count == 0)
        {
            EditorUtility.DisplayDialog(Title, "Open a room scene first: no player, Wave Manager, ground tilemap (on the Ground layer) or platform node was found in this scene.", "OK");
            return;
        }

        var scene = player.gameObject.scene;
        if (scene.name == "Level1")
        {
            EditorUtility.DisplayDialog(Title, "Level1 is the backup scene. Open Room1 and run this there.", "OK");
            return;
        }

        var doorFrames = LoadFrames(i => DoorFrames + i.ToString("00") + ".png", DoorFrameCount);
        var chestFrames = LoadFrames(i => ChestFrames + i.ToString("00") + ".png", ChestFrameCount);
        if (doorFrames == null || chestFrames == null) return;

        if (!EditorUtility.DisplayDialog(Title,
                "This adds the room chest on the highest platform and a closed exit door against the right wall, " +
                "and hides the score board in this scene. You can undo it with Ctrl+Z.", "Set Up", "Cancel"))
            return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(Title);

        // Tekrar çalıştırılınca eskileri silip yeniden kurar.
        foreach (var name in new[] { ChestName, DoorName })
        {
            var old = GameObject.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        var ground = nodes[0];
        var highest = nodes[nodes.Count - 1];
        float groundY = ground.SurfaceY;
        float wallX = ground.Right;
        var map = groundCollider.GetComponent<Tilemap>();
        float wallTopY = map.transform.TransformPoint(map.localBounds.max).y;
        float height = wallTopY - groundY;
        var groundRenderer = map.GetComponent<TilemapRenderer>();

        // ---- Çıkış kapısı: görselin sağ kenarı sağ duvara dayalı ----
        float doorMaxX = doorFrames[0].vertices.Max(v => v.x);
        float doorBottom = doorFrames[0].bounds.min.y;

        var door = new GameObject(DoorName);
        Undo.RegisterCreatedObjectUndo(door, Title);
        // Ground katmanında değil: düşmanların zemin kontrolü onu zemin saymasın, mermiler içinden geçsin.
        door.layer = LayerMask.NameToLayer("Default");
        door.transform.position = new Vector3(wallX - doorMaxX, groundY - doorBottom, 0f);

        var doorSr = door.AddComponent<SpriteRenderer>();
        doorSr.sprite = doorFrames[0];
        if (groundRenderer != null)
        {
            // Zemin ve platform karolarının arkasında çizilir.
            doorSr.sortingLayerID = groundRenderer.sortingLayerID;
            doorSr.sortingOrder = groundRenderer.sortingOrder - 1;
        }

        // İnce engel: kapının sağ kenarında, duvara dayalı, zeminden duvar tepesine kadar.
        var blocker = door.AddComponent<BoxCollider2D>();
        float doorY = door.transform.position.y;
        blocker.size = new Vector2(BlockerWidth, height);
        blocker.offset = new Vector2(doorMaxX - BlockerWidth / 2f, groundY + height / 2f - doorY);

        var doorComponent = door.AddComponent<Door>();
        doorComponent.openingSprites = doorFrames;
        doorComponent.startClosed = true;
        doorComponent.frameTime = 0.1f;

        // ---- Sandık: en yüksek platformun ortasında, görselin altı platform yüzeyinde ----
        float chestMinY = chestFrames[0].vertices.Min(v => v.y);
        float chestMaxY = chestFrames[0].vertices.Max(v => v.y);
        float chestMinX = chestFrames[0].vertices.Min(v => v.x);
        float chestMaxX = chestFrames[0].vertices.Max(v => v.x);

        var chest = new GameObject(ChestName);
        Undo.RegisterCreatedObjectUndo(chest, Title);
        chest.transform.position = new Vector3(highest.transform.position.x, highest.SurfaceY - chestMinY, 0f);

        var chestSr = chest.AddComponent<SpriteRenderer>();
        chestSr.sprite = chestFrames[0];
        var playerSr = player.GetComponentInChildren<SpriteRenderer>();
        if (playerSr != null)
        {
            // Oyuncunun katmanında, hemen arkasında.
            chestSr.sortingLayerID = playerSr.sortingLayerID;
            chestSr.sortingOrder = playerSr.sortingOrder - 1;
        }

        var chestBox = chest.AddComponent<BoxCollider2D>();
        chestBox.isTrigger = true;
        chestBox.size = new Vector2(chestMaxX - chestMinX, chestMaxY - chestMinY);
        chestBox.offset = new Vector2((chestMinX + chestMaxX) / 2f, (chestMinY + chestMaxY) / 2f);

        var chestComponent = chest.AddComponent<Chest>();
        chestComponent.openSprites = chestFrames;
        chestComponent.frameTime = 0.1f;
        chestComponent.exitDoor = doorComponent;

        // ---- Skor levhası: sadece bu sahnede kapalı ----
        var gameUi = waveManager.GetComponent<GameUi>();
        if (gameUi != null && gameUi.showScoreUi)
        {
            Undo.RecordObject(gameUi, Title);
            gameUi.showScoreUi = false;
            PrefabUtility.RecordPrefabInstancePropertyModifications(gameUi);
        }

        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Room exit set up: chest on the highest platform, exit door on the right wall. Save the scene (Ctrl+S) to keep it.");
    }

    static Sprite[] LoadFrames(System.Func<int, string> pathOf, int count)
    {
        var frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            string path = pathOf(i + 1);
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (frames[i] == null)
            {
                EditorUtility.DisplayDialog(Title, "Sprite not found: " + path, "OK");
                return null;
            }
        }
        return frames;
    }
}
