using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.Video;

// Title screen from the menu art (Resources/Menu, from menu.psd): Start (the tutorial, which leads into
// Level 1) and Quit. Click or hover a button, or pick with W/S, arrows, d-pad or left stick and confirm
// with Space / Enter / Cross. Drawn with OnGUI (see MenuArt).
// The first time the game opens, the intro video (StreamingAssets/IntroVideo.mp4) plays before the menu.
// Any key, click or button skips it. Coming back to the menu later doesn't replay it.
public class IntroScreen : MonoBehaviour
{
    [Tooltip("Scene loaded by Start (the tutorial, Level 0, which leads into Level 1). It must also be in the Build Settings scene list.")]
    [SerializeField] string startScene = "Level0";

    const int StartOption = 0, QuitOption = 1, OptionCount = 2;
    // The layout of menu.psd, in its 1920 x 1080 canvas pixels.
    static readonly Vector2 CanvasSize = new(1920f, 1080f);
    static readonly Rect TitleGlow = new(316, 129, 1279, 264), Title = new(385, 208, 1146, 99);
    static readonly Rect[] Buttons = { new(608, 484, 705, 199), new(714, 758, 520, 147) };
    static readonly Rect[] Labels = { new(679, 523, 558, 115), new(825, 785, 295, 104) };
    static readonly string[] ButtonArt = { "MenuStartButton", "MenuQuitButton" }, LabelArt = { "MenuStartLabel", "MenuQuitLabel" };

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

        int move = 0;
        bool confirm = false;
        if (kb != null)
        {
            if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame) move = -1;
            if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame) move = 1;
            confirm = kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame;
            if (kb.escapeKey.wasPressedThisFrame) selected = QuitOption; // Esc jumps to Quit; confirm to leave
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

        selected = (selected + move + OptionCount) % OptionCount;
        if (move != 0) Audio.UiMove();
        if (confirm) Choose(selected);
    }

    void Choose(int option)
    {
        Audio.UiClick();
        if (option == StartOption) SceneManager.LoadScene(startScene);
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
        for (int i = 0; i < OptionCount; i++)
        {
            var area = canvas.Place(Buttons[i]);
            if (Event.current.type == EventType.MouseMove && area.Contains(Event.current.mousePosition)) selected = i;
            // The selected button a little bigger, the other a little darker.
            float grow = i == selected ? 1.06f : 1f, brightness = i == selected ? 1f : 0.75f;
            MenuArt.Draw(ButtonArt[i], canvas.Place(Buttons[i], grow), brightness);
            MenuArt.Draw(LabelArt[i], canvas.Place(Labels[i], grow), brightness);
            if (GUI.Button(area, GUIContent.none, GUIStyle.none)) Choose(i);
        }
    }
}
