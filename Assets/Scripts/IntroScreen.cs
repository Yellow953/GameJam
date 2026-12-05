using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Welcome screen: Tutorial, Start (levels) and Quit.
// Click a button, or pick with W/S, arrows, d-pad or left stick and confirm with Space / Enter / Cross.
// Placeholder OnGUI until there's real UI.
public class IntroScreen : MonoBehaviour
{
    [SerializeField] string title = "Untitled Jam Game";
    [Tooltip("Scene loaded by Tutorial (Level 0).")]
    [SerializeField] string tutorialScene = "Level0";
    [Tooltip("Scene loaded by Start. It must also be in the Build Settings scene list.")]
    [SerializeField] string firstLevelScene = "Level1";

    static readonly string[] Options = { "Tutorial", "Start", "Quit" };

    int selected;
    bool stickHeld;
    GUIStyle titleStyle, buttonStyle;
    readonly HelpModal help = new();

    bool HasLevels => Application.CanStreamedLevelBeLoaded(firstLevelScene);

    void OnDestroy() => help.Dispose();

    void Update()
    {
        if (help.Poll()) return;

        var kb = Keyboard.current;
        var pad = Gamepad.current;

        int move = 0;
        bool confirm = false;
        if (kb != null)
        {
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) move = -1;
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) move = 1;
            confirm = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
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
        }

        selected = (selected + move + Options.Length) % Options.Length;
        if (confirm) Choose(selected);
    }

    void Choose(int option)
    {
        if (option == 0) SceneManager.LoadScene(tutorialScene);
        else if (option == 1)
        {
            if (HasLevels) SceneManager.LoadScene(firstLevelScene);
        }
        else Quit();
    }

    static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void OnGUI()
    {
        if (help.IsOpen)
        {
            help.Draw(HelpModal.Controls);
            return;
        }

        titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        buttonStyle ??= new GUIStyle(GUI.skin.button) { fontSize = 28, fontStyle = FontStyle.Bold };

        GUI.Label(new Rect(0f, Screen.height * 0.18f, Screen.width, 90f), title, titleStyle);

        var color = GUI.backgroundColor;
        for (int i = 0; i < Options.Length; i++)
        {
            var text = i == 1 && !HasLevels ? "Start (coming soon)" : Options[i];
            GUI.backgroundColor = i == selected ? new Color(0.45f, 0.95f, 0.6f) : color;
            var rect = new Rect(Screen.width * 0.5f - 170f, Screen.height * 0.48f + i * 70f, 340f, 56f);
            if (GUI.Button(rect, i == selected ? $"> {text} <" : text, buttonStyle)) Choose(i);
        }
        GUI.backgroundColor = color;
        help.Draw(HelpModal.Controls);
    }
}
