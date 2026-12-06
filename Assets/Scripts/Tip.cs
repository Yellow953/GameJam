using System.Collections.Generic;
using UnityEngine;

// One-time hints that pop up the first time a player meets something new (a button, a wire, a laser...).
// Remembered between runs in PlayerPrefs ("tip_<id>"). Shown one at a time at the bottom of the screen,
// drawn by LevelManager (placeholder OnGUI until there's real UI).
public static class Tip
{
    const float Seconds = 4.5f;

    static readonly Queue<(string id, string text)> queue = new();
    static readonly HashSet<string> queued = new();
    static string current;
    static float remaining;
    static GUIStyle style;
    static PlayerController[] players;
    static float bannerY = -1f; // picked once per tip, so it never jumps around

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
        players = null;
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
            bannerY = -1f;
            PlayerPrefs.SetInt("tip_" + next.id, 1);
            PlayerPrefs.Save();
            Audio.Play("Notification", 0.5f);
        }
        if (Event.current.type == EventType.Repaint) remaining -= Time.unscaledDeltaTime;

        style ??= new GUIStyle(GUI.skin.label) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
        style.normal.textColor = Color.white;

        float width = Mathf.Min(560f, Screen.width - 48f);
        float height = style.CalcHeight(new GUIContent(current), width - 40f) + 20f;
        float fade = Mathf.Clamp01(Mathf.Min(remaining, Seconds - remaining) * 4f);
        var rect = new Rect((Screen.width - width) * 0.5f, bannerY >= 0f ? bannerY : bannerY = BannerY(height), width, height);

        var previous = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, fade);
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(0.12f, 0.08f, 0.18f, 0.8f), 0f, 16f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0f, new Color(1f, 0.86f, 0.3f, 0.8f), 2f, 16f);
        GUI.Label(new Rect(rect.x + 20f, rect.y + 10f, width - 40f, height - 20f), current, style);
        GUI.color = previous;

        if (remaining <= 0f) current = null;
    }

    // Sits at the top or bottom edge, whichever is farther from the players, so it never covers them.
    static float BannerY(float height)
    {
        const float margin = 16f;
        float top = margin, bottom = Screen.height - height - margin;
        var cam = Camera.main;
        players ??= Object.FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        if (!cam || players.Length == 0) return top;

        float nearestTop = float.MaxValue, nearestBottom = float.MaxValue;
        foreach (var player in players)
        {
            if (!player) continue;
            float y = Screen.height - cam.WorldToScreenPoint(player.transform.position).y; // GUI y runs downward
            nearestTop = Mathf.Min(nearestTop, Mathf.Abs(y - (top + height)));
            nearestBottom = Mathf.Min(nearestBottom, Mathf.Abs(y - bottom));
        }
        return nearestTop >= nearestBottom ? top : bottom;
    }
}
