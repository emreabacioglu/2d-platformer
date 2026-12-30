using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Ana menüyü build listesinin başına, Room1'i arkasına ekler. Oyunda olmayan Level1'i listeden çıkarır, diğer sahnelere dokunmaz.</summary>
public static class MenuBuildSetup
{
    [MenuItem("Tools/Add Menu Scenes To Build")]
    static void AddScenes()
    {
        var wanted = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Room1.unity" };
        const string unused = "Assets/Scenes/Level1.unity";
        var scenes = new List<EditorBuildSettingsScene>(wanted.Select(path => new EditorBuildSettingsScene(path, true)));
        scenes.AddRange(EditorBuildSettings.scenes.Where(scene => !wanted.Contains(scene.path) && scene.path != unused));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Build listesi: " + string.Join(", ", scenes.Select(scene => scene.path)));
    }
}
