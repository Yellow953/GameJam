using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Something that swaps its plain shapes for drawings (from Resources) when a level starts.
public interface IHasArt
{
    void ApplyArt();
}

// Puts the drawings over the plain shapes. While playing that's for real. In the editor, outside Play
// mode, the same drawings are a preview so the Scene view looks like the game: the art objects are
// never saved and the plain shapes are only hidden from rendering, so nothing in the scene file changes.
public static class ArtLayer
{
    public static bool Previewing => !Application.isPlaying;

    // A new child that draws art, matching another renderer's material and sorting. Names start with "Art".
    public static SpriteRenderer Add(Transform parent, Renderer like, string name = "Art")
    {
        var go = new GameObject(name);
        if (Previewing) go.hideFlags = HideFlags.DontSave | HideFlags.NotEditable | HideFlags.HideInHierarchy;
        go.transform.SetParent(parent, false);
        var art = go.AddComponent<SpriteRenderer>();
        if (like)
        {
            art.sharedMaterial = like.sharedMaterial;
            art.sortingLayerID = like.sortingLayerID;
            art.sortingOrder = like.sortingOrder;
        }
        return art;
    }

    // Hides a plain shape that the art replaces.
    public static void Hide(Renderer plain)
    {
        if (Previewing) plain.forceRenderingOff = true;
        else plain.enabled = false;
    }

    // Draws every drawing in a scene: level geometry plus everything that has its own art.
    public static void ApplyAll(Scene scene)
    {
        PlatformArt.ApplyTo(scene);
        foreach (var root in scene.GetRootGameObjects())
            foreach (var part in root.GetComponentsInChildren<IHasArt>(true))
                part.ApplyArt();
    }

    // Takes an editor preview away again and shows the plain shapes.
    public static void ClearPreview(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true)) renderer.forceRenderingOff = false;
            // Only our own art: unsaved objects whose names start with "Art".
            var preview = root.GetComponentsInChildren<Transform>(true)
                .Where(t => (t.hideFlags & HideFlags.DontSaveInEditor) != 0 && t.name.StartsWith("Art")).ToArray();
            foreach (var t in preview)
                if (t) Object.DestroyImmediate(t.gameObject);
        }
    }
}
