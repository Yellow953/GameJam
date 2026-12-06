using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Streaks of air carried along by a powered fan, like its plain streaks but softer: tapered dashes that
// drift out of the fan at the air's speed with a little sway, fading in just past the blades and out
// toward the end of the air, and fading away when the fan switches off instead of vanishing. Takes over
// from the plain streak sprites. Adds itself to every fan as a level loads. Delete this file (or revert
// its commit) to go back to the plain streaks.
public class FanAirFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        foreach (var fan in Fx.InScene<Fan>(scene))
            if (!fan.GetComponent<FanAirFx>()) fan.gameObject.AddComponent<FanAirFx>();
    }

    class Streak
    {
        public SpriteRenderer renderer;
        public float along, across, speed, length, thickness, sway, wobble, phase;
    }

    const float StreaksPerSecondPerUnit = 4f; // across the air's width
    const float StartAlong = 0.5f;            // just past the blades
    static Sprite soft;

    Fan fan;
    readonly List<Streak> streaks = new();
    Material material;
    Color colour = new(0.6f, 0.85f, 1f, 0.35f);
    int sortingLayer, sortingOrder;
    float strength, carry;

    void Start()
    {
        fan = GetComponent<Fan>();
        // Takes over from the plain streaks, keeping their colour, material and place in the drawing order.
        SpriteRenderer plain = null;
        foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.name != "Streak") continue;
            if (!plain) plain = r;
            r.enabled = false;
        }
        material = plain ? plain.sharedMaterial : Fx.Glow;
        if (plain)
        {
            colour = plain.color;
            sortingLayer = plain.sortingLayerID;
            sortingOrder = plain.sortingOrder;
        }
        if (!soft) soft = MakeSoftSprite();
    }

    // A dash with a rounded, brighter head and a long fading tail, soft across.
    static Sprite MakeSoftSprite()
    {
        const int w = 16, h = 64;
        var texture = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Fx Air Streak" };
        var pixels = new Color[w * h];
        for (int y = 0; y < h; y++)
        for (int x = 0; x < w; x++)
        {
            float u = (x + 0.5f) / w, v = (y + 0.5f) / h;            // v: 0 tail, 1 head
            float acrossFade = Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(u * 2f - 1f)), 1.5f);
            float alongFade = Mathf.SmoothStep(0f, 1f, v / 0.7f) * Mathf.SmoothStep(0f, 1f, (1f - v) / 0.12f);
            pixels[y * w + x] = new Color(1f, 1f, 1f, acrossFade * alongFade);
        }
        texture.SetPixels(pixels);
        texture.Apply();
        return Sprite.Create(texture, new Rect(0, 0, w, h), new Vector2(0.5f, 1f), h); // 0.25 x 1 units, pivot at the head
    }

    void Update()
    {
        bool on = fan.IsPowered;
        strength = Mathf.MoveTowards(strength, on ? 1f : 0f, (on ? 4f : 3f) * Time.deltaTime);
        float reach = fan.AirReach, width = fan.AirWidth;
        if (on)
            // More for a long fan so its air stays as busy all the way along.
            for (int n = Fx.Count(ref carry, StreaksPerSecondPerUnit * width * Mathf.Max(1f, reach / 8f)); n > 0; n--)
                Spawn(width);

        Vector2 dir = fan.AirDirection, side = new(-dir.y, dir.x);
        var turn = Quaternion.FromToRotation(Vector3.up, dir);
        foreach (var s in streaks)
        {
            if (!s.renderer.enabled) continue;
            s.along += s.speed * Time.deltaTime;
            if (s.along - s.length > reach || strength <= 0f)
            {
                s.renderer.enabled = false;
                continue;
            }
            float drift = Mathf.Sin(Time.time * s.wobble + s.phase) * s.sway;
            float head = Mathf.Min(s.along, reach);
            s.renderer.transform.SetPositionAndRotation((Vector2)transform.position + dir * head + side * (s.across + drift), turn);
            s.renderer.transform.localScale = new Vector3(s.thickness / soft.bounds.size.x, Mathf.Min(s.length, head - StartAlong + 0.01f), 1f);
            // In past the blades, out over the last stretch of the air (at most 2.5 units, so a long
            // stream stays visible nearly all the way and shows how far it reaches).
            float fadeIn = Mathf.Clamp01((s.along - StartAlong) / 0.8f);
            float fadeOut = Mathf.Clamp01((reach - (s.along - s.length * 0.5f)) / Mathf.Min(reach * 0.35f, 2.5f));
            s.renderer.color = new Color(colour.r, colour.g, colour.b, Mathf.Min(1f, colour.a * 1.7f) * fadeIn * fadeOut * strength);
        }
    }

    void Spawn(float width)
    {
        var s = streaks.Find(x => !x.renderer.enabled);
        if (s == null)
        {
            var r = new GameObject("Fx Air").AddComponent<SpriteRenderer>();
            SceneManager.MoveGameObjectToScene(r.gameObject, gameObject.scene); // not under the fan, so its scale can't stretch them
            r.sprite = soft;
            r.sharedMaterial = material;
            r.sortingLayerID = sortingLayer;
            r.sortingOrder = sortingOrder;
            streaks.Add(s = new Streak { renderer = r });
        }
        s.along = StartAlong;
        s.across = Random.Range(-0.42f, 0.42f) * width;
        s.speed = fan.AirSpeed * Random.Range(0.85f, 1.25f);
        s.length = Random.Range(0.45f, 0.95f) * Mathf.Max(1f, fan.AirSpeed / 7f); // a faster fan, longer streaks
        s.thickness = Random.Range(0.05f, 0.085f);
        s.sway = Random.Range(0.03f, 0.09f);
        s.wobble = Random.Range(3f, 6f);
        s.phase = Random.Range(0f, 6.3f);
        s.renderer.enabled = true;
        s.renderer.transform.localScale = Vector3.zero; // placed on the next update
    }
}
