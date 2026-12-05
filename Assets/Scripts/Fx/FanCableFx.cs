using UnityEngine;
using UnityEngine.SceneManagement;

// Power flowing along a fan's cable (its "Fan Link" line, from the power wire to the fan) while the fan
// is on, with a little crackle of sparks as each pulse reaches the fan. Adds itself to every fan with a cable as a level loads. Delete this file (or revert its commit)
// to remove it.
public class FanCableFx : MonoBehaviour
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
            if (fan.transform.Find("Fan Link") && !fan.GetComponent<FanCableFx>()) fan.gameObject.AddComponent<FanCableFx>();
    }

    static readonly int ColorId = Shader.PropertyToID("_Color"), LengthId = Shader.PropertyToID("_Length"),
        ScrollId = Shader.PropertyToID("_Scroll"), PhaseId = Shader.PropertyToID("_Phase"), NoiseId = Shader.PropertyToID("_Noise"), PulseId = Shader.PropertyToID("_Pulse"),
        SpacingId = Shader.PropertyToID("_PulseSpacing"), WidthId = Shader.PropertyToID("_PulseWidth"), CoreId = Shader.PropertyToID("_Core");
    static readonly Color Power = new(1f, 0.6f, 0.2f);
    const float FlowSpeed = 4f, PulseSpacing = 1.1f; // units per second, from the wire end toward the fan; units between pulses

    Fan fan;
    LineRenderer power;
    MaterialPropertyBlock block;
    ParticleSystem sparks;
    Vector2 fanEnd, outward;
    float strength, length, phase;
    int pulsesAtFan;

    void Start()
    {
        fan = GetComponent<Fan>();
        var cable = transform.Find("Fan Link").GetComponent<LineRenderer>();
        var points = new Vector3[cable.positionCount];
        cable.GetPositions(points);
        for (int i = 1; i < points.Length; i++) length += Vector3.Distance(points[i - 1], points[i]);

        power = new GameObject("Fx Power").AddComponent<LineRenderer>();
        power.transform.SetParent(cable.transform, false);
        power.useWorldSpace = cable.useWorldSpace;
        power.positionCount = points.Length;
        power.SetPositions(points);
        power.widthMultiplier = cable.widthMultiplier * 3f;
        power.numCornerVertices = cable.numCornerVertices;
        power.textureMode = LineTextureMode.Stretch;
        power.sharedMaterial = Fx.Energy;
        power.sortingLayerID = cable.sortingLayerID;
        power.sortingOrder = cable.sortingOrder + 1;
        power.enabled = false;
        block = new MaterialPropertyBlock();

        // Where the cable meets the fan, and the way it's heading there.
        Vector3 World(int i) => cable.useWorldSpace ? points[i] : cable.transform.TransformPoint(points[i]);
        int last = points.Length - 1;
        fanEnd = World(last);
        outward = last > 0 ? ((Vector2)(World(last) - World(last - 1))).normalized : Vector2.up;
        sparks = Fx.Sparks(transform, cable.sortingOrder + 2);
    }

    void Update()
    {
        strength = Mathf.MoveTowards(strength, fan.IsPowered ? 1f : 0f, 4f * Time.deltaTime);
        power.enabled = strength > 0f;
        if (!power.enabled) return;
        phase += FlowSpeed * Time.deltaTime;
        power.startColor = power.endColor = new Color(1f, 1f, 1f, strength);
        power.GetPropertyBlock(block);
        block.SetColor(ColorId, Power * 2.4f);
        block.SetFloat(LengthId, length);
        block.SetFloat(ScrollId, 0f);
        block.SetFloat(PhaseId, phase);
        block.SetFloat(NoiseId, 0.2f);
        block.SetFloat(PulseId, 1f);
        block.SetFloat(SpacingId, PulseSpacing);
        block.SetFloat(WidthId, 0.45f);
        block.SetFloat(CoreId, 0.9f);
        power.SetPropertyBlock(block);

        // The pulses sit at phase + spacing x (k + 1/2) along the cable; one reaches the fan whenever the
        // count past its end goes up.
        int atFan = Mathf.FloorToInt((phase - length) / PulseSpacing + 0.5f);
        if (atFan != pulsesAtFan && strength > 0.3f) Crackle();
        pulsesAtFan = atFan;
    }

    void Crackle()
    {
        Vector2 side = new(-outward.y, outward.x);
        Color hot = Color.Lerp(Power, Color.white, 0.5f);
        for (int i = Random.Range(5, 9); i > 0; i--)
        {
            Vector2 velocity = outward * Random.Range(0.5f, 3f) + side * Random.Range(-2.5f, 2.5f);
            Fx.Emit(sparks, fanEnd, velocity, hot, Random.Range(0.04f, 0.09f), Random.Range(0.12f, 0.28f));
        }
    }
}
