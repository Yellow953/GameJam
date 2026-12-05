using UnityEngine;
using UnityEngine.SceneManagement;

// Draws the triangle strip over every platform, wall and ground when a level starts. It only changes
// how they look: colliders are untouched, and nothing in the scene files needs setting up.
public static class PlatformArt
{
    // Thicker blocks, like the ground, repeat the strip in rows no taller than this.
    const float MaxTileHeight = 0.6f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Apply;
        SceneManager.sceneLoaded += Apply;
    }

    static void Apply(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var box in root.GetComponentsInChildren<BoxCollider2D>())
            {
                // Level geometry lives under "Level". Doors keep their own colour so they read as doors.
                var parent = box.transform.parent;
                if (!parent || parent.name != "Level" || box.isTrigger || box.TryGetComponent(out Door _)) continue;
                if (box.TryGetComponent(out SpriteRenderer plain)) Skin(plain);
            }
    }

    static void Skin(SpriteRenderer plain)
    {
        Vector2 size = plain.transform.lossyScale;
        bool upright = size.y > size.x; // walls get the strip turned on its side
        float length = upright ? size.y : size.x;
        float thickness = upright ? size.x : size.y;

        var sprite = ArtSprites.Get("PlatformStrip", Mathf.Min(thickness, MaxTileHeight), new Vector2(0.5f, 0.5f), byHeight: true);
        if (!sprite) return;

        var art = new GameObject("Art").AddComponent<SpriteRenderer>();
        art.transform.SetParent(plain.transform, false);
        // Undo the platform's stretch (the axes swap when the art is turned).
        art.transform.localScale = upright ? new Vector3(1f / size.y, 1f / size.x, 1f) : new Vector3(1f / size.x, 1f / size.y, 1f);
        art.transform.localRotation = Quaternion.Euler(0f, 0f, upright ? 90f : 0f);
        art.sprite = sprite;
        art.drawMode = SpriteDrawMode.Tiled;
        art.size = new Vector2(length, thickness);
        art.sharedMaterial = plain.sharedMaterial;
        art.sortingLayerID = plain.sortingLayerID;
        art.sortingOrder = plain.sortingOrder;
        // The elevator keeps a tint so it still stands out as the part that moves.
        if (plain.TryGetComponent(out Elevator _)) art.color = plain.color;
        plain.enabled = false;
    }
}
