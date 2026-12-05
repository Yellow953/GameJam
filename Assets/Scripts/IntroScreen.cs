using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Title screen: shows the game name and loads the first level on Space / Enter (or gamepad A / Start).
// Placeholder OnGUI until there's real UI.
public class IntroScreen : MonoBehaviour
{
    [SerializeField] string title = "Untitled Jam Game";
    [SerializeField] string prompt = "Press Space to start";
    [SerializeField] string firstLevel = "Tutorial";

    GUIStyle titleStyle, promptStyle;

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        bool start = (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame))
            || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
        if (start) SceneManager.LoadScene(firstLevel);
        if (kb != null && kb.escapeKey.wasPressedThisFrame) Application.Quit();
    }

    void OnGUI()
    {
        titleStyle ??= new GUIStyle(GUI.skin.label) { fontSize = 64, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        promptStyle ??= new GUIStyle(titleStyle) { fontSize = 26 };

        GUI.Label(new Rect(0f, Screen.height * 0.22f, Screen.width, 90f), title, titleStyle);
        var color = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, 0.55f + 0.45f * Mathf.Sin(Time.time * 3f)); // gentle blink
        GUI.Label(new Rect(0f, Screen.height * 0.72f, Screen.width, 40f), prompt, promptStyle);
        GUI.color = color;
    }
}
