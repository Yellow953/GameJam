using UnityEngine;
using UnityEngine.InputSystem;

// A vertical list of buttons for the win and lose screens (placeholder OnGUI until there's real UI).
// Click, or pick with W/S, arrows, d-pad or left stick and confirm with Space / Enter / Cross.
public class MenuList
{
    int selected, clicked = -1;
    bool stickHeld;
    GUIStyle titleStyle, buttonStyle, panelStyle, subtitleStyle;

    public void Reset()
    {
        selected = 0;
        clicked = -1;
    }

    // Call once per frame. Returns the chosen option, or -1.
    // Esc / B / Circle set Back, so a screen can offer a way out without picking an option.
    public bool Back { get; private set; }

    public int Poll(int count)
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        int move = 0;
        bool confirm = false;
        Back = false;

        if (kb != null)
        {
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) move = -1;
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) move = 1;
            confirm = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            Back = kb.escapeKey.wasPressedThisFrame;
        }
        if (pad != null)
        {
            if (pad.dpad.up.wasPressedThisFrame) move = -1;
            if (pad.dpad.down.wasPressedThisFrame) move = 1;

            // One step per push of the stick.
            float y = pad.leftStick.ReadValue().y;
            if (!stickHeld && Mathf.Abs(y) > 0.5f) move = y > 0f ? -1 : 1;
            stickHeld = Mathf.Abs(y) > 0.3f;

            confirm |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            Back |= pad.buttonEast.wasPressedThisFrame;
        }

        selected = (selected + move + count) % count;
        if (move != 0) Audio.UiMove();
        int result = clicked >= 0 ? clicked : confirm ? selected : -1;
        clicked = -1;
        return result;
    }

    const float ButtonW = 340f, ButtonH = 56f, ButtonGap = 14f, HeaderH = 150f, PadBottom = 36f, PanelW = 460f;
    float shown = -1f;
    Texture2D panelTex, buttonTex, selectedTex;

    // The panel behind the title and buttons, centred on the screen.
    public Rect Panel(int count)
    {
        float h = HeaderH + count * (ButtonH + ButtonGap) + PadBottom;
        return new Rect(Screen.width * 0.5f - PanelW * 0.5f, Screen.height * 0.5f - h * 0.5f, PanelW, h);
    }

    // A rounded box with a border, to stretch as a 9-slice.
    static Texture2D Rounded(Color fill, Color border, int radius, int borderWidth)
    {
        const int size = 64;
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                // Distance outside the rounded rectangle (negative inside).
                float dx = Mathf.Abs(x + 0.5f - size * 0.5f) - (size * 0.5f - radius);
                float dy = Mathf.Abs(y + 0.5f - size * 0.5f) - (size * 0.5f - radius);
                float d = new Vector2(Mathf.Max(dx, 0f), Mathf.Max(dy, 0f)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0f) - radius;
                float inside = Mathf.Clamp01(0.5f - d);
                float rim = Mathf.Clamp01(d + borderWidth + 0.5f);
                var c = Color.Lerp(fill, border, rim);
                c.a *= inside;
                tex.SetPixel(x, y, c);
            }
        tex.Apply();
        return tex;
    }

    // Call from OnGUI.
    public void Draw(string title, string[] options, string subtitle = null)
    {
        panelTex ??= Rounded(new Color(0.13f, 0.07f, 0.2f, 0.9f), new Color(1f, 0.55f, 0.8f, 0.95f), 22, 3);
        buttonTex ??= Rounded(new Color(0.3f, 0.18f, 0.45f, 0.95f), new Color(0.6f, 0.45f, 0.8f, 1f), 14, 2);
        selectedTex ??= Rounded(new Color(0.95f, 0.35f, 0.6f, 1f), new Color(1f, 0.85f, 0.9f, 1f), 14, 3);
        if (titleStyle == null)
        {
            titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 60, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            buttonStyle = new GUIStyle(GUI.skin.button) { fontSize = 28, fontStyle = FontStyle.Bold };
            foreach (var state in new[] { buttonStyle.normal, buttonStyle.hover, buttonStyle.active, buttonStyle.focused })
                state.textColor = Color.white;
            buttonStyle.border = new RectOffset(16, 16, 16, 16);
        }

        // Fade and slide in.
        shown = shown < 0f ? Time.unscaledTime : shown;
        float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((Time.unscaledTime - shown) / 0.45f));
        var oldColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, t);
        float slide = (1f - t) * 30f;

        var panel = Panel(options.Length);
        panel.y += slide;
        // 9-sliced, so the rounded corners keep their shape at any size.
        panelStyle ??= new GUIStyle { border = new RectOffset(26, 26, 26, 26) };
        panelStyle.normal.background = panelTex;
        // GUIStyle.Draw only works while painting; on the other OnGUI passes (layout, mouse, keys) it throws,
        // which skipped the buttons below and lost their clicks.
        if (Event.current.type == EventType.Repaint)
        {
            GUI.color = new Color(1f, 0.4f, 0.75f, 0.2f * t);
            panelStyle.Draw(new Rect(panel.x - 8f, panel.y - 8f, panel.width + 16f, panel.height + 16f), GUIContent.none, false, false, false, false);
        }
        GUI.color = new Color(1f, 1f, 1f, t);
        if (Event.current.type == EventType.Repaint) panelStyle.Draw(panel, GUIContent.none, false, false, false, false);

        // Title with a drop shadow.
        var titleRect = new Rect(panel.x, panel.y + 26f, panel.width, 80f);
        var oldContent = GUI.contentColor;
        GUI.contentColor = new Color(0f, 0f, 0f, 0.6f);
        GUI.Label(new Rect(titleRect.x + 3f, titleRect.y + 4f, titleRect.width, titleRect.height), title, titleStyle);
        GUI.contentColor = new Color(1f, 0.93f, 0.6f);
        GUI.Label(titleRect, title, titleStyle);
        GUI.contentColor = oldContent;

        // A thin divider under the title.
        GUI.DrawTexture(new Rect(panel.x + 60f, panel.y + 112f, panel.width - 120f, 2f), Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.55f, 0.8f, 0.6f), 0f, 0f);

        if (!string.IsNullOrEmpty(subtitle))
        {
            subtitleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, normal = { textColor = new Color(1f, 0.85f, 0.95f) } };
            GUI.Label(new Rect(panel.x, panel.y + 118f, panel.width, 30f), subtitle, subtitleStyle);
        }

        for (int i = 0; i < options.Length; i++)
        {
            bool on = i == selected;
            buttonStyle.normal.background = buttonStyle.hover.background = buttonStyle.active.background = buttonStyle.focused.background = on ? selectedTex : buttonTex;
            var rect = new Rect(panel.center.x - ButtonW * 0.5f, panel.y + HeaderH + i * (ButtonH + ButtonGap), ButtonW, ButtonH);
            if (on) rect = new Rect(rect.x - 6f, rect.y - 2f, rect.width + 12f, rect.height + 4f);
            if (GUI.Button(rect, options[i], buttonStyle)) clicked = i;
        }
        GUI.color = oldColor;
    }
}
