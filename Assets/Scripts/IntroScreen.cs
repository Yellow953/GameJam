using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Title screen from the menu art (Resources/Menu, from menu.psd and menu 2.psd): Start (the tutorial, which
// leads into Level 1), Levels (pick a level from numbered squares) and Quit. Click or hover a button, or pick with W/S, arrows, d-pad or left stick and confirm
// with Space / Enter / Cross. Drawn with OnGUI (see MenuArt).
// The first time the game opens, the intro video (StreamingAssets/IntroVideo.mp4) plays before the menu.
// Any key, click or button skips it. Coming back to the menu later doesn't replay it.
public class IntroScreen : MonoBehaviour
{
    [Tooltip("Scene loaded by Start (the tutorial, Level 0, which leads into Level 1). It must also be in the Build Settings scene list.")]
    [SerializeField] string startScene = "Level0";

    const int StartOption = 0, LevelsOption = 1, QuitOption = 2, OptionCount = 3;
    const float ButtonScale = 0.55f; // the menu.psd buttons are big; draw them smaller
    // The layout of menu.psd, in its 1920 x 1080 canvas pixels.
    static readonly Vector2 CanvasSize = new(1920f, 1080f);
    static readonly Rect TitleGlow = new(316, 129, 1279, 264), Title = new(385, 208, 1146, 99);
    // Button and label rects are scaled by ButtonScale around the button centre, then the buttons are stacked.
    // The Levels button from menu 2.psd has its label drawn in, so it is placed by its own size. (Declared
    // before Buttons, which uses it: static fields are set in order.)
    static readonly Rect LevelsButton = Shrink(new(643, 603, 634, 179), 690);
    static readonly Rect[] Buttons = { Shrink(new(608, 484, 705, 199), 520), LevelsButton, Shrink(new(714, 758, 520, 147), 860) };
    static readonly Rect[] Labels = { Shrink(new(679, 523, 558, 115), 520, new(608, 484, 705, 199)), default, Shrink(new(825, 785, 295, 104), 860, new(714, 758, 520, 147)) };
    static readonly string[] ButtonArt = { "MenuStartButton", "MenuLevelsButton", "MenuQuitButton" }, LabelArt = { "MenuStartLabel", null, "MenuQuitLabel" };

    // Scales a rect about its parent button's centre and moves that centre to centreY.
    static Rect Shrink(Rect r, float centreY, Rect? parent = null, float? centreX = null)
    {
        var p = parent ?? r;
        var c = new Vector2(centreX ?? p.center.x, centreY);
        var offset = (r.center - p.center) * ButtonScale;
        var size = r.size * ButtonScale;
        return new Rect(c.x + offset.x - size.x * 0.5f, c.y + offset.y - size.y * 0.5f, size.x, size.y);
    }

    // Level picker (menu 2.psd): a row of numbered squares, 0 (the tutorial) to 5, then Back below. The 0
    // square is drawn to match the PSD's (its font isn't installed). Scenes must be in the Build Settings list.
    static readonly string[] LevelScenes = { "Level0", "Level1", "Level2", "Level3", "Level4", "Level5" };
    static readonly Rect[] LevelButtons = BuildLevelButtons();
    const int BackOption = 6;
    bool pickingLevel;
    int lastSquare;

    // The squares as big as menu 2.psd has them (247 x 228, top at 385, across x 126 to 1856), evenly spaced;
    // Back is a Quit-style button under them.
    static Rect[] BuildLevelButtons()
    {
        var rects = new Rect[LevelScenes.Length + 1];
        const float first = 126f + 247f * 0.5f, last = 1856f - 247f * 0.5f;
        for (int i = 0; i < LevelScenes.Length; i++)
        {
            float x = Mathf.Lerp(first, last, i / (LevelScenes.Length - 1f));
            rects[i] = new Rect(x - 247f * 0.5f, 385f, 247f, 228f);
        }
        rects[BackOption] = Shrink(new(714, 758, 520, 147), 860);
        return rects;
    }

    const string VideoFile = "IntroVideo.mp4";
    static bool videoPlayed;

    int selected;
    bool stickHeld;
    VideoPlayer video;
    RenderTexture videoFrame;
    float videoStarted;

    void Start()
    {
        if (videoPlayed) return;
        videoPlayed = true;
        video = gameObject.AddComponent<VideoPlayer>();
        video.playOnAwake = false;
        video.source = VideoSource.Url;
        video.url = System.IO.Path.Combine(Application.streamingAssetsPath, VideoFile);
        video.audioOutputMode = VideoAudioOutputMode.Direct;
        video.renderMode = VideoRenderMode.RenderTexture;
        videoFrame = new RenderTexture(1920, 1080, 0);
        video.targetTexture = videoFrame;
        video.loopPointReached += _ => EndVideo();
        video.errorReceived += (_, _) => EndVideo(); // a missing or unplayable video just goes to the menu
        video.Play();
        videoStarted = Time.unscaledTime;
        Audio.HoldMusic(true);
    }

    void EndVideo()
    {
        if (!video) return;
        video.Stop();
        Destroy(video);
        video = null;
        if (videoFrame) videoFrame.Release();
        Audio.HoldMusic(false);
    }

    void OnDestroy()
    {
        if (video) Audio.HoldMusic(false);
    }

    // Any key, click or pad button skips the video (after a moment, so the key that launched the game doesn't).
    void UpdateVideo()
    {
        var kb = Keyboard.current;
        var pad = Gamepad.current;
        var mouse = Mouse.current;
        bool skip = (kb != null && kb.anyKey.wasPressedThisFrame)
            || (mouse != null && (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame))
            || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.buttonEast.wasPressedThisFrame || pad.startButton.wasPressedThisFrame));
        if (skip && Time.unscaledTime - videoStarted > 0.3f) EndVideo();
    }

    void Update()
    {
        if (video)
        {
            UpdateVideo();
            return;
        }

        var kb = Keyboard.current;
        var pad = Gamepad.current;

        int move = 0, sideways = 0;
        bool confirm = false;
        if (kb != null)
        {
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) move = -1;
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) move = 1;
            if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame) sideways = -1;
            if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame) sideways = 1;
            confirm = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            if (kb.escapeKey.wasPressedThisFrame)
            {
                if (pickingLevel) selected = BackOption; // Esc jumps to Back; confirm to leave
                else selected = QuitOption; // Esc jumps to Quit; confirm to leave
            }
        }
        if (pad != null)
        {
            if (pad.dpad.up.wasPressedThisFrame) move = -1;
            if (pad.dpad.down.wasPressedThisFrame) move = 1;
            if (pad.dpad.left.wasPressedThisFrame) sideways = -1;
            if (pad.dpad.right.wasPressedThisFrame) sideways = 1;

            // One step per push of the stick.
            var stick = pad.leftStick.ReadValue();
            if (!stickHeld && Mathf.Abs(stick.y) > 0.5f) move = stick.y > 0f ? -1 : 1;
            else if (!stickHeld && Mathf.Abs(stick.x) > 0.5f) sideways = stick.x > 0f ? 1 : -1;
            stickHeld = stick.magnitude > 0.3f;

            confirm |= pad.buttonSouth.wasPressedThisFrame || pad.startButton.wasPressedThisFrame;
        }

        if (pickingLevel)
        {
            // Left/right along the squares, down to Back and up again to the square last picked.
            if (selected < BackOption)
            {
                if (sideways != 0) lastSquare = selected = (selected + sideways + BackOption) % BackOption;
                if (move > 0) selected = BackOption;
            }
            else if (move < 0) selected = lastSquare;
            move += sideways;
        }
        else selected = (selected + move + OptionCount) % OptionCount;
        if (move != 0) Audio.UiMove();
        if (confirm) Choose(selected);
    }

    void Choose(int option)
    {
        Audio.UiClick();
        if (pickingLevel)
        {
            if (option < BackOption) SceneManager.LoadScene(LevelScenes[option]);
            else { pickingLevel = false; selected = LevelsOption; }
            return;
        }
        if (option == StartOption) SceneManager.LoadScene(startScene);
        else if (option == LevelsOption) { pickingLevel = true; selected = lastSquare = 0; }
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
        if (video)
        {
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.blackTexture, ScaleMode.StretchToFill);
            if (video.isPlaying) GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), videoFrame, ScaleMode.ScaleToFit, false);
            return;
        }
        MenuArt.Cover("MenuBackground");
        var canvas = MenuArt.Canvas.Fit(CanvasSize);
        MenuArt.Draw("MenuTitleGlow", canvas.Place(TitleGlow));
        MenuArt.Draw("MenuTitle", canvas.Place(Title));
        var buttons = pickingLevel ? LevelButtons : Buttons;
        for (int i = 0; i < buttons.Length; i++)
        {
            var area = canvas.Place(buttons[i]);
            if (Event.current.type == EventType.MouseMove && area.Contains(Event.current.mousePosition))
            {
                selected = i;
                if (pickingLevel && i < BackOption) lastSquare = i;
            }
            // The selected button a little bigger, the other a little darker.
            float grow = i == selected ? 1.06f : 1f, brightness = i == selected ? 1f : 0.75f;
            if (pickingLevel)
            {
                // The squares have their number drawn in; Back is a Quit-style button with its label.
                MenuArt.Draw(i < BackOption ? "MenuLevelSquare" + i : "MenuQuitButton", canvas.Place(buttons[i], grow), brightness);
                if (i == BackOption) DrawCentred("MenuBackLabel", canvas.Place(buttons[i], grow), brightness);
            }
            else
            {
                MenuArt.Draw(ButtonArt[i], canvas.Place(buttons[i], grow), brightness);
                if (LabelArt[i] != null) MenuArt.Draw(LabelArt[i], canvas.Place(Labels[i], grow), brightness);
            }
            if (GUI.Button(area, GUIContent.none, GUIStyle.none)) Choose(i);
        }
    }

    // A text label image centred on a button, about half its height.
    static void DrawCentred(string label, Rect button, float brightness)
    {
        var tex = MenuArt.Get(label);
        if (!tex) return;
        float h = button.height * 0.5f, w = h * tex.width / tex.height;
        MenuArt.Draw(label, new Rect(button.center.x - w * 0.5f, button.center.y - h * 0.5f, w, h), brightness);
    }
}
