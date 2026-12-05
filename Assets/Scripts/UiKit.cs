using UnityEngine;

// Shared look for the modals: rounded dark cards and flat buttons (placeholder OnGUI until there's real UI).
public static class UiKit
{
    static readonly Color Ink = new(0.12f, 0.08f, 0.18f);
    static readonly Color Accent = new(1f, 0.86f, 0.3f);

    static GUIStyle title, button;

    // Dims the screen behind a modal and draws its card.
    public static void Card(Rect rect)
    {
        Fill(new Rect(0f, 0f, Screen.width, Screen.height), new Color(0.05f, 0.03f, 0.08f, 0.65f), 0f);
        Fill(new Rect(rect.x, rect.y + 8f, rect.width, rect.height), new Color(0f, 0f, 0f, 0.35f), 20f); // shadow
        Fill(rect, new Color(Ink.r, Ink.g, Ink.b, 0.96f), 20f);
        Outline(rect, new Color(1f, 1f, 1f, 0.15f), 20f);
    }

    public static void Title(Rect rect, string text)
    {
        title ??= new GUIStyle(GUI.skin.label) { fontSize = 32, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        SetColor(title, Color.white);
        GUI.Label(rect, text, title);
    }

    // Filled with the accent color when selected, faint otherwise. True when clicked.
    public static bool Button(Rect rect, string text, bool selected)
    {
        button ??= new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
        bool hover = rect.Contains(Event.current.mousePosition);

        Fill(rect, selected ? Accent : new Color(1f, 1f, 1f, hover ? 0.16f : 0.07f), 12f);
        SetColor(button, selected ? Ink : new Color(1f, 1f, 1f, 0.85f));
        GUI.Label(rect, text, button);
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
    }

    // Same color in every state, so the skin's own hover color never shows through.
    static void SetColor(GUIStyle style, Color color) =>
        style.normal.textColor = style.hover.textColor = style.active.textColor = color;

    static void Fill(Rect rect, Color color, float radius) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 0f, radius);

    static void Outline(Rect rect, Color color, float radius) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, color, 1.5f, radius);
}
