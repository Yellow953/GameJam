using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

// Shows the level art in the Scene view outside Play mode (see ArtLayer): when a scene opens, after
// scripts recompile, after leaving Play mode, and from Tools > Refresh Art Preview (use that after
// resizing or adding level pieces). The preview is never saved into the scene.
[InitializeOnLoad]
static class ArtPreview
{
    static ArtPreview()
    {
        EditorSceneManager.sceneOpened += (scene, mode) => Refresh();
        EditorApplication.playModeStateChanged += state =>
        {
            if (state == PlayModeStateChange.ExitingEditMode) ClearAll();
            else if (state == PlayModeStateChange.EnteredEditMode) Refresh();
        };
        EditorApplication.delayCall += Refresh;
    }

    [MenuItem("Tools/Refresh Art Preview")]
    static void Refresh()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (!scene.isLoaded) continue;
            ArtLayer.ClearPreview(scene);
            ArtLayer.ApplyAll(scene);
        }
    }

    static void ClearAll()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++)
        {
            var scene = SceneManager.GetSceneAt(i);
            if (scene.isLoaded) ArtLayer.ClearPreview(scene);
        }
    }
}
