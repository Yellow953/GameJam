using UnityEngine;
using UnityEngine.InputSystem;

// A vertical list of buttons for the win and lose screens (placeholder OnGUI until there's real UI).
// Click, or pick with W/S, arrows, d-pad or left stick and confirm with Space / Enter / Cross.
public class MenuList
{
    int selected, clicked = -1;
    bool stickHeld;
    GUIStyle titleStyle, buttonStyle;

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

    // Call from OnGUI.
    public void Draw(string title, string[] options)
    {
        titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 56, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        buttonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 28, fontStyle = FontStyle.Bold };

        GUI.Label(new Rect(0f, Screen.height * 0.22f, Screen.width, 90f), title, titleStyle);

        var color = GUI.backgroundColor;
        for (int i = 0; i < options.Length; i++)
        {
            GUI.backgroundColor = i == selected ? new Color(0.45f, 0.95f, 0.6f) : color;
            var rect = new Rect(Screen.width * 0.5f - 170f, Screen.height * 0.45f + i * 70f, 340f, 56f);
            if (GUI.Button(rect, i == selected ? $"> {options[i]} <" : options[i], buttonStyle)) clicked = i;
        }
        GUI.backgroundColor = color;
    }
}
