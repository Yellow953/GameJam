using System;
using UnityEngine;
using UnityEngine.InputSystem;

// The "?" button in the top right corner of every screen, and the "How to play" modal it opens.
// H or gamepad Select also open it (placeholder OnGUI until there's real UI).
public class HelpModal : IDisposable
{
    static readonly string[] ColumnNames = { "Keyboard", "Controller" };

    // One list per column, both always visible. Each player has their own controller.
    static readonly string[][] ColumnControls =
    {
        new[]
        {
            "+  A / D move\nW jump\nLeft Shift dash",
            "-  Left / Right move\nUp jump (again in the air to double jump)",
            "Menus: W / S or arrows pick, Space / Enter confirm, Esc back",
            "In a level: R restart, Esc pause, H this guide",
        },
        new[]
        {
            "The first controller plays with the arrows (-), the second with W A D (+).",
            "Move: left stick or d-pad\nJump: Cross (A on Xbox); again in the air to double jump (-)\n+ dash: Square (X on Xbox) or R1",
            "Menus: stick or d-pad pick, Cross (A) confirm, Circle (B) back",
            "In a level: Start pause, Select this guide",
        },
    };

    // Shown on the menu screens, which have no level hints.
    public static readonly string[] NoHints = System.Array.Empty<string>();

    public bool IsOpen { get; private set; }
    // True when the modal opens, false when it closes.
    public event Action<bool> Toggled;

    GUIStyle textStyle, markStyle, headStyle;
    Texture2D badge;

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

    public void Open() { if (!IsOpen) Set(true, false); }

    void Set(bool open, bool sound = true)
    {
        if (sound) Audio.UiPanel();
        IsOpen = open;
        Toggled?.Invoke(open);
    }

    // Call last in OnGUI. Draws the modal if it's open, otherwise the "?" button.
    public void Draw(string[] hints)
    {
        textStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold, wordWrap = true };

        if (IsOpen) DrawPanel(hints);
        else DrawButton();
    }

    void DrawPanel(string[] hints)
    {
        const float padding = 24f, spacing = 12f, titleHeight = 56f, headHeight = 34f, closeHeight = 52f, gap = 24f;
        float width = Mathf.Min(900f, Screen.width - 32f);
        float fullWidth = width - padding * 2f;
        float columnWidth = (fullWidth - gap) * 0.5f;
        headStyle ??= new GUIStyle(textStyle) { fontSize = 20, alignment = TextAnchor.MiddleLeft };
        bool hasHints = hints != null && hints.Length > 0;

        // The two columns are as tall as the longer one.
        float columnsHeight = 0f;
        foreach (var lines in ColumnControls) columnsHeight = Mathf.Max(columnsHeight, StackHeight(lines, columnWidth, spacing));

        float height = padding * 2f + titleHeight + spacing + headHeight + spacing + columnsHeight + closeHeight + spacing;
        if (hasHints) height += headHeight + spacing + StackHeight(hints, fullWidth, spacing);

        var panel = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);
        UiKit.Card(panel);

        float y = panel.y + padding;
        UiKit.Title(new Rect(panel.x, y, width, titleHeight), "How to play");
        y += titleHeight + spacing;

        var gold = new Color(1f, 0.86f, 0.3f);
        for (int i = 0; i < ColumnNames.Length; i++)
        {
            float x = panel.x + padding + i * (columnWidth + gap);
            Label(new Rect(x, y, columnWidth, headHeight), ColumnNames[i], headStyle, gold);
            float cy = y + headHeight + spacing;
            foreach (var line in ColumnControls[i]) cy = Line(x, cy, columnWidth, line, textStyle) + spacing;
        }
        float midX = panel.x + padding + columnWidth + gap * 0.5f;
        Divider(new Rect(midX - 1f, y, 2f, headHeight + spacing + columnsHeight - spacing));
        y += headHeight + spacing + columnsHeight;

        if (hasHints)
        {
            Divider(new Rect(panel.x + padding, y - spacing * 0.5f - 1f, fullWidth, 2f));
            Label(new Rect(panel.x + padding, y, fullWidth, headHeight), "In this level", headStyle, gold);
            y += headHeight + spacing;
            foreach (var hint in hints) y = Line(panel.x + padding, y, fullWidth, hint, textStyle) + spacing;
        }
        if (UiKit.Button(new Rect(panel.center.x - 100f, y, 200f, closeHeight), "Close", false)) Set(false);
    }

    static void Divider(Rect rect) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 1f, 1f, 0.2f), 0f, 0f);

    float StackHeight(string[] lines, float width, float spacing)
    {
        float total = 0f;
        foreach (var line in lines) total += textStyle.CalcHeight(new GUIContent(line), width) + spacing;
        return total;
    }

    static float Line(float x, float y, float width, string text, GUIStyle style)
    {
        float h = style.CalcHeight(new GUIContent(text), width);
        Label(new Rect(x, y, width, h), text, style, Color.white);
        return y + h;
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

    // The menu button in the top left corner: same badge as the "?", with three bars. True when clicked.
    public bool DrawMenuButton()
    {
        if (!badge) badge = MakeBadge(128);

        float size = Mathf.Max(36f, Screen.height * 0.045f);
        var rect = new Rect(16f, 16f, size, size);
        GUI.DrawTexture(rect, badge);

        var previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.9f);
        float barWidth = size * 0.42f, barHeight = Mathf.Max(2f, size * 0.07f), gap = size * 0.14f;
        for (int i = -1; i <= 1; i++)
            GUI.DrawTexture(new Rect(rect.center.x - barWidth * 0.5f, rect.center.y - barHeight * 0.5f + i * gap, barWidth, barHeight), Texture2D.whiteTexture);
        GUI.color = previous;
        return GUI.Button(rect, GUIContent.none, GUIStyle.none);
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

    static void Label(Rect rect, string text, GUIStyle style, Color color)
    {
        // Same color in every state, so the text doesn't change when the mouse is over it.
        void Tint(Color c) => style.normal.textColor = style.hover.textColor = style.active.textColor = style.focused.textColor = c;
        Tint(new Color(0f, 0f, 0f, 0.5f));
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
        Tint(color);
        GUI.Label(rect, text, style);
    }

    public void Dispose()
    {
        if (badge) UnityEngine.Object.Destroy(badge);
    }
}
