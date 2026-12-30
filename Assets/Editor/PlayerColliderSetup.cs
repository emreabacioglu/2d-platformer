using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>Tools > Use Box Collider On Player: oyuncunun kapsül collider'ını aynı boyutta dikdörtgenle değiştirir.</summary>
public static class PlayerColliderSetup
{
    [MenuItem("Tools/Use Box Collider On Player")]
    static void Apply()
    {
        var player = Object.FindAnyObjectByType<PlayerController>();
        if (player == null || !player.TryGetComponent(out CapsuleCollider2D capsule))
        {
            EditorUtility.DisplayDialog("Player Collider", "No player with a Capsule Collider 2D was found. It may already be a box.", "OK");
            return;
        }

        Undo.IncrementCurrentGroup();
        Undo.SetCurrentGroupName("Use Box Collider On Player");
        // Çok ince yuvarlatma, köşelerin zemindeki ek yerlerine takılmasını önler; dış ölçü değişmez.
        const float edge = 0.015f;
        Vector2 size = capsule.size, offset = capsule.offset;
        Undo.DestroyObjectImmediate(capsule);
        var box = Undo.AddComponent<BoxCollider2D>(player.gameObject);
        box.offset = offset;
        box.size = size - Vector2.one * (edge * 2f);
        box.edgeRadius = edge;
        Undo.CollapseUndoOperations(Undo.GetCurrentGroup());

        EditorSceneManager.MarkSceneDirty(player.gameObject.scene);
        Selection.activeGameObject = player.gameObject;
        Debug.Log("Player now uses a Box Collider 2D. Save the scene (Ctrl+S) to keep it.");
    }

    [MenuItem("Tools/Use Box Collider On Player", true)]
    static bool CanApply() => !EditorApplication.isPlaying;
}
