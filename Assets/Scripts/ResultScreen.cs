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

    void OnGUI()
    {
        if (help.IsOpen)
        {
            help.Draw(HelpModal.Controls);
            return;
        }

        menu.Draw(title, options);
        if (offerNextLevel && !string.IsNullOrEmpty(Message))
            GUI.Label(new Rect(0f, Screen.height * 0.35f, Screen.width, 30f), Message,
                new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.MiddleCenter });
        help.Draw(HelpModal.Controls);
    }
}
