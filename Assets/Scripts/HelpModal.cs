using System;
using UnityEngine;
using UnityEngine.InputSystem;

// The "?" button in the top right corner of every screen, and the "How to play" modal it opens.
// H or gamepad Select also open it (placeholder OnGUI until there's real UI).
public class HelpModal : IDisposable
{
    // For the menu screens; levels list their own hints.
    public static readonly string[] Controls =
    {
        "+   A / D move    W jump    Left Shift dash",
        "-   Left / Right move    Up jump (press again in the air to double jump)",
        "Plug in to win. Don't touch each other!",
        "In a level:   R restart   Esc pause",
    };

    public bool IsOpen { get; private set; }
    // True when the modal opens, false when it closes.
    public event Action<bool> Toggled;

    GUIStyle textStyle, titleStyle, buttonStyle, markStyle;
    Texture2D badge;
    static Texture2D dim;

    // Call first thing in Update. True means the modal took this frame's input.
    public bool Poll()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        bool helpKey = (kb != null && kb.hKey.wasPressedThisFrame) || (pad != null && pad.selectButton.wasPressedThisFrame);

        if (!IsOpen)
        {
            if (helpKey) Set(true);
            return helpKey;
        }

        if (helpKey || (kb != null && (kb.escapeKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.spaceKey.wasPressedThisFrame))
            || (pad != null && (pad.startButton.wasPressedThisFrame || pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame)))
            Set(false);
        return true;
    }

    void Set(bool open)
    {
        IsOpen = open;
        Toggled?.Invoke(open);
    }

    // Call last in OnGUI. Draws the modal if it's open, otherwise the "?" button.
    public void Draw(string[] hints)
    {
        textStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true };
        titleStyle ??= new GUIStyle(textStyle) { fontSize = 40, alignment = TextAnchor.MiddleCenter };
        buttonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 28, fontStyle = FontStyle.Bold };

        if (IsOpen) DrawPanel(hints);
        else DrawButton();
    }

    void DrawPanel(string[] hints)
    {
        const float padding = 24f, spacing = 12f, titleHeight = 56f, closeHeight = 56f;
        float width = Mathf.Min(720f, Screen.width - 32f);
        float textWidth = width - padding * 2f;

        float height = padding * 2f + titleHeight + closeHeight + spacing;
        foreach (var hint in hints) height += textStyle.CalcHeight(new GUIContent(hint), textWidth) + spacing;

        var panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        DrawDim();
        GUI.Box(panel, GUIContent.none);
        GUI.Box(panel, GUIContent.none); // twice: the default box is very see-through

        float y = panel.y + padding;
        Label(new Rect(panel.x, y, width, titleHeight), "How to play", titleStyle);
        y += titleHeight + spacing;
        foreach (var hint in hints)
        {
            float h = textStyle.CalcHeight(new GUIContent(hint), textWidth);
            Label(new Rect(panel.x + padding, y, textWidth, h), hint, textStyle);
            y += h + spacing;
        }
        if (GUI.Button(new Rect(panel.center.x - 100f, y, 200f, closeHeight), "Close", buttonStyle)) Set(false);
    }

    // Our own badge: the default button skin is see-through and gets lost against the level art.
    void DrawButton()
    {
        if (!badge) badge = MakeBadge(128);

        float size = Mathf.Max(36f, Screen.height * 0.045f);
        var rect = new Rect(Screen.width - size - 16f, 16f, size, size);
        GUI.DrawTexture(rect, badge);

        markStyle ??= new GUIStyle(textStyle) { fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleCenter, wordWrap = false };
        markStyle.fontSize = Mathf.RoundToInt(size * 0.55f);
        markStyle.normal.textColor = markStyle.hover.textColor = new Color(1f, 1f, 1f, 0.9f);
        GUI.Label(rect, "?", markStyle);
        if (GUI.Button(rect, GUIContent.none, GUIStyle.none)) Set(true);
    }

    // A soft dark disc with a thin light rim.
    static Texture2D MakeBadge(int size)
    {
        var texture = new Texture2D(size, size) { wrapMode = TextureWrapMode.Clamp };
        var rim = new Color(1f, 1f, 1f, 0.5f);
        var fill = new Color(0.12f, 0.08f, 0.18f, 0.6f);
        float radius = size * 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(radius, radius));
                var color = Color.Lerp(fill, rim, d - radius * 0.93f);
                color.a *= Mathf.Clamp01(radius - d);
                texture.SetPixel(x, y, color);
            }
        texture.Apply();
        return texture;
    }

    public static void DrawDim()
    {
        if (!dim)
        {
            dim = new Texture2D(1, 1);
            dim.SetPixel(0, 0, new Color(0f, 0f, 0f, 0.55f));
            dim.Apply();
        }
        GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), dim);
    }

    public static void Label(Rect rect, string text, GUIStyle style)
    {
        var color = style.normal.textColor;
        style.normal.textColor = new Color(0f, 0f, 0f, 0.5f);
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
        style.normal.textColor = Color.white;
        GUI.Label(rect, text, style);
        style.normal.textColor = color;
    }

    public void Dispose()
    {
        if (badge) UnityEngine.Object.Destroy(badge);
    }
}
