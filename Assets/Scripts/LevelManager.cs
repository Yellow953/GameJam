using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Level flow: the level is done when every player stands in the goal zone together. R restarts.
// Also draws the tutorial hints (placeholder OnGUI until there's real UI).
public class LevelManager : MonoBehaviour
{
    [SerializeField] PlayerController[] players;
    [SerializeField] Collider2D goalZone;
    [SerializeField] SpriteRenderer goalPlatform;
    [SerializeField] Color completeColor = new(0.45f, 0.95f, 0.6f);
    [SerializeField] string menuScene = "Intro";
    [SerializeField] string[] hints =
    {
        "+   A / D move    W jump    Left Shift dash",
        "-   Left / Right move    Up jump (press again in the air to double jump)",
        "Touch a wire to ride it back and forth. Only your ability gets you off: + dashes, - jumps.",
        "Get both of you onto the middle platform.   R restart   Esc menu",
    };

    public bool IsComplete { get; private set; }

    GUIStyle style, bigStyle;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if (kb != null && kb.escapeKey.wasPressedThisFrame) SceneManager.LoadScene(menuScene);

        if (IsComplete) return;
        foreach (var player in players)
            if (!player.IsGrounded || !goalZone.OverlapPoint(player.transform.position)) return;

        IsComplete = true;
        if (goalPlatform) goalPlatform.color = completeColor;
    }

    void OnGUI()
    {
        style ??= new GUIStyle(GUI.skin.label) { fontSize = 18, fontStyle = FontStyle.Bold };
        bigStyle ??= new GUIStyle(style) { fontSize = 40, alignment = TextAnchor.MiddleCenter };

        float y = 12f;
        foreach (var hint in hints)
        {
            Label(new Rect(16f, y, 1200f, 28f), hint, style);
            y += 26f;
        }
        if (IsComplete)
            Label(new Rect(0f, Screen.height * 0.16f, Screen.width, 60f), "Tutorial complete!  Press R to play again", bigStyle);
    }

    static void Label(Rect rect, string text, GUIStyle style)
    {
        var color = style.normal.textColor;
        style.normal.textColor = new Color(0f, 0f, 0f, 0.5f);
        GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
        style.normal.textColor = Color.white;
        GUI.Label(rect, text, style);
        style.normal.textColor = color;
    }
}
