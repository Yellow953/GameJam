using System.Collections.Generic;
using UnityEngine;

// One-time hints that pop up the first time a player meets something new (a button, a wire, a laser...).
// Remembered between runs in PlayerPrefs ("tip_<id>"). Shown one at a time at the bottom of the screen,
// drawn by LevelManager (placeholder OnGUI until there's real UI).
public static class Tip
{
    const float Seconds = 5f;

    static readonly Queue<(string id, string text)> queue = new();
    static readonly HashSet<string> queued = new();
    static string current;
    static float remaining;
    static GUIStyle style;

    // Asks for a tip. Ignored if it was already shown, now or in an earlier run.
    public static void Show(string id, string text)
    {
        if (PlayerPrefs.HasKey("tip_" + id) || !queued.Add(id)) return;
        queue.Enqueue((id, text));
    }

    // A fresh level starts with nothing waiting.
    public static void Reset()
    {
        queue.Clear();
        queued.Clear();
        current = null;
    }

    // Forget everything that was shown, so the tips come back.
    public static void ForgetAll()
    {
        foreach (var id in new[] { "button", "door", "elevator", "wire", "fan", "laser", "plugin", "pickup" })
            PlayerPrefs.DeleteKey("tip_" + id);
        Reset();
    }

    // Call from OnGUI while the game is running (not paused, no modal up).
    public static void Draw()
    {
        if (Event.current.type != EventType.Repaint && Event.current.type != EventType.Layout) return;
        if (current == null)
        {
            if (queue.Count == 0) return;
            var next = queue.Dequeue();
            current = next.text;
            remaining = Seconds;
            PlayerPrefs.SetInt("tip_" + next.id, 1);
            PlayerPrefs.Save();
            Audio.Play("Notification", 0.5f);
        }
        if (Event.current.type == EventType.Repaint) remaining -= Time.unscaledDeltaTime;

        style ??= new GUIStyle(GUI.skin.label) { fontSize = 20, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        style.normal.textColor = Color.white;

        float width = Mathf.Min(760f, Screen.width - 48f);
        float height = style.CalcHeight(new GUIContent(current), width - 40f) + 28f;
        float fade = Mathf.Clamp01(Mathf.Min(remaining, Seconds - remaining) * 4f);
        var rect = new Rect((Screen.width - width) * 0.5f, Screen.height - height - 32f, width, height);

        var previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, fade);
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.12f, 0.08f, 0.18f, 0.9f), 0f, 16f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.86f, 0.3f, 0.8f), 2f, 16f);
        GUI.Label(new Rect(rect.x + 20f, rect.y + 14f, width - 40f, height - 28f), current, style);
        GUI.color = previous;

        if (remaining <= 0f) current = null;
    }
}
