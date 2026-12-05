using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Level flow: the level is done when every player stands in the goal zone together.
// It's lost if the two players touch: they stick together and freeze. R restarts.
// Also draws the tutorial hints (placeholder OnGUI until there's real UI).
public class LevelManager : MonoBehaviour
{
    [SerializeField] PlayerController[] players;
    [SerializeField] Collider2D goalZone;
    [SerializeField] SpriteRenderer goalPlatform;
    [SerializeField] Color completeColor = new(0.45f, 0.95f, 0.6f);
    [SerializeField] string menuScene = "Intro";
    [Tooltip("Scene loaded with Enter after this level is complete. Empty = last level.")]
    [SerializeField] string nextScene = "";
    [SerializeField] string completeMessage = "Level complete!";
    [Tooltip("Game over when the gap between the two players is this small (world units).")]
    [SerializeField] float glueDistance = 0.1f;
    [SerializeField] string[] hints =
    {
        "+   A / D move    W jump    Left Shift dash",
        "-   Left / Right move    Up jump (press again in the air to double jump)",
        "Touch a wire to ride it back and forth. Only your ability gets you off: + dashes, - jumps.",
        "Get both of you onto the middle platform.   R restart   Esc menu",
    };

    public bool IsComplete { get; private set; }
    public bool IsGameOver { get; private set; }

    bool HasNext => !string.IsNullOrEmpty(nextScene);

    GUIStyle style, bigStyle;

    void Update()
    {
        var kb = Keyboard.current;
        if (kb != null && kb.rKey.wasPressedThisFrame) SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        if (kb != null && kb.escapeKey.wasPressedThisFrame) SceneManager.LoadScene(menuScene);
        if (IsComplete && HasNext && kb != null && (kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame))
            SceneManager.LoadScene(nextScene);

        if (IsComplete || IsGameOver) return;
        foreach (var player in players)
            if (!player.IsGrounded || !goalZone.OverlapPoint(player.transform.position)) return;

        IsComplete = true;
        if (goalPlatform) goalPlatform.color = completeColor;
    }

    // Checked on the physics step so a fast dash can't slip past between frames.
    void FixedUpdate()
    {
        if (IsComplete || IsGameOver || players.Length < 2) return;

        var a = players[0].GetComponent<Collider2D>();
        var b = players[1].GetComponent<Collider2D>();
        var gap = a.Distance(b);
        if (gap.isValid && gap.distance <= glueDistance) GameOver();
    }

    void GameOver()
    {
        IsGameOver = true;

        // Close any remaining gap (or overlap) so they visibly stick together.
        Vector2 first = players[0].transform.position;
        Vector2 second = players[1].transform.position;
        float radii = players[0].GetComponent<Collider2D>().bounds.extents.x
            + players[1].GetComponent<Collider2D>().bounds.extents.x;
        Vector2 middle = (first + second) * 0.5f;
        Vector2 apart = first == second ? Vector2.right : (second - first).normalized;

        players[0].Freeze(middle - apart * (radii * 0.5f));
        players[1].Freeze(middle + apart * (radii * 0.5f));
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
            Label(new Rect(0f, Screen.height * 0.16f, Screen.width, 60f),
                completeMessage + (HasNext ? "  Press Enter for the next level" : "  Press R to play again"), bigStyle);
        if (IsGameOver)
            Label(new Rect(0f, Screen.height * 0.16f, Screen.width, 60f), "Game over!  Press R to try again", bigStyle);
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
