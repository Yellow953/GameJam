using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

// The Lose scene (a win is a popup in LevelManager), from the game over art (Resources/Menu, from
// game over screen.psd; see MenuArt). The villain shakes left and right in the room and trash-talks in
// a speech bubble, with a different line each time. The level that just ended fills in LevelScene
// before loading it.
public class ResultScreen : MonoBehaviour
{
    public static string LevelScene;

    // What the villain can say. Add, remove or reword freely; long lines wrap and shrink to fit the bubble.
    static readonly string[] Taunts =
    {
        "Tak l disjoncteur...",
        "N2ata3it n2ata3it",
        "Nshaweyto!!",
        "Nzalo dirouwa!!!",
        "Ken lezem t7otto solar...",
        "Tol3it ri7et shawe....",
        "Shou, shaghalto l azan?",
        "Ra7it kahrabit l dawle...",
        "Sarit l se3a 6?",
    };
    static int lastTaunt = -1;

    [SerializeField] string menuScene = "Intro";

    // The layout of game over screen.psd, in its 1920 x 1080 canvas pixels.
    static readonly Vector2 CanvasSize = new(1920f, 1080f);
    static readonly Rect Character = new(725, 405, 470, 473), Bubble = new(448, 83, 452, 384), BubbleText = new(515, 130, 320, 190);
    // The shake pivots on his feet, where he sits on the boxes.
    static readonly Vector2 FeetPivot = new(960f, 873f);
    static readonly Vector2 ButtonSize = new(430f, 96f);
    static readonly Vector2[] ButtonCenters = { new(700f, 960f), new(1220f, 960f) };

    readonly List<string> labels = new();
    readonly List<string> scenes = new();
    readonly HelpModal help = new();
    string taunt;
    int selected;
    bool stickHeld;
    float shown;
    GUIStyle tauntStyle, buttonStyle;

    void Awake()
    {
        Add("Play Again", LevelScene); // first, and selected to start with
        Add("Main Menu", menuScene);

        // A random line, never the same one twice in a row.
        int pick;
        do pick = Random.Range(0, Taunts.Length); while (pick == lastTaunt && Taunts.Length > 1);
        lastTaunt = pick;
        taunt = Taunts[pick];
        shown = Time.unscaledTime;
    }

    // Skips options with nowhere to go (the scene was opened on its own in the Editor).
    void Add(string label, string scene)
    {
        if (string.IsNullOrEmpty(scene)) return;
        labels.Add(label);
        scenes.Add(scene);
    }

    void OnDestroy() => help.Dispose();

    void Update()
    {
        if (help.Poll()) return;

        var kb = Keyboard.current;
        var pad = Gamepad.current;
        int move = 0;
        bool confirm = false, back = false;
        if (kb != null)
        {
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) move = -1;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) move = 1;
            confirm = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            back = kb.escapeKey.wasPressedThisFrame;
        }
        if (pad != null)
        {
            if (pad.dpad.left.wasPressedThisFrame || pad.dpad.up.wasPressedThisFrame) move = -1;
            if (pad.dpad.right.wasPressedThisFrame || pad.dpad.down.wasPressedThisFrame) move = 1;

            // One step per push of the stick.
            Vector2 stick = pad.leftStick.ReadValue();
            float axis = Mathf.Abs(stick.x) >= Mathf.Abs(stick.y) ? stick.x : -stick.y;
            if (!stickHeld && Mathf.Abs(axis) > 0.5f) move = axis > 0f ? 1 : -1;
            stickHeld = Mathf.Abs(axis) > 0.3f;

            confirm |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
            back |= pad.buttonEast.wasPressedThisFrame;
        }

        if (labels.Count == 0) return;
        selected = (selected + move + labels.Count) % labels.Count;
        if (move != 0) Audio.UiMove();
        if (back) Choose(labels.Count - 1); // Esc / B: Main Menu, the last option
        else if (confirm) Choose(selected);
    }

    void Choose(int option)
    {
        Audio.UiClick();
        SceneManager.LoadScene(scenes[option]);
    }

    void OnGUI()
    {
        MenuArt.Cover("GameOverBackground");
        var canvas = MenuArt.Canvas.Fit(CanvasSize);

        DrawCharacter(canvas);
        DrawBubble(canvas);
        if (help.IsOpen)
        {
            help.Draw(HelpModal.Controls);
            return;
        }
        DrawButtons(canvas);
        help.Draw(HelpModal.Controls);
    }

    // Wobbles on his feet: a rocking tilt, a side to side slide and a squash and stretch, each at its own
    // pace so it never settles into a regular pattern, and it swells and eases off.
    void DrawCharacter(MenuArt.Canvas canvas)
    {
        var texture = MenuArt.Get("GameOverCharacter");
        if (!texture) return;

        float t = Time.unscaledTime - shown;
        float swell = 0.7f + 0.3f * Mathf.Sin(t * 1.9f);
        float beat = t * 15f;
        float angle = (Mathf.Sin(beat) * 7f + Mathf.Sin(beat * 2.3f + 1f) * 2.5f) * swell;
        float slide = (Mathf.Sin(beat + 0.9f) * 16f + Mathf.Sin(beat * 3.1f) * 4f) * swell * canvas.scale;
        float squash = 1f + Mathf.Sin(beat * 2f) * 0.03f * swell;

        var pivot = canvas.origin + FeetPivot * canvas.scale;
        var old = GUI.matrix;
        GUI.matrix = Matrix4x4.Translate(new Vector3(slide, 0f, 0f))
            * Matrix4x4.Translate(pivot) * Matrix4x4.Rotate(Quaternion.Euler(0f, 0f, angle)) * Matrix4x4.Scale(new Vector3(1f / squash, squash, 1f)) * Matrix4x4.Translate(-pivot);
        GUI.DrawTexture(canvas.Place(Character), texture, ScaleMode.StretchToFill, true);
        GUI.matrix = old;
    }

    // Pops in a moment after the screen appears, with a little overshoot.
    void DrawBubble(MenuArt.Canvas canvas)
    {
        float t = Mathf.Clamp01((Time.unscaledTime - shown - 0.35f) / 0.35f);
        if (t <= 0f) return;
        float pop = 1f + Mathf.Sin(t * Mathf.PI) * 0.12f;
        float grow = Mathf.Lerp(0.2f, 1f, Mathf.SmoothStep(0f, 1f, t)) * pop;

        // Grows out of the tail, which points at him.
        var tail = canvas.origin + new Vector2(Bubble.xMax - 40f, Bubble.yMax - 10f) * canvas.scale;
        var rect = canvas.Place(Bubble, grow);
        rect.position += (tail - rect.center) * (1f - grow) * 0.5f;
        var old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, Mathf.Clamp01(t * 3f));
        MenuArt.Draw("GameOverBubble", rect);

        if (t >= 1f)
        {
            tauntStyle ??= new GUIStyle(GUI.skin.label) { font = TauntFont(), alignment = TextAnchor.MiddleCenter, wordWrap = true, normal = { textColor = Color.black } };
            var area = canvas.Place(BubbleText);
            // The biggest text that fits the bubble.
            int size = Mathf.RoundToInt(46f * canvas.scale);
            for (; size > 10; size -= 2)
            {
                tauntStyle.fontSize = size;
                if (tauntStyle.CalcHeight(new GUIContent(taunt), area.width) <= area.height) break;
            }
            GUI.Label(area, taunt, tauntStyle);
        }
        GUI.color = old;
    }

    // Comic Sans, like the art. A font file at Resources/Menu/TauntFont (e.g. the free Comic Neue) wins, so
    // it also works on machines without Comic Sans; otherwise the first of these the computer has.
    static Font TauntFont() =>
        Resources.Load<Font>("Menu/TauntFont") ?? Font.CreateDynamicFontFromOSFont(new[] { "Comic Sans MS", "Comic Neue", "Chalkboard SE", "Marker Felt" }, 40);

    void DrawButtons(MenuArt.Canvas canvas)
    {
        buttonStyle ??= new GUIStyle(GUI.skin.label) { fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
        for (int i = 0; i < labels.Count; i++)
        {
            // With one option left it goes in the middle.
            var center = labels.Count == 1 ? new Vector2(960f, ButtonCenters[0].y) : ButtonCenters[i];
            var area = canvas.Place(new Rect(center - ButtonSize * 0.5f, ButtonSize));
            if (Event.current.type == EventType.MouseMove && area.Contains(Event.current.mousePosition)) selected = i;

            bool on = i == selected;
            var rect = on ? Grow(area, 1.08f + Mathf.Sin(Time.unscaledTime * 6f) * 0.02f) : area;
            GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f,
                (on ? new Color(0.95f, 0.2f, 0.5f, 1f) : new Color(0.1f, 0.06f, 0.16f, 0.88f)).linear, 0f, 0f); // .linear: the project is in linear colour space, which would wash these out

            buttonStyle.fontSize = Mathf.RoundToInt(50f * canvas.scale);
            buttonStyle.normal.textColor = new Color(0f, 0f, 0f, 0.6f);
            GUI.Label(new Rect(rect.x + 3f, rect.y + 3f, rect.width, rect.height), labels[i], buttonStyle);
            buttonStyle.normal.textColor = on ? Color.white : new Color(1f, 1f, 1f, 0.8f);
            GUI.Label(rect, labels[i], buttonStyle);

            if (GUI.Button(area, GUIContent.none, GUIStyle.none)) Choose(i);
        }
    }

    static Rect Grow(Rect rect, float scale)
    {
        var center = rect.center;
        rect.size *= scale;
        rect.center = center;
        return rect;
    }
}
