using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The Win and Lose scenes. The level that just ended fills in the static fields before loading one.
public class ResultScreen : MonoBehaviour
{
    public static string LevelScene, NextScene, Message;

    [SerializeField] string title = "You win!";
    [Tooltip("Offer the next level (Win screen only).")]
    [SerializeField] bool offerNextLevel;
    [SerializeField] string menuScene = "Intro";
    [Tooltip("Full-screen art drawn behind the menu, back to front (optional).")]
    [SerializeField] Texture2D[] backgrounds;

    readonly MenuList menu = new();
    readonly List<string> labels = new();
    readonly List<string> scenes = new();
    string[] options;
    readonly HelpModal help = new();

    void Awake()
    {
        if (offerNextLevel) Add("Next Level", NextScene);
        Add(offerNextLevel ? "Play Again" : "Retry", LevelScene);
        Add("Main Menu", menuScene);
        options = labels.ToArray();
    }

    // Skips options with nowhere to go: no next level, or the scene was opened on its own in the Editor.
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

        int choice = menu.Poll(options.Length);
        if (choice < 0 && menu.Back) choice = options.Length - 1; // Esc / B: Main Menu, the last option
        if (choice < 0) return;
        Audio.UiClick();
        SceneManager.LoadScene(scenes[choice]);
    }

    // The level's art, dimmed, with a soft dark panel behind the title and buttons so the text reads.
    void DrawBackdrop()
    {
        if (backgrounds == null || backgrounds.Length == 0) return;
        var screen = new Rect(0f, 0f, Screen.width, Screen.height);
        foreach (var texture in backgrounds)
            if (texture) GUI.DrawTexture(screen, texture, ScaleMode.ScaleAndCrop, true);
        // A purple tint, then darker edges that fade toward the centre.
        GUI.DrawTexture(screen, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.15f, 0.05f, 0.3f, 0.35f), 0f, 0f);
        for (int i = 0; i < 8; i++)
        {
            float band = Screen.height * (0.32f - 0.04f * i);
            Shade(new Rect(0f, 0f, Screen.width, band), 0.06f);
            Shade(new Rect(0f, Screen.height - band, Screen.width, band), 0.06f);
        }
    }

    static void Shade(Rect rect, float alpha) =>
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0f, 0f, 0f, alpha), 0f, 0f);

    void OnGUI()
    {
        if (help.IsOpen)
        {
            help.Draw(HelpModal.Controls);
            return;
        }

        DrawBackdrop();
        menu.Draw(title, options);
        if (offerNextLevel && !string.IsNullOrEmpty(Message))
            GUI.Label(new Rect(0f, menu.Panel(options.Length).y + 118f, Screen.width, 30f), Message,
                new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter, normal = { textColor = Color.white } });
        help.Draw(HelpModal.Controls);
    }
}
