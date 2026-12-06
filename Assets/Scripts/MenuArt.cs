using System.Collections.Generic;
using UnityEngine;

// Draws menu art laid out as in its Photoshop file (Resources/Menu, exported layer by layer) with OnGUI:
// each layer has its rectangle in the PSD's canvas pixels, and the whole canvas is scaled and placed on
// the screen.
public static class MenuArt
{
    static readonly Dictionary<string, Texture2D> textures = new();

    public static Texture2D Get(string name)
    {
        if (!textures.TryGetValue(name, out var texture) || !texture) textures[name] = texture = Resources.Load<Texture2D>("Menu/" + name);
        return texture;
    }

    // A canvas `size` px big, scaled by `scale` with its top-left corner at `origin` on the screen.
    public struct Canvas
    {
        public Vector2 origin;
        public float scale;

        // Fits the whole canvas on the screen, centred (for a full-screen layout).
        public static Canvas Fit(Vector2 size) => Fit(size, new Rect(0f, 0f, Screen.width, Screen.height));

        public static Canvas Fit(Vector2 size, Rect area)
        {
            float scale = Mathf.Min(area.width / size.x, area.height / size.y);
            return new Canvas { scale = scale, origin = area.center - size * scale * 0.5f };
        }

        // A layer's rectangle (canvas px) on the screen, grown from its centre by `grow`.
        public Rect Place(Rect layer, float grow = 1f)
        {
            var rect = new Rect(origin + layer.position * scale, layer.size * scale);
            if (grow == 1f) return rect;
            var center = rect.center;
            rect.size *= grow;
            rect.center = center;
            return rect;
        }
    }

    // `brightness` below 1 darkens it (an unselected button), `alpha` fades it.
    public static void Draw(string name, Rect screenRect, float brightness = 1f, float alpha = 1f)
    {
        var texture = Get(name);
        if (!texture) return;
        var color = GUI.color;
        GUI.color = new Color(color.r * brightness, color.g * brightness, color.b * brightness, color.a * alpha);
        GUI.DrawTexture(screenRect, texture, ScaleMode.StretchToFill, true);
        GUI.color = color;
    }

    // Covers the whole screen, cropping the edges if the aspect ratio differs (for backgrounds).
    public static void Cover(string name)
    {
        var texture = Get(name);
        if (texture) GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), texture, ScaleMode.ScaleAndCrop, false);
    }

    // Dims the whole screen (behind a modal).
    public static void Dim(float alpha) =>
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, alpha), 0f, 0f);
}
