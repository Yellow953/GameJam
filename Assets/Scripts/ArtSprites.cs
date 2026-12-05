using System.Collections.Generic;
using UnityEngine;

// Turns the drawings in Resources into sprites of a chosen size.
public static class ArtSprites
{
    static readonly Dictionary<(string, float), Sprite> cache = new();

    // The sprite is worldWidth units wide (or tall, if byHeight), keeping the drawing's proportions.
    // Returns null if the drawing is missing.
    public static Sprite Get(string name, float worldSize, Vector2 pivot, bool byHeight = false)
    {
        if (cache.TryGetValue((name, worldSize), out var sprite) && sprite) return sprite;
        var texture = Resources.Load<Texture2D>(name);
        if (!texture) return null;
        float pixelsPerUnit = (byHeight ? texture.height : texture.width) / worldSize;
        // FullRect so the sprite can be drawn tiled.
        sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), pivot, pixelsPerUnit, 0, SpriteMeshType.FullRect);
        return cache[(name, worldSize)] = sprite;
    }
}
