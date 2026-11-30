using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace AnimalFootball.Editor
{
    // One-time import hook. Never overwrites an existing authored scene or an unsaved scene.
    [InitializeOnLoad]
    internal static class FirstImportAuthoring
    {
        static FirstImportAuthoring() { EditorApplication.delayCall += AuthorIfMissing; }
        static void AuthorIfMissing()
        {
            if (Application.isBatchMode || File.Exists(ArenaSceneBuilder.ScenePath) || EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += AuthorIfMissing; return; }
            if (SceneManager.GetActiveScene().isDirty) { Debug.Log("Animal Football: save your current scene, then choose Animal Football > Rebuild Authored Scene and Animations."); return; }
            ArenaSceneBuilder.BuildAll();
        }
    }
}
