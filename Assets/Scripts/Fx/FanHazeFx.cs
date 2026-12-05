using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Heat haze in a fan's moving air: what's behind the air column wobbles, drifting with the flow, plus a
// few dust motes carried along. Replaces the plain streak sprites. Adds itself to every fan as a level
// loads and tells the full-screen haze pass (Shaders/FxHaze.shader, the "Fx Haze" feature on the 2D
// renderer) where the powered columns are. Delete this file and that feature (or revert its commit) to
// remove it.
public class FanHazeFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
        Shader.SetGlobalFloat(CountId, 0f);
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        foreach (var fan in Fx.InScene<Fan>(scene))
            if (!fan.GetComponent<FanHazeFx>()) fan.gameObject.AddComponent<FanHazeFx>();
    }

    const int MaxColumns = 4; // as many as the shader handles
    static readonly List<FanHazeFx> all = new();
    static readonly Vector4[] rects = new Vector4[MaxColumns], flows = new Vector4[MaxColumns], sizes = new Vector4[MaxColumns];
    static readonly int RectId = Shader.PropertyToID("_HazeRect"), FlowId = Shader.PropertyToID("_HazeFlow"),
        SizeId = Shader.PropertyToID("_HazeSize"), CountId = Shader.PropertyToID("_HazeCount");
    static int sentFrame = -1;

    Fan fan;
    ParticleSystem dust;
    float strength, carry;

    void OnEnable() => all.Add(this);

    void OnDisable()
    {
        all.Remove(this);
        if (all.Count == 0) Shader.SetGlobalFloat(CountId, 0f);
    }

    void Start()
    {
        fan = GetComponent<Fan>();
        // The haze takes over from the plain streaks.
        foreach (var r in GetComponentsInChildren<SpriteRenderer>(true))
            if (r.name == "Streak") r.enabled = false;
        dust = Fx.Sparks(transform, 3);
    }

    void Update()
    {
        bool on = fan.IsPowered;
        strength = Mathf.MoveTowards(strength, on ? 1f : 0f, (on ? 3f : 4f) * Time.deltaTime);
        if (!on) return;

        // Dust motes carried along the air.
        Vector2 dir = fan.AirDirection, side = new(-dir.y, dir.x);
        float across = Mathf.Min(fan.AirSize.x, fan.AirSize.y), along = Mathf.Max(fan.AirSize.x, fan.AirSize.y);
        for (int n = Fx.Count(ref carry, 10f); n > 0; n--)
        {
            Vector2 from = (Vector2)transform.position + side * Random.Range(-0.4f, 0.4f) * across + dir * Random.Range(0f, 0.3f) * along;
            float speed = Random.Range(3f, 6f);
            Fx.Emit(dust, from, dir * speed + side * Random.Range(-0.4f, 0.4f), new Color(0.75f, 0.9f, 1f, 0.45f),
                Random.Range(0.05f, 0.09f), Mathf.Min(1.6f, along * 0.8f / speed));
        }
    }

    // Once a frame, after everything has moved: the powered columns, in screen space, for the shader.
    void LateUpdate()
    {
        if (sentFrame == Time.frameCount) return;
        sentFrame = Time.frameCount;
        var camera = Camera.main;
        int count = 0;
        foreach (var haze in all)
        {
            if (count == MaxColumns || !camera) break;
            if (!haze.fan || haze.strength <= 0f) continue;
            Vector2 half = haze.fan.AirSize * 0.5f;
            Vector3 min = camera.WorldToViewportPoint(haze.fan.AirCenter - half);
            Vector3 max = camera.WorldToViewportPoint(haze.fan.AirCenter + half);
            Vector2 dir = haze.fan.AirDirection;
            bool upright = Mathf.Abs(dir.y) > Mathf.Abs(dir.x);
            rects[count] = new Vector4(min.x, min.y, max.x, max.y);
            flows[count] = new Vector4(dir.x, dir.y, haze.strength, upright ? haze.fan.AirSize.x : haze.fan.AirSize.y);
            sizes[count] = new Vector4(upright ? haze.fan.AirSize.y : haze.fan.AirSize.x, 3f, 0f, 0f);
            count++;
        }
        Shader.SetGlobalVectorArray(RectId, rects);
        Shader.SetGlobalVectorArray(FlowId, flows);
        Shader.SetGlobalVectorArray(SizeId, sizes);
        Shader.SetGlobalFloat(CountId, count);
    }
}
