using UnityEngine;
using UnityEngine.SceneManagement;

// Confetti when a level is won: pieces of a flipbook of shapes (Resources/FxConfetti, 4 x 2) in the game's
// colours rain down from above the screen for a few seconds, swaying and tumbling over in 3D like paper.
// Added to every level as it loads. Delete this file (or revert its commit) to remove it.
public class ConfettiFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        var level = Fx.InScene<LevelManager>(scene);
        if (level.Length == 0) return;
        new GameObject("Fx Confetti").AddComponent<ConfettiFx>().level = level[0];
    }

    const int Burst = 140;           // pieces at the moment of the win
    const float Rain = 70f;          // then pieces per second, for RainSeconds
    const float RainSeconds = 2.5f;
    const int SortingOrder = 30;     // over the level; the win popup (OnGUI) still draws over it
    static readonly Color[] Colours =
    {
        new(0.62f, 0.35f, 1f), new(1f, 0.6f, 0.15f), new(0.35f, 0.85f, 1f), new(1f, 0.88f, 0.25f),
        new(1f, 0.4f, 0.7f), new(0.45f, 1f, 0.55f),
    };

    LevelManager level;
    ParticleSystem confetti;
    bool started;

    void Update()
    {
        if (!started && level && level.IsComplete) Begin();
    }

    void Begin()
    {
        started = true;
        var cam = Camera.main;
        if (!cam) return;
        float height = cam.orthographicSize * 2f, width = height * cam.aspect;
        transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y + height * 0.5f + 0.8f, 0f);

        confetti = gameObject.AddComponent<ParticleSystem>();
        confetti.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var main = confetti.main;
        main.duration = RainSeconds;
        main.loop = false;
        main.useUnscaledTime = true;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(height / 1.8f + 1f, height / 1.2f + 1.5f); // long enough to clear the screen
        main.startSpeed = 0f; // they fall by gravity and drift (velocity below), not along the emitter
        main.startSize = new ParticleSystem.MinMaxCurve(0.3f, 0.52f);
        main.startRotation3D = true;
        main.startRotationX = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationY = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.startRotationZ = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
        main.gravityModifier = 0.12f;
        main.maxParticles = 600;
        var colours = new Gradient();
        var keys = new GradientColorKey[Colours.Length];
        for (int i = 0; i < Colours.Length; i++) keys[i] = new GradientColorKey(Colours[i], i / (Colours.Length - 1f));
        colours.SetKeys(keys, new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) });
        colours.mode = GradientMode.Fixed;
        main.startColor = new ParticleSystem.MinMaxGradient(colours) { mode = ParticleSystemGradientMode.RandomColor };

        var emission = confetti.emission;
        emission.rateOverTime = Rain;
        emission.SetBursts(new[] { new ParticleSystem.Burst(0f, Burst) });

        // A thin strip just above the top of the screen, a little wider than it.
        var shape = confetti.shape;
        shape.shapeType = ParticleSystemShapeType.Box;
        shape.scale = new Vector3(width * 1.1f, 0.2f, 0f);

        var velocity = confetti.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-0.6f, 0.6f);
        velocity.y = new ParticleSystem.MinMaxCurve(-1.2f, -0.4f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f, 0f);

        // Air drag keeps them drifting down slowly instead of dropping.
        var limit = confetti.limitVelocityOverLifetime;
        limit.enabled = true;
        limit.limit = 2.6f;
        limit.dampen = 0.15f;

        // Sway side to side.
        var noise = confetti.noise;
        noise.enabled = true;
        noise.strength = new ParticleSystem.MinMaxCurve(1.2f);
        noise.frequency = 0.35f;
        noise.scrollSpeed = 0.4f;
        noise.separateAxes = true;
        noise.strengthX = new ParticleSystem.MinMaxCurve(1.4f);
        noise.strengthY = new ParticleSystem.MinMaxCurve(0.3f);
        noise.strengthZ = new ParticleSystem.MinMaxCurve(0f);

        // Tumbling over in 3D, so each piece flips like paper.
        var spin = confetti.rotationOverLifetime;
        spin.enabled = true;
        spin.separateAxes = true;
        spin.x = new ParticleSystem.MinMaxCurve(-9f, 9f);
        spin.y = new ParticleSystem.MinMaxCurve(-9f, 9f);
        spin.z = new ParticleSystem.MinMaxCurve(-4f, 4f);

        // Each piece is one random shape from the flipbook.
        var sheet = confetti.textureSheetAnimation;
        sheet.enabled = true;
        sheet.numTilesX = 4;
        sheet.numTilesY = 2;
        sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
        sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 7.999f);

        // Fade out at the very end of their life.
        var fade = confetti.colorOverLifetime;
        fade.enabled = true;
        var alpha = new Gradient();
        alpha.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.85f), new GradientAlphaKey(0f, 1f) });
        fade.color = alpha;

        var renderer = GetComponent<ParticleSystemRenderer>();
        renderer.sharedMaterial = Fx.Confetti;
        renderer.renderMode = ParticleSystemRenderMode.Billboard;
        renderer.alignment = ParticleSystemRenderSpace.World; // so the 3D tumble shows as flipping
        renderer.sortingOrder = SortingOrder;

        confetti.Play();
    }
}
