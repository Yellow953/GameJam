using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

// Laser effects: energy churning along the beam (bright enough to bloom), sparks gathering at the emitters
// while a laser warns and spraying out while it fires, and a red light at each emitter that pulses with
// the warning and flickers while it's on. Adds itself to every laser as a level loads, plus bloom in
// levels that have lasers. Delete this file (or revert its commit) to remove all of it.
public class LaserFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        var lasers = Fx.InScene<Laser>(scene);
        if (lasers.Length == 0) return;
        foreach (var laser in lasers)
            if (!laser.GetComponent<LaserFx>()) laser.gameObject.AddComponent<LaserFx>();
        AddBloom(scene);
    }

    // Bloom with a high threshold, so only HDR-bright things (the beams) glow.
    static void AddBloom(Scene scene)
    {
        var camera = Fx.InScene<Camera>(scene).FirstOrDefault();
        if (!camera) return;
        camera.GetUniversalAdditionalCameraData().renderPostProcessing = true;
        var go = new GameObject("Fx Bloom");
        SceneManager.MoveGameObjectToScene(go, scene);
        var volume = go.AddComponent<Volume>();
        volume.isGlobal = true;
        volume.priority = 10f;
        var profile = ScriptableObject.CreateInstance<VolumeProfile>();
        var bloom = profile.Add<Bloom>(true);
        bloom.threshold.Override(1.1f);
        bloom.intensity.Override(1.4f);
        bloom.scatter.Override(0.65f);
        volume.sharedProfile = profile;
    }

    static Sprite white;
    static readonly int ColorId = Shader.PropertyToID("_Color"), LengthId = Shader.PropertyToID("_Length"),
        ScrollId = Shader.PropertyToID("_Scroll"), NoiseId = Shader.PropertyToID("_Noise"), CoreId = Shader.PropertyToID("_Core");

    Laser laser;
    SpriteRenderer energy;
    MaterialPropertyBlock block;
    Transform[] emitters;
    Light2D[] lamps;
    ParticleSystem sparks;
    float carry;

    void Start()
    {
        laser = GetComponent<Laser>();
        if (!white) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);

        energy = new GameObject("Fx Energy").AddComponent<SpriteRenderer>();
        energy.transform.SetParent(transform, false);
        energy.transform.localPosition = new Vector3(laser.Length * 0.5f, 0f, 0f);
        energy.transform.localScale = new Vector3(laser.Length, laser.Thickness * 1.8f, 1f);
        energy.sprite = white;
        energy.sharedMaterial = Fx.Energy;
        energy.sortingOrder = 7;
        energy.enabled = false;
        block = new MaterialPropertyBlock();

        emitters = (laser.Lights ?? new SpriteRenderer[0]).Where(l => l).Select(l => l.transform).ToArray();
        lamps = emitters.Select(e =>
        {
            var lamp = new GameObject("Fx Lamp").AddComponent<Light2D>();
            lamp.transform.SetParent(transform, true);
            lamp.transform.position = e.position;
            lamp.lightType = Light2D.LightType.Point;
            lamp.color = laser.Colour;
            lamp.pointLightInnerRadius = 0.2f;
            lamp.pointLightOuterRadius = 3.5f;
            lamp.intensity = 0f;
            return lamp;
        }).ToArray();
        sparks = Fx.Sparks(transform, 10);
    }

    void Update()
    {
        bool on = laser.IsOn, warning = laser.IsWarning;
        float charge = laser.Charge;
        Color hot = Color.Lerp(laser.Colour, Color.white, 0.35f);

        energy.enabled = on;
        if (on)
        {
            energy.GetPropertyBlock(block);
            block.SetColor(ColorId, laser.Colour * 3.5f);
            block.SetFloat(LengthId, laser.Length);
            block.SetFloat(ScrollId, 14f);
            block.SetFloat(NoiseId, 1f);
            block.SetFloat(CoreId, 0.7f);
            energy.SetPropertyBlock(block);
        }

        Vector2 middle = transform.TransformPoint(new Vector3(laser.Length * 0.5f, 0f, 0f));
        for (int i = 0; i < emitters.Length; i++)
        {
            float flicker = 0.75f + 0.5f * Mathf.PerlinNoise(Time.time * 18f, i * 7.3f);
            float pulse = 0.6f + 0.4f * Mathf.Sin(Time.time * (8f + 30f * charge));
            lamps[i].intensity = on ? 1.8f * flicker : warning ? 1.1f * charge * pulse : 0f;

            Vector2 at = emitters[i].position;
            Vector2 into = (middle - at).normalized;
            if (warning)
            {
                // Sparks drawn in toward the emitter from the room side, faster as it charges.
                for (int n = Fx.Count(ref carry, 10f + 50f * charge); n > 0; n--)
                {
                    float spread = Random.Range(-80f, 80f);
                    Vector2 from = at + (Vector2)(Quaternion.Euler(0f, 0f, spread) * into) * Random.Range(0.7f, 1.2f);
                    float life = 0.3f;
                    Fx.Emit(sparks, from, (at - from) / life, hot, Random.Range(0.08f, 0.16f), life);
                }
            }
            else if (on)
            {
                // A spray out of the emitter while it fires.
                for (int n = Fx.Count(ref carry, 30f); n > 0; n--)
                {
                    Vector2 velocity = (Vector2)(Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f)) * into) * Random.Range(2.5f, 6f);
                    Fx.Emit(sparks, at + into * 0.2f, velocity, hot, Random.Range(0.06f, 0.14f), Random.Range(0.15f, 0.35f));
                }
            }
        }
    }
}
