using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>Tools > Build Arena: açık sahnedeki Tilemap'i düz zeminli, üç platformlu simetrik arenaya çevirir.</summary>
public static class ArenaBuilder
{
    const string Art = "Assets/Art/TreasureHunters/Palm Tree Island/Sprites/";
    const int GroundTop = -4, Bottom = -6, WallTop = 6;
    const int WallLeft = -9, WallRight = 8;

    [MenuItem("Tools/Build Arena")]
    static void Build()
    {
        var player = Object.FindAnyObjectByType<PlayerController>();
        var ground = Object.FindAnyObjectByType<TilemapCollider2D>();
        if (player == null || ground == null)
        {
            EditorUtility.DisplayDialog("Build Arena", "Open Level1 first: no player or ground tilemap was found in this scene.", "OK");
            return;
        }
        if (!EditorUtility.DisplayDialog("Build Arena", "This replaces the ground tiles in the open scene. You can undo it with Ctrl+Z.", "Build", "Cancel"))
            return;

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Build Arena");

        foreach (var name in new[] { "Arena", "Platform Tiles" })
        {
            var old = GameObject.Find(name);
            if (old != null) Undo.DestroyObjectImmediate(old);
        }

        var map = ground.GetComponent<Tilemap>();
        Undo.RegisterCompleteObjectUndo(map, "Build Arena");
        PaintGround(map);
        ground.ProcessTilemapChanges();
        if (ground.TryGetComponent(out CompositeCollider2D composite)) composite.GenerateGeometry();

        // Platform görselleri ayrı bir tilemap'te; çarpışma platform objelerindeki tek yönlü collider'larda.
        var visuals = new GameObject("Platform Tiles");
        Undo.RegisterCreatedObjectUndo(visuals, "Build Arena");
        visuals.transform.SetParent(map.transform.parent, false);
        visuals.transform.localPosition = map.transform.localPosition;
        var platformMap = visuals.AddComponent<Tilemap>();
        var renderer = visuals.AddComponent<TilemapRenderer>();
        var groundRenderer = map.GetComponent<TilemapRenderer>();
        renderer.sharedMaterial = groundRenderer.sharedMaterial;
        renderer.sortingLayerID = groundRenderer.sortingLayerID;
        renderer.sortingOrder = groundRenderer.sortingOrder;

        var arena = new GameObject("Arena");
        Undo.RegisterCreatedObjectUndo(arena, "Build Arena");

        var groundNode = CreateNode(arena, "Ground Node", map, WallLeft + 1, WallRight - 1, GroundTop);
        var left = CreatePlatform(arena, "Platform Left", platformMap, -7, -4, -2, ground.gameObject.layer);
        var middle = CreatePlatform(arena, "Platform Middle", platformMap, -2, 1, -1, ground.gameObject.layer);
        var right = CreatePlatform(arena, "Platform Right", platformMap, 3, 6, -2, ground.gameObject.layer);
        Link(groundNode, left);
        Link(groundNode, right);
        Link(left, middle);
        Link(right, middle);

        Decorate(arena, groundNode.SurfaceY, left.SurfaceY);

        MoveTo(player.transform, -2.2f, groundNode.SurfaceY + 0.4f);
        var shark = Object.FindAnyObjectByType<SharkEnemy>();
        if (shark != null) MoveTo(shark.transform, 6f, groundNode.SurfaceY + 0.35f);

        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Debug.Log("Arena built. Save the scene (Ctrl+S) to keep it.");
    }

    static void PaintGround(Tilemap map)
    {
        map.ClearAllTiles();
        for (int y = Bottom; y <= WallTop; y++)
        {
            for (int x = WallLeft - 2; x <= WallRight + 2; x++)
            {
                bool inWall = x <= WallLeft || x >= WallRight;
                if (!inWall && y > GroundTop) continue;

                int tile = 12; // düz kaya dolgusu
                if (y == GroundTop) tile = x == WallLeft ? 15 : x == WallRight ? 16 : inWall ? 12 : 1;
                else if (y > GroundTop) tile = x == WallLeft ? 13 : x == WallRight ? 11 : 12;
                map.SetTile(new Vector3Int(x, y, 0), Terrain(tile));
            }
        }
    }

    static PlatformNode CreatePlatform(GameObject parent, string name, Tilemap map, int fromX, int toX, int y, int layer)
    {
        for (int x = fromX; x <= toX; x++)
            map.SetTile(new Vector3Int(x, y, 0), Terrain(x == fromX ? 35 : x == toX ? 37 : 36));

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

    static void Decorate(GameObject arena, float groundY, float sideY)
    {
        // Sahnedeki mevcut palmiyeleri simetrik yerleştir.
        var palms = Object.FindObjectsByType<SpriteRenderer>()
            .Where(s => s.name.StartsWith("Front Palm Tree Top")).OrderBy(s => s.transform.position.x).ToArray();
        var spots = new[] { new Vector2(-6f, sideY), new Vector2(-2.6f, groundY), new Vector2(2.6f, groundY), new Vector2(6f, sideY) };
        for (int i = 0; i < palms.Length && i < spots.Length; i++)
            MoveTo(palms[i].transform, spots[i].x, spots[i].y + palms[i].bounds.extents.y - 0.05f);

        AddBackPalm(arena, "Back Palm Tree Right 01", -7.2f, groundY);
        AddBackPalm(arena, "Back Palm Tree Regular 01", -1f, groundY);
        AddBackPalm(arena, "Back Palm Tree Regular 01", 1f, groundY);
        AddBackPalm(arena, "Back Palm Tree Left 01", 7.2f, groundY);
    }

    static void AddBackPalm(GameObject arena, string spriteName, float x, float surfaceY)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(Art + "Back Palm Trees/" + spriteName + ".png");
        if (sprite == null) { Debug.LogWarning("Sprite not found: " + spriteName); return; }
        var go = new GameObject(spriteName);
        go.transform.SetParent(arena.transform);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = -3;
        go.transform.position = new Vector3(x, surfaceY - sprite.bounds.min.y - 0.05f, 0f);
    }

    static void MoveTo(Transform t, float x, float y)
    {
        Undo.RecordObject(t, "Build Arena");
        t.position = new Vector3(x, y, t.position.z);
    }

    static TileBase Terrain(int index)
    {
        string path = Art + "Terrain/Tiles/Terrain (32x32)_" + index + ".asset";
        var tile = AssetDatabase.LoadAssetAtPath<TileBase>(path);
        if (tile == null) Debug.LogError("Tile not found: " + path);
        return tile;
    }
}
