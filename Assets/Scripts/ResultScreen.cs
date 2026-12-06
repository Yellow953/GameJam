using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// The Lose scene (a win is a popup in LevelManager). The level that just ended fills in LevelScene before loading it.
public class ResultScreen : MonoBehaviour
{
    public static string LevelScene;

    [SerializeField] string title = "Game over";
    [SerializeField] string menuScene = "Intro";

    readonly MenuList menu = new();
    readonly List<string> labels = new();
    readonly List<string> scenes = new();
    string[] options;
    readonly HelpModal help = new();

    void Awake()
    {
        Add("Retry", LevelScene);
        Add("Main Menu", menuScene);
        options = labels.ToArray();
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
        help.Draw(HelpModal.Controls);
    }
}
