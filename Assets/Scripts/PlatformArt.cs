using UnityEngine;
using UnityEngine.SceneManagement;

// Draws the triangle strip over every platform, wall and ground when a level starts (and as a preview in
// the editor, see ArtLayer). It only changes how they look: colliders are untouched, and nothing in the
// scene files needs setting up.
public static class PlatformArt
{
    // The strip is one row this tall. Thicker blocks, like the ground, get a single row along their top.
    const float MaxTileHeight = 0.6f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Apply;
        SceneManager.sceneLoaded += Apply;
    }

    static void Apply(Scene scene, LoadSceneMode mode) => ApplyTo(scene);

    public static void ApplyTo(Scene scene)
    {
        foreach (var root in scene.GetRootGameObjects())
            foreach (var box in root.GetComponentsInChildren<BoxCollider2D>())
            {
                // Level geometry lives under "Level". Doors keep their own colour so they read as doors.
                var parent = box.transform.parent;
                if (!parent || parent.name != "Level" || box.isTrigger || box.TryGetComponent(out Door _)) continue;
                // Blocks hidden on purpose stay hidden (Level 0's ground, so its background shows).
                if (box.TryGetComponent(out SpriteRenderer plain) && plain.enabled) Skin(plain);
            }
    }

    static void Skin(SpriteRenderer plain)
    {
        Vector2 size = plain.transform.lossyScale;
        bool upright = size.y > size.x; // walls get the strip turned on its side
        float length = upright ? size.y : size.x;
        float thickness = upright ? size.x : size.y;

        // Box parts (the plug boxes, Level 3's chamber) get the box's bar, one row as thick as the part.
        bool boxPart = plain.name.StartsWith("Box ") || plain.name.StartsWith("Plug Box ");
        float rowHeight = boxPart ? thickness : Mathf.Min(thickness, MaxTileHeight);
        var sprite = ArtSprites.Get(boxPart ? "BoxBar" : "PlatformStrip", rowHeight, new Vector2(0.5f, 0.5f), byHeight: true);
        if (!sprite) return;

        var art = ArtLayer.Add(plain.transform, plain);
        // Undo the platform's stretch (the axes swap when the art is turned).
        art.transform.localScale = upright ? new Vector3(1f / size.y, 1f / size.x, 1f) : new Vector3(1f / size.x, 1f / size.y, 1f);
        art.transform.localRotation = Quaternion.Euler(0f, 0f, upright ? 90f : 0f);
        // A row thinner than the block sits along its top surface.
        if (!upright && rowHeight < thickness) art.transform.localPosition = new Vector3(0f, 0.5f - rowHeight * 0.5f / size.y, 0f);
        art.sprite = sprite;
        art.drawMode = SpriteDrawMode.Tiled;
        art.size = new Vector2(length, upright ? thickness : rowHeight);
        // The elevator keeps a tint so it still stands out as the part that moves.
        if (plain.TryGetComponent(out Elevator _)) art.color = plain.color;
        ArtLayer.Hide(plain);
    }
}
