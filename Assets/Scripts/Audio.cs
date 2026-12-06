using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// All the game's sound. Clips live in Resources/Audio and are played by name: Audio.Play("SfxDash").
// A hidden object that survives scene loads (made on its own at startup, nothing is set up in the scenes)
// plays the music for whichever scene is showing: the title music on Intro, one level track across every
// level (it keeps going through restarts and level changes), and a jingle on Lose (Win sounds are played by Audio.Win).
// AudioSources keep playing while the game is paused (Time.timeScale = 0).
public class Audio : MonoBehaviour
{
    const float MusicVolume = 0.5f, SfxVolume = 0.8f;

    static Audio instance;
    static readonly Dictionary<string, AudioClip> clips = new();

    AudioSource music, sfx;
    bool musicHeld;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Create()
    {
        var go = new GameObject("Audio") { hideFlags = HideFlags.HideInHierarchy };
        DontDestroyOnLoad(go);
        instance = go.AddComponent<Audio>();
    }

    void Awake()
    {
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.volume = MusicVolume;
        sfx = gameObject.AddComponent<AudioSource>();
        sfx.playOnAwake = false;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    void Start() => OnSceneLoaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);

    void OnDestroy() => SceneManager.sceneLoaded -= OnSceneLoaded;

    void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        string name = scene.name;
        if (name == "Intro") PlayMusic("MusicMainMenu", true);
        else if (name == "Lose") PlayMusic("MusicLose", false);
        else if (name.StartsWith("Level")) PlayMusic("MusicLevel", true);
    }

    // Holds the music (and picks it up again) while something else, such as the intro video, has the sound.
    public static void HoldMusic(bool hold)
    {
        if (!instance) return;
        instance.musicHeld = hold;
        if (hold) instance.music.Pause();
        else if (instance.music.clip) instance.music.Play(); // the menu track starts from its beginning
    }

    // Starts a track unless it's already the one playing, so restarting a level doesn't restart its music.
    void PlayMusic(string clipName, bool loop)
    {
        var clip = Load(clipName);
        if (!clip) return;
        if (music.isPlaying && music.clip == clip && music.loop == loop) return;
        music.clip = clip;
        music.loop = loop;
        if (!musicHeld) music.Play();
    }

    static AudioClip Load(string name)
    {
        if (!clips.TryGetValue(name, out var clip) || !clip) clips[name] = clip = Resources.Load<AudioClip>("Audio/" + name);
        return clip;
    }

    // One-shot sound effect. Overlapping calls mix together.
    public static void Play(string clipName, float volume = 1f)
    {
        var clip = Load(clipName);
        if (clip && instance) instance.sfx.PlayOneShot(clip, volume * SfxVolume);
    }

    // The same, picking at random from a few variations.
    public static void PlayAny(float volume, params string[] clipNames) => Play(clipNames[Random.Range(0, clipNames.Length)], volume);

    // The win jingle and cheer, over the level (the level music stops). The long cheer is for the last level.
    public static void Win(bool lastLevel)
    {
        if (!instance) return;
        instance.music.Stop();
        Play("EndResult");
        Play(lastLevel ? "SfxCheerWin" : "SfxCheerWin2");
    }

    // Menu sounds, shared by every screen.
    public static void UiMove() => Play("UiHover", 0.6f);
    public static void UiClick() => Play("UiClick");
    public static void UiPanel() => Play("Swipe", 0.7f);
}
