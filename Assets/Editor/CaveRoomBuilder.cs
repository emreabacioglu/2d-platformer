using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > Build Cave Room: açık sahneyi (Room2) mağara odasına çevirir. Dış ölçüler Room1 arenasıyla aynıdır
/// (duvarlar, zemin, kamera değişmez), üstüne taş tavan, koyu taş arka plan ve asimetrik üç platform gelir
/// (düzen B: solda yüksek tünek, ortada alçak platform, sağda orta yükseklik). Gökyüzü objeleri kapatılır,
/// Global Light 2D kısılır ve ışıklı mumlar konur. Tekrar çalıştırılınca eskileri silip yeniden kurar.
/// Sonra sırayla Set Up Room Entrance, Set Up Room Exit ve Set Up Room Corridor çalıştırılmalıdır.
/// </summary>
public static class CaveRoomBuilder
{
    const string Title = "Build Cave Room";
    const string Art = "Assets/Art/TreasureHunters/Palm Tree Island/Sprites/Terrain/Tiles/Terrain (32x32)_";
    const string CandleFrames = "Assets/Art/TreasureHunters/Pirate Ship/Sprites/Decorations/Candle/Candle/";
    const int CandleFrameCount = 6;

    const string CaveName = "Cave";
    const string PlatformTilesName = "Platform Tiles";
    const string BackName = "Cave Back";
    const string GlobalLightName = "Global Light 2D";

    // ArenaBuilder ile aynı dış ölçüler (karo): giriş/çıkış/koridor araçları ve kamera bunlara göre çalışır.
    const int GroundTop = -4, Bottom = -6, WallTop = 6;
    const int WallLeft = -9, WallRight = 8;
    // Tavanın alt sırası: alt yüzü y=4'te, kameranın üst kenarında 1 karo taş görünür.
    const int CeilingRow = 4;

    // Ada tileset'indeki karolar (ArenaBuilder ile aynı numaralar).
    const int TopTile = 1;            // Üstü çimenli zemin
    const int FillTile = 12;          // Düz kaya dolgusu
    const int LeftWallTile = 13;      // Sağ yüzü açık duvar (odanın sol duvarı)
    const int RightWallTile = 11;     // Sol yüzü açık duvar (odanın sağ duvarı)
    const int GroundLeftTile = 15;    // Zeminin sol duvarla birleştiği köşe
    const int GroundRightTile = 16;   // Zeminin sağ duvarla birleştiği köşe
    const int CeilingTile = 24;       // Alt yüzü açık kaya (tavan)
    const int PlatformLeft = 35, PlatformMiddle = 36, PlatformRight = 37;

    // Arka plan karolarının rengi: platformlar ve duvarlar önde okunsun diye biraz koyu.
    static readonly Color BackTint = new Color(0.7f, 0.7f, 0.75f, 1f);
    static readonly Color CameraBackground = new Color(0.05f, 0.04f, 0.07f, 1f);

    // Işık
    const float GlobalIntensity = 0.5f;
    static readonly Color CandleColor = new Color(1f, 0.72f, 0.42f, 1f);
    const float CandleIntensity = 1.2f;
    const float CandleInnerRadius = 0.3f;
    const float CandleOuterRadius = 3f;
    const float CandleFrameTime = 0.12f;
    const float CandleFootPixels = 7f;  // 32 piksellik karede mumun altındaki boş satırlar
    const float FlameHeight = 0.3f;     // Işığın mum merkezine göre yüksekliği (alevin hizası)

    [MenuItem("Tools/Build Cave Room")]
    static void Build()
    {
        var player = Object.FindAnyObjectByType<PlayerController>();
        int groundLayer = LayerMask.NameToLayer("Ground");
        var groundCollider = Object.FindObjectsByType<TilemapCollider2D>().FirstOrDefault(c => c.gameObject.layer == groundLayer);
        var cam = Camera.main != null ? Camera.main : Object.FindAnyObjectByType<Camera>();
        if (player == null || groundCollider == null || cam == null)
        {
            EditorUtility.DisplayDialog(Title, "Open Room2 first: no player, ground tilemap (on the Ground layer) or camera was found in this scene.", "OK");
            return;
        }

        var scene = player.gameObject.scene;
        if (scene.name == "Level1" || scene.name == "Room1")
        {
            EditorUtility.DisplayDialog(Title, scene.name + " must not become a cave. Open Room2 and run this there.", "OK");
            return;
        }

        var tiles = new Dictionary<int, TileBase>();
        foreach (int index in new[] { TopTile, FillTile, LeftWallTile, RightWallTile, GroundLeftTile, GroundRightTile,
                                      CeilingTile, PlatformLeft, PlatformMiddle, PlatformRight })
        {
            tiles[index] = AssetDatabase.LoadAssetAtPath<TileBase>(Art + index + ".asset");
            if (tiles[index] == null)
            {
                EditorUtility.DisplayDialog(Title, "Tile not found: " + Art + index + ".asset", "OK");
                return;
            }
        }

        var candleFrames = new Sprite[CandleFrameCount];
        for (int i = 0; i < CandleFrameCount; i++)
        {
            string path = CandleFrames + (i + 1).ToString("00") + ".png";
            candleFrames[i] = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            if (candleFrames[i] == null)
            {
                EditorUtility.DisplayDialog(Title, "Candle sprite not found: " + path, "OK");
                return;
            }
        }

        if (!EditorUtility.DisplayDialog(Title,
                "This replaces the ground tiles and platforms in " + scene.name + " with a cave, hides the sky objects, " +
                "dims the global light and adds candles. If the entrance, exit or corridor were already set up here, " +
                "run those tools again afterwards. You can undo it with Ctrl+Z.", "Build", "Cancel"))
            return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(Title);

        // Tekrar çalıştırılınca eskileri silip yeniden kurar ("Arena": ArenaBuilder'ın kurduğu eski düzen).
        foreach (var name in new[] { "Arena", CaveName, PlatformTilesName, BackName })
        {
            var old = GameObject.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        // ---- Duvarlar, zemin, tavan ----
        var map = groundCollider.GetComponent<Tilemap>();
        Undo.RegisterCompleteObjectUndo(map, Title);
        PaintCave(map, tiles);
        groundCollider.ProcessTilemapChanges();
        if (groundCollider.TryGetComponent(out CompositeCollider2D composite)) composite.GenerateGeometry();

        var groundRenderer = map.GetComponent<TilemapRenderer>();

        // ---- Arka plan: collider'sız, duvarların ve kapıların arkasında koyu taş ----
        // Sıralama: arka plan -3, koridor arkası -2 (RoomCorridorSetup), kapılar -1, zemin 0.
        var backMap = CreateTilemap(BackName, map, groundRenderer, -3);
        backMap.color = BackTint;
        for (int x = WallLeft + 1; x < WallRight; x++)
            for (int y = GroundTop + 1; y < CeilingRow; y++)
                backMap.SetTile(new Vector3Int(x, y, 0), tiles[FillTile]);

        // ---- Platformlar (düzen B) ----
        // Platform görselleri ayrı tilemap'te; çarpışma platform objelerindeki tek yönlü collider'larda.
        var platformMap = CreateTilemap(PlatformTilesName, map, groundRenderer, 0);

        var cave = new GameObject(CaveName);
        Undo.RegisterCreatedObjectUndo(cave, Title);

        var groundNode = CreateNode(cave, "Ground Node", map, WallLeft + 1, WallRight - 1, GroundTop);
        var leftHigh = CreatePlatform(cave, "Platform Left High", platformMap, tiles, -8, -4, 0, groundLayer);     // zeminden +4
        var centerLow = CreatePlatform(cave, "Platform Center Low", platformMap, tiles, -2, 2, -2, groundLayer);  // zeminden +2
        var rightMid = CreatePlatform(cave, "Platform Right Mid", platformMap, tiles, 4, 7, -1, groundLayer);     // zeminden +3
        Link(groundNode, centerLow);
        Link(centerLow, leftHigh);
        Link(centerLow, rightMid);

        // ---- Gökyüzü: silinmez, kapatılır ----
        foreach (var t in Object.FindObjectsByType<Transform>())
        {
            string n = t.name;
            if (n == "BG Image" || n.StartsWith("Small Cloud") || n.StartsWith("Front Palm Tree Top"))
            {
                Undo.RecordObject(t.gameObject, Title);
                t.gameObject.SetActive(false);
            }
        }

        Undo.RecordObject(cam, Title);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CameraBackground;

        // ---- Işık: tek Global Light 2D, kısık ----
        var global = Object.FindObjectsByType<Light2D>().FirstOrDefault(l => l.lightType == Light2D.LightType.Global);
        if (global == null)
        {
            var go = new GameObject(GlobalLightName);
            Undo.RegisterCreatedObjectUndo(go, Title);
            global = go.AddComponent<Light2D>();
            global.lightType = Light2D.LightType.Global;
        }
        else Undo.RecordObject(global, Title);
        global.color = Color.white;
        global.intensity = GlobalIntensity;
        ApplyToAllSortingLayers(global);

        // ---- Mumlar ----
        int candleOrder = groundRenderer != null ? groundRenderer.sortingOrder - 1 : -1;
        int sortingLayer = groundRenderer != null ? groundRenderer.sortingLayerID : 0;
        AddCandle(cave, candleFrames, leftHigh.Left + 0.6f, leftHigh.SurfaceY, sortingLayer, candleOrder);   // sandıktan uzak, sol uçta
        AddCandle(cave, candleFrames, centerLow.Right - 0.6f, centerLow.SurfaceY, sortingLayer, candleOrder);
        AddCandle(cave, candleFrames, rightMid.Right - 0.6f, rightMid.SurfaceY, sortingLayer, candleOrder);
        AddCandle(cave, candleFrames, -3.5f, groundNode.SurfaceY, sortingLayer, candleOrder);                // zeminde, yüksek tüneğin altında

        // ---- Oyuncu zemine (giriş aracı sonra kapının yanına taşır) ----
        Undo.RecordObject(player.transform, Title);
        player.transform.position = new Vector3(-6f, groundNode.SurfaceY + 0.4f, player.transform.position.z);

        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Cave room built. Now run Set Up Room Entrance, Set Up Room Exit and Set Up Room Corridor, then save the scene (Ctrl+S).");
    }

    static void PaintCave(Tilemap map, Dictionary<int, TileBase> tiles)
    {
        map.ClearAllTiles();
        for (int y = Bottom; y <= WallTop; y++)
        {
            for (int x = WallLeft - 2; x <= WallRight + 2; x++)
            {
                bool inWall = x <= WallLeft || x >= WallRight;
                bool inCeiling = y >= CeilingRow;
                if (!inWall && !inCeiling && y > GroundTop) continue; // odanın içi

                int tile = FillTile;
                if (y == GroundTop) tile = x == WallLeft ? GroundLeftTile : x == WallRight ? GroundRightTile : inWall ? FillTile : TopTile;
                else if (y > GroundTop && y < CeilingRow) tile = x == WallLeft ? LeftWallTile : x == WallRight ? RightWallTile : FillTile;
                else if (y == CeilingRow && !inWall) tile = CeilingTile;
                map.SetTile(new Vector3Int(x, y, 0), tiles[tile]);
            }
        }
    }

    // Zemin tilemap'iyle aynı ızgarada, collider'sız yeni bir tilemap.
    static Tilemap CreateTilemap(string name, Tilemap ground, TilemapRenderer groundRenderer, int orderOffset)
    {
        var go = new GameObject(name);
        Undo.RegisterCreatedObjectUndo(go, Title);
        go.transform.SetParent(ground.transform.parent, false);
        go.transform.localPosition = ground.transform.localPosition;
        var tilemap = go.AddComponent<Tilemap>();
        var renderer = go.AddComponent<TilemapRenderer>();
        if (groundRenderer != null)
        {
            renderer.sharedMaterial = groundRenderer.sharedMaterial;
            renderer.sortingLayerID = groundRenderer.sortingLayerID;
            renderer.sortingOrder = groundRenderer.sortingOrder + orderOffset;
        }
        return tilemap;
    }

    // ArenaBuilder ile aynı: karolar + tek yönlü collider + PlatformNode.
    static PlatformNode CreatePlatform(GameObject parent, string name, Tilemap map, Dictionary<int, TileBase> tiles,
                                       int fromX, int toX, int y, int layer)
    {
        for (int x = fromX; x <= toX; x++)
            map.SetTile(new Vector3Int(x, y, 0), tiles[x == fromX ? PlatformLeft : x == toX ? PlatformRight : PlatformMiddle]);

        var node = CreateNode(parent, name, map, fromX, toX, y);
        node.gameObject.layer = layer;
        var box = node.gameObject.AddComponent<BoxCollider2D>();
        box.size = new Vector2(node.halfWidth * 2f, 0.4f);
        box.offset = new Vector2(0f, -0.2f);
        box.usedByEffector = true;
        var effector = node.gameObject.AddComponent<PlatformEffector2D>();
        effector.useOneWay = true;
        effector.surfaceArc = 160f;
        return node;
    }

    static PlatformNode CreateNode(GameObject parent, string name, Tilemap map, int fromX, int toX, int y)
    {
        Vector3 a = map.CellToWorld(new Vector3Int(fromX, y + 1, 0));
        Vector3 b = map.CellToWorld(new Vector3Int(toX + 1, y + 1, 0));
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform);
        go.transform.position = new Vector3((a.x + b.x) / 2f, a.y, 0f);
        var node = go.AddComponent<PlatformNode>();
        node.halfWidth = (b.x - a.x) / 2f;
        return node;
    }

    static void Link(PlatformNode a, PlatformNode b)
    {
        a.links.Add(b);
        b.links.Add(a);
    }

    static void AddCandle(GameObject parent, Sprite[] frames, float x, float surfaceY, int sortingLayer, int order)
    {
        var candle = new GameObject("Candle");
        candle.transform.SetParent(parent.transform);
        // Görselin altındaki boş satırlar çıkarılır: mum yüzeyin üstüne oturur.
        float visibleBottom = frames[0].bounds.min.y + CandleFootPixels / frames[0].pixelsPerUnit;
        candle.transform.position = new Vector3(x, surfaceY - visibleBottom, 0f);

        var sr = candle.AddComponent<SpriteRenderer>();
        sr.sprite = frames[0];
        sr.sortingLayerID = sortingLayer;
        sr.sortingOrder = order;

        var loop = candle.AddComponent<SpriteLoop>();
        loop.frames = frames;
        loop.frameTime = CandleFrameTime;

        var lightGo = new GameObject("Candle Light");
        lightGo.transform.SetParent(candle.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, FlameHeight, 0f);
        var light = lightGo.AddComponent<Light2D>();
        light.lightType = Light2D.LightType.Point;
        light.color = CandleColor;
        light.intensity = CandleIntensity;
        light.pointLightInnerRadius = CandleInnerRadius;
        light.pointLightOuterRadius = CandleOuterRadius;
        ApplyToAllSortingLayers(light);
    }

    // Kodla eklenen Light2D bazen yalnızca bazı sorting layer'ları aydınlatır; hepsine uygulanır.
    static void ApplyToAllSortingLayers(Light2D light)
    {
        var so = new SerializedObject(light);
        var layers = so.FindProperty("m_ApplyToSortingLayers");
        if (layers == null || !layers.isArray)
        {
            Debug.LogWarning("Couldn't set the sorting layers of " + light.name + ". Check 'Target Sorting Layers' on it.");
            return;
        }
        var all = SortingLayer.layers;
        layers.arraySize = all.Length;
        for (int i = 0; i < all.Length; i++)
            layers.GetArrayElementAtIndex(i).intValue = all[i].id;
        so.ApplyModifiedProperties();
    }
}
