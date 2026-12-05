using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Level flow: if the level has plugs, it's done when all of them are plugged in;
// otherwise when every player stands in the goal zone together.
// It's lost if the two players touch: they stick together and freeze. A hazard (a laser) loses it too.
// R restarts.
// Either way the Win or Lose scene follows.
// Esc (or gamepad Start) pauses: time stops, so everything holds its place until Resume.
// The "?" button (see HelpModal) shows the hints, with time stopped while they're up.
// Also draws the pause menu (placeholder OnGUI until there's real UI).
public class LevelManager : MonoBehaviour
{
    [SerializeField] PlayerController[] players;
    [Tooltip("If any are listed, plugging them all in wins and the goal zone is ignored.")]
    [SerializeField] Plug[] plugs;
    [SerializeField] Collider2D goalZone;
    [SerializeField] SpriteRenderer goalPlatform;
    [SerializeField] Color completeColor = new(0.45f, 0.95f, 0.6f);
    [SerializeField] string menuScene = "Intro";
    [Tooltip("Level offered on the Win screen. Empty = last level.")]
    [SerializeField] string nextScene = "";
    [SerializeField] string completeMessage = "Level complete!";
    [SerializeField] string winScene = "Win";
    [SerializeField] string loseScene = "Lose";
    [Tooltip("Seconds to see what happened before the Win or Lose scene loads.")]
    [SerializeField] float resultDelay = 1.2f;
    [Tooltip("Game over when the gap between the two players is this small (world units).")]
    [SerializeField] float glueDistance = 0.1f;
    [SerializeField] string[] hints =
    {
        "+   A / D move    W jump    Left Shift dash",
        "-   Left / Right move    Up jump (press again in the air to double jump)",
        "Touch a wire to ride it back and forth. Only your ability gets you off: + dashes, - jumps.",
        "Get both of you onto the middle platform.   R restart   Esc pause",
    };

    static readonly string[] PauseOptions = { "Resume", "Restart", "Main Menu" };

    // Players skip input while paused, and on the frame the game resumes, so the button that
    // picked "Resume" doesn't also jump or dash.
    public static bool InputBlocked => paused || Time.frameCount <= resumeFrame;
    static bool paused;
    static int resumeFrame = -1;

    public bool IsComplete { get; private set; }
    public bool IsGameOver { get; private set; }
    public bool IsPaused => paused;

    int selected;
    bool stickHeld;
    readonly HelpModal help = new();
    bool pausedBeforeHelp;

    void Awake()
    {
        // Pause state is static, so a fresh level always starts running.
        paused = false;
        Time.timeScale = 1f;
        help.Toggled += OnHelpToggled;
    }

    void OnDestroy()
    {
        paused = false;
        Time.timeScale = 1f;
        help.Dispose();
    }

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;

        // Nothing else reacts while the help modal is up.
        if (help.Poll()) return;

        if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame))
        {
            if (paused) Resume();
            else Pause();
            return;
        }
        if (paused)
        {
            UpdatePauseMenu(kb, pad);
            return;
        }

        if (kb != null && kb.rKey.wasPressedThisFrame) Restart();

        if (IsComplete || IsGameOver) return;
        if (!ObjectiveMet()) return;

        IsComplete = true;
        if (goalPlatform) goalPlatform.color = completeColor;
        // A win is final: both players freeze where they are, so nobody can walk off and unplug.
        foreach (var player in players) player.Freeze(player.transform.position);
        Invoke(nameof(ShowResult), resultDelay);
    }

    bool ObjectiveMet()
    {
        if (plugs != null && plugs.Length > 0)
        {
            foreach (var plug in plugs)
                if (!plug.IsPlugged) return false;
            return true;
        }

        foreach (var player in players)
            if (!player.IsGrounded || !goalZone.OverlapPoint(player.transform.position)) return false;
        return true;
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
        Invoke(nameof(ShowResult), resultDelay);
    }

    // Lost to a hazard such as a laser: both players freeze where they are and the one hit goes dark.
    public void Hazard(PlayerController victim)
    {
        if (IsComplete || IsGameOver) return;
        IsGameOver = true;

        foreach (var player in players) player.Freeze(player.transform.position);
        if (victim.TryGetComponent(out SpriteRenderer sprite)) sprite.color = Color.Lerp(sprite.color, Color.black, 0.6f);
        Invoke(nameof(ShowResult), resultDelay);
    }

    void ShowResult()
    {
        ResultScreen.LevelScene = SceneManager.GetActiveScene().name;
        ResultScreen.NextScene = nextScene;
        ResultScreen.Message = completeMessage;
        LoadScene(IsComplete ? winScene : loseScene);
    }

    void Pause()
    {
        paused = true;
        selected = 0;
        Time.timeScale = 0f; // stops physics, gravity, wires, doors and every timer
    }

    void Resume()
    {
        paused = false;
        resumeFrame = Time.frameCount;
        Time.timeScale = 1f;
    }

    void Restart() => LoadScene(SceneManager.GetActiveScene().name);

    void LoadScene(string scene)
    {
        paused = false;
        Time.timeScale = 1f;
        SceneManager.LoadScene(scene);
    }

    void UpdatePauseMenu(Keyboard kb, Gamepad pad)
    {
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
            float y = pad.leftStick.ReadValue().y;
            if (!stickHeld && Mathf.Abs(y) > 0.5f) move = y > 0f ? -1 : 1;
            stickHeld = Mathf.Abs(y) > 0.3f;
            confirm |= pad.buttonSouth.wasPressedThisFrame;
        }

        selected = (selected + move + PauseOptions.Length) % PauseOptions.Length;
        if (confirm) Choose(selected);
    }

    void Choose(int option)
    {
        if (option == 0) Resume();
        else if (option == 1) Restart();
        else LoadScene(menuScene);
    }

    void OnGUI()
    {
        if (paused && !help.IsOpen) DrawPauseMenu();
        help.Draw(hints);
    }

    // Time stops while the modal is up. Closing goes back to the game, or the pause menu.
    void OnHelpToggled(bool open)
    {
        if (open)
        {
            pausedBeforeHelp = paused;
            if (!paused) Pause();
        }
        else if (!pausedBeforeHelp) Resume();
    }

    void DrawPauseMenu()
    {
        const float width = 360f, padding = 28f, titleHeight = 48f, buttonHeight = 52f, spacing = 12f;
        float height = padding * 2f + titleHeight + PauseOptions.Length * (buttonHeight + spacing);
        var card = new Rect((Screen.width - width) * 0.5f, (Screen.height - height) * 0.5f, width, height);

        UiKit.Card(card);
        UiKit.Title(new Rect(card.x, card.y + padding, width, titleHeight), "Paused");

        float y = card.y + padding + titleHeight + spacing;
        for (int i = 0; i < PauseOptions.Length; i++)
        {
            var rect = new Rect(card.x + padding, y + i * (buttonHeight + spacing), width - padding * 2f, buttonHeight);
            if (UiKit.Button(rect, PauseOptions[i], i == selected)) Choose(i);
        }
    }
}
