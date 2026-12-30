using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Tilemaps;

/// <summary>
/// Tools > Build Background: Room1 ya da Room2'nin arka planını kurar. Sadece görseldir, collider eklemez.
/// Room1: deniz, ufuk, büyük bulutlar, su parıltıları, uzakta yüzen gemi; küçük bulutlar yukarı kaldırılır.
/// Room2 (mağara): arka taş duvara denizi gösteren iki açıklık, tavandan zincirler ve zemine fıçılar.
/// Tekrar çalıştırılınca eskisini silip yeniden kurar. Build Cave Room arka duvarı baştan boyar, ondan sonra
/// bu araç da tekrar çalıştırılmalıdır.
/// </summary>
public static class BackgroundBuilder
{
    const string Title = "Build Background";
    const string GroupName = "Background Decor";
    const string CloudGroupName = "Small Clouds";
    const string Sea = "Assets/Art/TreasureHunters/Palm Tree Island/Sprites/Background/";
    const string Ship = "Assets/Art/TreasureHunters/Merchant Ship/Sprites/Ship/";
    const string Decor = "Assets/Art/TreasureHunters/Pirate Ship/Sprites/Decorations/";
    const string TilePath = "Assets/Art/TreasureHunters/Palm Tree Island/Sprites/Terrain/Tiles/Terrain (32x32)_";
    const string UnlitPath = "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat";

    const float Ppu = 32f;
    const float HorizonPixel = 87f; // BG Image'de denizin başladığı satır (üstten)

    // Küçük bulutların animasyonu yerel konumu yazar; bu yüzden bulutun kendisi değil üst objesi kaldırılır.
    const float CloudLift = 3.5f;

    // Mağara (karo koordinatları; oda ölçüleri ve karo numaraları CaveRoomBuilder ile aynı).
    const string CaveBackName = "Cave Back";
    const int InnerLeft = -8, InnerRight = 7, InnerBottom = -3, InnerTop = 3;
    const int OpeningBottom = 0, OpeningTop = 2;
    static readonly Vector2Int[] Openings = { new Vector2Int(-2, 2), new Vector2Int(5, 6) }; // ilk ve son sütun
    const int TopTile = 1, FillTile = 12, RightFaceTile = 13, LeftFaceTile = 11;
    const int BottomLeftCorner = 15, BottomRightCorner = 16, BottomFaceTile = 24;
    const float CaveFloorY = -2.9f, CaveCeilingY = 4.1f;

    // Sıralama: BG Image -10, arka palmiyeler ve Cave Back -3, koridor arkası -2, kapılar -1, zemin 0.
    const int SkyOrder = -9, SeaOrder = -8, SailOrder = -7, HullOrder = -6, CaveDecorOrder = -2;

    // Gemi uzakta dursun, düşmanlarla karışmasın diye biraz saydam.
    static readonly Color ShipColor = new Color(1f, 1f, 1f, 0.75f);

    [MenuItem("Tools/Build Background")]
    static void Build()
    {
        var scene = EditorSceneManager.GetActiveScene();
        if (EditorApplication.isPlaying || (scene.name != "Room1" && scene.name != "Room2"))
        {
            EditorUtility.DisplayDialog(Title, "Stop Play Mode and open Room1 or Room2 first.", "OK");
            return;
        }
        bool isCave = scene.name == "Room2";

        var sky = Load(Sea + "BG Image.png");
        var skyFill = Load(Sea + "Additional Sky.png");
        var waterFill = Load(Sea + "Additional Water.png");
        var bigClouds = Load(Sea + "Big Clouds.png");
        var big = LoadFrames(Sea + "Water Reflect Big 0", 4);
        var medium = LoadFrames(Sea + "Water Reflect Medium 0", 4);
        var small = LoadFrames(Sea + "Water Reflect Small 0", 4);
        var hull = LoadFrames(Ship + "Ship/Idle/", 6);
        var sail = LoadFrames(Ship + "Sail/Wind/", 4);
        if (sky == null || skyFill == null || waterFill == null || bigClouds == null ||
            big == null || medium == null || small == null || hull == null || sail == null)
        {
            EditorUtility.DisplayDialog(Title, "A background sprite is missing. See the Console for its path.", "OK");
            return;
        }

        Tilemap caveBack = null;
        TileBase[] tiles = null;
        Sprite[] chain = null;
        Sprite barrel = null;
        Material unlit = null;
        if (isCave)
        {
            var backObject = GameObject.Find(CaveBackName);
            caveBack = backObject != null ? backObject.GetComponent<Tilemap>() : null;
            tiles = LoadTiles();
            chain = LoadFrames(Decor + "Chains/Big/0", 8);
            barrel = Load(Decor + "Barrels and Bottles/01.png");
            unlit = AssetDatabase.LoadAssetAtPath<Material>(UnlitPath);
            if (caveBack == null || tiles == null || chain == null || barrel == null || unlit == null)
            {
                EditorUtility.DisplayDialog(Title, "\"Cave Back\" or an asset for the cave background is missing in Room2. See the Console.", "OK");
                return;
            }
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName(Title);

        var old = GameObject.Find(GroupName);
        if (old != null) Undo.DestroyObjectImmediate(old);
        var root = new GameObject(GroupName);
        Undo.RegisterCreatedObjectUndo(root, Title);

        if (isCave)
        {
            // Gökyüzü sadece açıklıkların arkasında: duvar ve tavan karolarının saydam kenarlarından ışık sızmasın.
            const float horizon = 0.9f;
            float skyTop = horizon + HorizonPixel / Ppu;
            AddBand(root, "Sky", sky, skyTop - sky.bounds.size.y, skyTop, 5.5f).transform.position += Vector3.right * 2f;
            Add(root, "Big Clouds", bigClouds, 0.5f, horizon + bigClouds.bounds.extents.y, SeaOrder);
            AddLoop(root, "Water Reflect Medium", medium, 0.8f, 0.5f, SeaOrder, 0.25f);
            AddLoop(root, "Water Reflect Small", small, 6f, 0.6f, SeaOrder, 0.25f);
            AddShip(root, hull, sail, -1f, horizon, -4.5f, 9f);
            // Oda ışığı kısık; dışarısı gündüz görünsün diye deniz ve gökyüzü ışıktan etkilenmez.
            foreach (var sr in root.GetComponentsInChildren<SpriteRenderer>()) sr.sharedMaterial = unlit;

            CutOpenings(caveBack, tiles);

            foreach (float x in new[] { -5.5f, -2.6f, 3.9f })
                AddLoop(root, "Chain", chain, x, CaveCeilingY - chain[0].bounds.extents.y, CaveDecorOrder, 0.15f);
            foreach (float x in new[] { -5.3f, -4.5f, 4.8f })
                Add(root, "Barrel", barrel, x, CaveFloorY + barrel.bounds.extents.y, CaveDecorOrder);
        }
        else
        {
            const float horizon = -0.9f;
            BuildSea(root, sky, skyFill, waterFill, horizon, 21f);
            for (int i = -1; i <= 1; i++)
                Add(root, "Big Clouds", bigClouds, i * bigClouds.bounds.size.x, horizon + bigClouds.bounds.extents.y, SeaOrder);
            AddLoop(root, "Water Reflect Big", big, 0f, -1.45f, SeaOrder, 0.25f);
            AddLoop(root, "Water Reflect Medium", medium, -5f, -2.3f, SeaOrder, 0.25f);
            AddLoop(root, "Water Reflect Medium", medium, 4.2f, -2.45f, SeaOrder, 0.25f);
            AddLoop(root, "Water Reflect Small", small, -2.4f, -2.1f, SeaOrder, 0.25f);
            AddLoop(root, "Water Reflect Small", small, 2.3f, -1.95f, SeaOrder, 0.25f);
            AddShip(root, hull, sail, -3f, horizon, -10f, 10f);
            LiftSmallClouds();
        }

        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());
        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("Background built. Save the scene (Ctrl+S) to keep it, or press Ctrl+Z to undo it.");
    }

    // Gökyüzü ve deniz düz yatay şeritlerden oluşur; sadece yatay esnetmek görüntüyü bozmaz.
    static void BuildSea(GameObject root, Sprite sky, Sprite skyFill, Sprite waterFill, float horizon, float halfWidth)
    {
        float skyTop = horizon + HorizonPixel / Ppu;
        float skyBottom = skyTop - sky.bounds.size.y;
        AddBand(root, "Sky", sky, skyBottom, skyTop, halfWidth);
        // Aynı renkteki dolgular, ek yerinde çizgi görünmesin diye biraz bindirilir.
        AddBand(root, "Sky Top", skyFill, skyTop - 0.5f, skyTop + 8f, halfWidth);
        AddBand(root, "Sea Bottom", waterFill, skyBottom - 8f, skyBottom + 0.5f, halfWidth);
    }

    static void AddShip(GameObject root, Sprite[] hull, Sprite[] sail, float x, float horizon, float minX, float maxX)
    {
        float y = horizon + 0.1f;
        var ship = new GameObject("Far Ship");
        ship.transform.SetParent(root.transform);
        ship.transform.position = new Vector3(x, y, 0f);
        var drift = ship.AddComponent<BackgroundDrift>();
        drift.minX = minX;
        drift.maxX = maxX;
        AddLoop(ship, "Hull", hull, x, y, HullOrder, 0.15f).color = ShipColor;
        AddLoop(ship, "Sail", sail, x, y + 36f / Ppu, SailOrder, 0.15f).color = ShipColor;
    }

    // Arka duvarı önce düz taşla doldurur, sonra açıklıkları kenar karolarıyla birlikte açar.
    static void CutOpenings(Tilemap back, TileBase[] tiles)
    {
        Undo.RegisterCompleteObjectUndo(back, Title);
        for (int x = InnerLeft; x <= InnerRight; x++)
            for (int y = InnerBottom; y <= InnerTop; y++)
                back.SetTile(new Vector3Int(x, y, 0), tiles[FillTile]);

        foreach (var opening in Openings)
        {
            int left = opening.x - 1, right = opening.y + 1, below = OpeningBottom - 1, above = OpeningTop + 1;
            for (int x = opening.x; x <= opening.y; x++)
            {
                for (int y = OpeningBottom; y <= OpeningTop; y++) back.SetTile(new Vector3Int(x, y, 0), null);
                back.SetTile(new Vector3Int(x, below, 0), tiles[TopTile]);
                back.SetTile(new Vector3Int(x, above, 0), tiles[BottomFaceTile]);
            }
            for (int y = OpeningBottom; y <= OpeningTop; y++)
            {
                back.SetTile(new Vector3Int(left, y, 0), tiles[RightFaceTile]);
                back.SetTile(new Vector3Int(right, y, 0), tiles[LeftFaceTile]);
            }
            back.SetTile(new Vector3Int(left, below, 0), tiles[BottomLeftCorner]);
            back.SetTile(new Vector3Int(right, below, 0), tiles[BottomRightCorner]);
        }
    }

    // Dizinin indeksi karo numarasıdır; sadece kullanılanlar yüklenir.
    static TileBase[] LoadTiles()
    {
        var tiles = new TileBase[BottomFaceTile + 1];
        foreach (int i in new[] { TopTile, FillTile, RightFaceTile, LeftFaceTile, BottomLeftCorner, BottomRightCorner, BottomFaceTile })
        {
            tiles[i] = AssetDatabase.LoadAssetAtPath<TileBase>(TilePath + i + ".asset");
            if (tiles[i] == null)
            {
                Debug.LogError("Tile not found: " + TilePath + i + ".asset");
                return null;
            }
        }
        return tiles;
    }

    static void LiftSmallClouds()
    {
        // İkinci çalıştırmada bulutlar zaten bu objenin altındadır.
        if (GameObject.Find(CloudGroupName) != null) return;
        var group = new GameObject(CloudGroupName);
        Undo.RegisterCreatedObjectUndo(group, Title);
        for (int i = 1; i <= 3; i++)
        {
            var cloud = GameObject.Find("Small Cloud " + i);
            if (cloud != null) Undo.SetTransformParent(cloud.transform, group.transform, Title);
        }
        // Bulutlar bağlandıktan sonra kaldırılır: yerel konumları, yani animasyonları değişmez.
        group.transform.position = new Vector3(0f, CloudLift, 0f);
    }

    static SpriteRenderer AddBand(GameObject parent, string name, Sprite sprite, float bottom, float top, float halfWidth)
    {
        var sr = Add(parent, name, sprite, 0f, (bottom + top) / 2f, SkyOrder);
        sr.transform.localScale = new Vector3(halfWidth * 2f / sprite.bounds.size.x, (top - bottom) / sprite.bounds.size.y, 1f);
        return sr;
    }

    static SpriteRenderer AddLoop(GameObject parent, string name, Sprite[] frames, float x, float y, int order, float frameTime)
    {
        var sr = Add(parent, name, frames[0], x, y, order);
        var loop = sr.gameObject.AddComponent<SpriteLoop>();
        loop.frames = frames;
        loop.frameTime = frameTime;
        return sr;
    }

    static SpriteRenderer Add(GameObject parent, string name, Sprite sprite, float x, float y, int order)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent.transform);
        go.transform.position = new Vector3(x, y, 0f);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = order;
        return sr;
    }

    static Sprite[] LoadFrames(string prefix, int count)
    {
        var frames = new Sprite[count];
        for (int i = 0; i < count; i++)
        {
            frames[i] = Load(prefix + (i + 1) + ".png");
            if (frames[i] == null) return null;
        }
        return frames;
    }

    static Sprite Load(string path)
    {
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
        if (sprite == null) Debug.LogError("Sprite not found: " + path);
        return sprite;
    }
}
