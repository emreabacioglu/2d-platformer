using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>Ana menüyü build listesinin başına, Level1'i arkasına ekler. Listedeki diğer sahnelere dokunmaz.</summary>
public static class MenuBuildSetup
{
    [MenuItem("Tools/Add Menu Scenes To Build")]
    static void AddScenes()
    {
        var wanted = new[] { "Assets/Scenes/MainMenu.unity", "Assets/Scenes/Level1.unity" };
        var scenes = new List<EditorBuildSettingsScene>(wanted.Select(path => new EditorBuildSettingsScene(path, true)));
        scenes.AddRange(EditorBuildSettings.scenes.Where(scene => !wanted.Contains(scene.path)));
        EditorBuildSettings.scenes = scenes.ToArray();
        AssetDatabase.SaveAssets();
        Debug.Log("Build listesi: " + string.Join(", ", scenes.Select(scene => scene.path)));
    }
}
