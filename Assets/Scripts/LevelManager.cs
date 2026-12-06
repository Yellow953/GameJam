using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// Level flow: if the level has plugs, it's done when all of them are plugged in;
// otherwise when every player stands in the goal zone together.
// It's lost if the two players touch: they stick together and freeze. A hazard (a laser) loses it too.
// R restarts.
// A win pops up over the level (Next Level / Play Again / Main Menu); a loss loads the Lose scene.
// Esc (or gamepad Start) pauses: time stops, so everything holds its place until Resume.
// The "?" button (see HelpModal) shows the hints, with time stopped while they're up.
// Also draws the pause menu, from the menu art (Resources/Menu, from pause menu.psd; see MenuArt).
public class LevelManager : MonoBehaviour
{
    [SerializeField] PlayerController[] players;
    [Tooltip("If any are listed, plugging them all in wins and the goal zone is ignored.")]
    [SerializeField] Plug[] plugs;
    [SerializeField] Collider2D goalZone;
    [SerializeField] SpriteRenderer goalPlatform;
    [SerializeField] Color completeColor = new(0.45f, 0.95f, 0.6f);
    [SerializeField] string menuScene = "Intro";
    [Tooltip("Level offered on the win popup. Empty = last level.")]
    [SerializeField] string nextScene = "";
    [SerializeField] string completeMessage = "Level complete!";
    [SerializeField] string loseScene = "Lose";
    [Tooltip("Landmark in the background (Resources/Props: Wheel, Carousel, Tree). Dark while playing, lights up on a win. Empty = none.")]
    [SerializeField] string backgroundProp = "";
    [Tooltip("Seconds to see what happened before the win popup or Lose scene shows.")]
    [SerializeField] float resultDelay = 0.4f;
    [Tooltip("On a win with a background landmark: seconds to admire it lit up, after it has faded in, before the win popup.")]
    [SerializeField] float propHoldSeconds = 2.5f;
    [Tooltip("Extra seconds before the win popup on every win, to enjoy the moment (and the confetti).")]
    [SerializeField] float winPopupExtraDelay = 2f;
    [Tooltip("Seconds the zap plays when the players touch, before the Lose scene loads.")]
    [SerializeField] float collideDelay = 0.6f;
    [Tooltip("Game over when the gap between the two players is this small (world units).")]
    [SerializeField] float glueDistance = 0.1f;
    [Tooltip("What's new in this level, shown under the controls in the help modal. Leave empty for none.")]
    [SerializeField] string[] hints = { };

    static readonly string[] PauseOptions = { "Resume", "Main Menu", "Quit" }; // R still restarts
    // The layout of pause menu.psd, in its 1000 x 1000 canvas pixels.
    static readonly Vector2 PauseCanvasSize = new(1000f, 1000f);
    static readonly Rect PauseFill = new(77, 97, 847, 734), PauseFrame = new(26, 41, 949, 828), PauseTitle = new(315, 410, 371, 62);
    static readonly Rect[] PauseOptionRects = { new(406, 539, 190, 35), new(378, 631, 245, 35), new(445, 727, 112, 38) };
    static readonly string[] PauseOptionArt = { "PauseResume", "PauseMainMenu", "PauseQuit" };

    // Players skip input while paused, and on the frame the game resumes, so the button that
    // picked "Resume" doesn't also jump or dash.
    public static bool InputBlocked => paused || winShown || Time.frameCount <= resumeFrame;
    static bool paused, winShown;
    static int resumeFrame = -1;

    public bool IsComplete { get; private set; }
    public bool IsGameOver { get; private set; }
    // The two players just touched (and lost): effects such as ZapFx listen for this.
    public static event System.Action<PlayerController, PlayerController> PlayersCollided;
    public bool IsPaused => paused;

    int selected;
    bool stickHeld;
    readonly MenuList winMenu = new();
    readonly System.Collections.Generic.List<string> winLabels = new(), winScenes = new();
    string[] winOptions;
    readonly HelpModal help = new();
    bool pausedBeforeHelp;
    BackgroundProp prop;

    void Awake()
    {
        // Pause state is static, so a fresh level always starts running.
        paused = false;
        winShown = false;
        Time.timeScale = 1f;
        Tip.Reset();
        help.Toggled += OnHelpToggled;
        prop = BackgroundProp.Spawn(backgroundProp);
    }

    // Every level opens on the guide, with the game paused until it's closed.
    void Start()
    {
        help.Open();
        Audio.Play("Notification");
    }

    void OnDestroy()
    {
        paused = false;
        winShown = false;
        Time.timeScale = 1f;
        help.Dispose();
    }

    void Update()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;

        // Nothing else reacts while the help modal is up.
        if (help.Poll()) return;

        if (winShown)
        {
            UpdateWinPopup();
            return;
        }

        bool back = paused && pad != null && pad.buttonEast.wasPressedThisFrame; // B / Circle also resumes
        if ((kb != null && kb.escapeKey.wasPressedThisFrame) || (pad != null && pad.startButton.wasPressedThisFrame) || back)
        {
            Audio.UiPanel();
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
        if (plugs != null) foreach (var plug in plugs) plug.Lock();
        if (goalPlatform) goalPlatform.color = completeColor;
        if (prop) prop.Light();
        // A win is final: both players freeze where they are, so nobody can walk off and unplug.
        foreach (var player in players) player.Freeze(player.transform.position);
        // With a landmark in the background: let it fade to its lit drawing, hold a moment, then show the popup.
        Invoke(nameof(ShowResult), (prop ? prop.FadeSeconds + propHoldSeconds : resultDelay) + winPopupExtraDelay);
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
        Audio.Play("SfxPlayersCollide");

        // Close any remaining gap (or overlap) so they visibly stick together.
        Vector2 first = players[0].transform.position;
        Vector2 second = players[1].transform.position;
        float radii = players[0].GetComponent<Collider2D>().bounds.extents.x
            + players[1].GetComponent<Collider2D>().bounds.extents.x;
        Vector2 middle = (first + second) * 0.5f;
        Vector2 apart = first == second ? Vector2.right : (second - first).normalized;

        players[0].Freeze(middle - apart * (radii * 0.5f));
        players[1].Freeze(middle + apart * (radii * 0.5f));
        PlayersCollided?.Invoke(players[0], players[1]);
        Invoke(nameof(ShowResult), Mathf.Max(resultDelay, collideDelay));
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
        if (!IsComplete)
        {
            ResultScreen.LevelScene = SceneManager.GetActiveScene().name;
            LoadScene(loseScene);
            return;
        }

        // A win pops up over the level, which stays frozen behind it.
        winLabels.Clear();
        winScenes.Clear();
        if (!string.IsNullOrEmpty(nextScene)) { winLabels.Add("Next Level"); winScenes.Add(nextScene); }
        winLabels.Add("Play Again");
        winScenes.Add(SceneManager.GetActiveScene().name);
        winLabels.Add("Main Menu");
        winScenes.Add(menuScene);
        winOptions = winLabels.ToArray();
        winMenu.Reset();
        winShown = true;
        Audio.Win(string.IsNullOrEmpty(nextScene));
    }

    void UpdateWinPopup()
    {
        int choice = winMenu.Poll(winOptions.Length);
        if (choice < 0 && winMenu.Back) choice = winOptions.Length - 1; // Esc / B: Main Menu
        if (choice < 0) return;
        Audio.UiClick();
        LoadScene(winScenes[choice]);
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
        if (move != 0) Audio.UiMove();
        if (confirm) Choose(selected);
    }

    void Choose(int option)
    {
        Audio.UiClick();
        if (option == 0) Resume();
        else if (option == 1) LoadScene(menuScene);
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
        if (winShown)
        {
            MenuArt.Dim(0.5f);
            winMenu.Draw("You win!", winOptions, completeMessage);
            return;
        }
        if (paused && !help.IsOpen) DrawPauseMenu();
        help.Draw(hints);
        if (!paused && !help.IsOpen) Tip.Draw();
        // The menu button, top left, opens the pause menu.
        if (!paused && !help.IsOpen && help.DrawMenuButton())
        {
            Audio.UiPanel();
            Pause();
        }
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

    // The warning-sign triangle, most of the screen's height, over the dimmed game. The selected option is
    // drawn bigger, the others a little faded.
    void DrawPauseMenu()
    {
        MenuArt.Dim(0.55f);
        float side = Screen.height * 0.9f;
        var canvas = MenuArt.Canvas.Fit(PauseCanvasSize, new Rect((Screen.width - side) * 0.5f, (Screen.height - side) * 0.5f, side, side));
        MenuArt.Draw("PauseFill", canvas.Place(PauseFill));
        MenuArt.Draw("PauseFrame", canvas.Place(PauseFrame));
        MenuArt.Draw("PauseTitle", canvas.Place(PauseTitle));
        for (int i = 0; i < PauseOptions.Length; i++)
        {
            var area = canvas.Place(PauseOptionRects[i], 1.5f); // easier to click than the text alone
            if (Event.current.type == EventType.MouseMove && area.Contains(Event.current.mousePosition)) selected = i;
            MenuArt.Draw(PauseOptionArt[i], canvas.Place(PauseOptionRects[i], i == selected ? 1.25f : 1f), 1f, i == selected ? 1f : 0.6f);
            if (GUI.Button(area, GUIContent.none, GUIStyle.none)) Choose(i);
        }
    }
}
