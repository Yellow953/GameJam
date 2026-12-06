using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Shared bits for the visual effects in this folder: their materials, spark emitters, and finding things
// in a level. Each effect is its own script that adds itself to a level as it loads (nothing is set up in
// the scenes), so deleting that script, or reverting the commit that added it, removes the effect.
public static class Fx
{
    static readonly Dictionary<string, Material> materials = new();

    // Additive flowing energy (Shaders/FxEnergy) and soft glow dots and rings (Shaders/FxGlow).
    public static Material Energy => Load("FxEnergy");
    public static Material Glow => Load("FxGlow");
    // Oscilloscope-style sine waves for current in a wire (Shaders/FxWaves).
    public static Material Waves => Load("FxWaves");
    // Confetti flipbook particles (Shaders/FxConfetti, Resources/FxConfetti.png).
    public static Material Confetti => Load("FxConfetti");

    static Material Load(string name)
    {
        if (!materials.TryGetValue(name, out var material) || !material) materials[name] = material = Resources.Load<Material>(name);
        return material;
    }

    public static T[] InScene<T>(Scene scene) where T : Component =>
        scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<T>(true)).ToArray();

    public static PlayerController[] Players(Scene scene) => InScene<PlayerController>(scene);

    // A particle system for glowing sparks that a script emits one by one (see Emit), in world space.
    public static ParticleSystem Sparks(Transform parent, int sortingOrder, int maxParticles = 200)
    {
        var go = new GameObject("Fx Sparks");
        go.transform.SetParent(parent, false);
        var system = go.AddComponent<ParticleSystem>();
        system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = system.main;
        main.loop = true;
        main.playOnAwake = false;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.maxParticles = maxParticles;
        var emission = system.emission;
        emission.enabled = false;
        var shape = system.shape;
        shape.enabled = false;
        var fade = system.colorOverLifetime;
        fade.enabled = true;
        var gradient = new Gradient();
        gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(0f, 1f) });
        fade.color = gradient;
        var shrink = system.sizeOverLifetime;
        shrink.enabled = true;
        shrink.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.Linear(0f, 1f, 1f, 0.3f));
        var renderer = go.GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Glow;
        renderer.sortingOrder = sortingOrder;
        system.Play();
        return system;
    }

    // One spark.
    public static void Emit(ParticleSystem system, Vector2 position, Vector2 velocity, Color color, float size, float lifetime)
    {
        var spark = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = velocity,
            startColor = color,
            startSize = size,
            startLifetime = lifetime,
            applyShapeToPosition = false,
        };
        system.Emit(spark, 1);
    }

    // Emits on average `perSecond` sparks per second, frame by frame; returns the fraction carried over.
    public static int Count(ref float carry, float perSecond)
    {
        carry += perSecond * Time.deltaTime;
        int n = Mathf.FloorToInt(carry);
        carry -= n;
        return n;
    }
}
