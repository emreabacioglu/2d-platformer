using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > Set Up Room Entrance: açık sahneye giriş kapısını ve oda giriş tetikleyicisini kurar,
/// oyuncuyu ikisinin arasına taşır ve bu sahnedeki dalga listesini ilk 4 dalgaya indirir.
/// </summary>
public static class RoomEntranceSetup
{
    const string Title = "Set Up Room Entrance";
    const string DoorName = "Entrance Door";
    const string TriggerName = "Room Entry Trigger";
    const string DoorFrames = "Assets/Art/TreasureHunters/Pirate Ship/Sprites/Decorations/Door/Closing/";
    const int FrameCount = 5;
    const int WaveCount = 4;

    const float BlockerWidth = 0.3f;   // Kapının sol kenarında, duvara dayalı ince engel
    const float TriggerGap = 1.5f;     // Kapının sağ kenarı ile tetikleyici arası
    const float TriggerWidth = 0.5f;
    const float PlayerFootOffset = 0.4f; // ArenaBuilder ile aynı: oyuncunun pivotu zeminin bu kadar üstünde

    [MenuItem("Tools/Set Up Room Entrance")]
    static void SetUp()
    {
        var player = Object.FindAnyObjectByType<PlayerHealth>();
        var waveManager = Object.FindAnyObjectByType<WaveManager>();
        var groundCollider = Object.FindAnyObjectByType<TilemapCollider2D>();
        var ground = Object.FindObjectsByType<PlatformNode>().OrderBy(node => node.SurfaceY).FirstOrDefault();
        if (player == null || waveManager == null || groundCollider == null || ground == null)
        {
            EditorUtility.DisplayDialog(Title, "Open Room1 first: no player, Wave Manager, ground tilemap or platform node was found in this scene.", "OK");
            return;
        }

        var scene = player.gameObject.scene;
        if (scene.name == "Level1")
        {
            EditorUtility.DisplayDialog(Title, "Level1 is the backup scene. Open Room1 and run this there.", "OK");
            return;
        }

        var frames = new Sprite[FrameCount];
        for (int i = 0; i < FrameCount; i++)
        {
            string path = DoorFrames + (i + 1).ToString("00") + ".png";
            frames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (frames[i] == null)
            {
                EditorUtility.DisplayDialog(Title, "Door sprite not found: " + path, "OK");
                return;
            }
        }

        if (!EditorUtility.DisplayDialog(Title,
                "This adds the entrance door and trigger, moves the player and keeps only the first " + WaveCount +
                " waves in this scene. You can undo it with Ctrl+Z.", "Set Up", "Cancel"))
            return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(Title);

        // Tekrar çalıştırılınca eskileri silip yeniden kurar.
        foreach (var name in new[] { DoorName, TriggerName })
        {
            var old = GameObject.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        // Ölçüler sahneden alınır: zemin yüksekliği ve sol kenar en alçak düğümden, duvar tepesi tilemap'ten.
        float groundY = ground.SurfaceY;
        float wallX = ground.Left;
        var map = groundCollider.GetComponent<Tilemap>();
        float wallTopY = map.transform.TransformPoint(map.localBounds.max).y;
        float height = wallTopY - groundY;

        // Kapı görselinin dolu kısmı (Tight mesh köşeleri), sprite merkezine göre.
        float visibleMinX = frames[0].vertices.Min(v => v.x);
        float visibleMaxX = frames[0].vertices.Max(v => v.x);
        float spriteBottom = frames[0].bounds.min.y;

        // ---- Kapı ----
        var door = new GameObject(DoorName);
        Undo.RegisterCreatedObjectUndo(door, Title);
        // Ground katmanında değil: düşmanların zemin kontrolü onu zemin saymasın, mermiler içinden geçsin.
        door.layer = LayerMask.NameToLayer("Default");
        door.transform.position = new Vector3(wallX - visibleMinX, groundY - spriteBottom, 0f);

        var sr = door.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        var groundRenderer = map.GetComponent<TilemapRenderer>();
        if (groundRenderer != null)
        {
            // Zemin ve platform karolarının arkasında çizilir.
            sr.sortingLayerID = groundRenderer.sortingLayerID;
            sr.sortingOrder = groundRenderer.sortingOrder - 1;
        }

        // İnce engel: kapının sol kenarında, duvara dayalı, zeminden duvar tepesine kadar.
        // Sol platformla çakışmaz.
        var blocker = door.AddComponent<BoxCollider2D>();
        float doorY = door.transform.position.y;
        blocker.size = new Vector2(BlockerWidth, height);
        blocker.offset = new Vector2(visibleMinX + BlockerWidth / 2f, groundY + height / 2f - doorY);

        var doorComponent = door.AddComponent<Door>();
        doorComponent.closingSprites = frames;
        doorComponent.frameTime = 0.1f;

        // ---- Tetikleyici ----
        float doorRight = door.transform.position.x + visibleMaxX;
        float triggerX = doorRight + TriggerGap;
        var trigger = new GameObject(TriggerName);
        Undo.RegisterCreatedObjectUndo(trigger, Title);
        trigger.transform.position = new Vector3(triggerX, groundY + height / 2f, 0f);
        var triggerBox = trigger.AddComponent<BoxCollider2D>();
        triggerBox.isTrigger = true;
        triggerBox.size = new Vector2(TriggerWidth, height);
        var entrance = trigger.AddComponent<RoomEntrance>();
        entrance.door = doorComponent;

        // ---- Oyuncu: kapı ile tetikleyicinin arasında ----
        Undo.RecordObject(player.transform, Title);
        float playerX = (doorRight + triggerX - TriggerWidth / 2f) / 2f;
        player.transform.position = new Vector3(playerX, groundY + PlayerFootOffset, player.transform.position.z);

        // ---- Dalgalar: sadece bu sahnede ilk 4 ----
        if (waveManager.waves.Count > WaveCount)
        {
            Undo.RecordObject(waveManager, Title);
            waveManager.waves = waveManager.waves.Take(WaveCount).ToList();
            PrefabUtility.RecordPrefabInstancePropertyModifications(waveManager);
        }

        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log($"Room entrance set up. Waves in this scene: {waveManager.waves.Count}. Save the scene (Ctrl+S) to keep it.");
    }
}
