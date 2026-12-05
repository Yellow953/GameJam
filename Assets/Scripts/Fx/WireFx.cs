using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Current in a wire while someone rides it: glowing pulses flowing along it in the rider's direction
// (fading in and out as they get on and off), sparks coming off the rider, and a little crackle of sparks
// each time a pulse reaches the end of the wire. Adds itself to every wire as a level loads. Delete this
// file (or revert its commit) to remove it.
public class WireFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        foreach (var wire in Fx.InScene<Wire>(scene))
            if (!wire.GetComponent<WireFx>()) wire.gameObject.AddComponent<WireFx>();
    }

    static readonly int ColorId = Shader.PropertyToID("_Color"), LengthId = Shader.PropertyToID("_Length"),
        ScrollId = Shader.PropertyToID("_Scroll"), PhaseId = Shader.PropertyToID("_Phase"), NoiseId = Shader.PropertyToID("_Noise"),
        PulseId = Shader.PropertyToID("_Pulse"), SpacingId = Shader.PropertyToID("_PulseSpacing"), WidthId = Shader.PropertyToID("_PulseWidth"),
        CoreId = Shader.PropertyToID("_Core");
    static readonly Color Current = new(1f, 0.85f, 0.35f);
    const float FlowSpeed = 4.5f, PulseSpacing = 1.3f; // units per second; units between pulses

    Wire wire;
    PlayerController[] players;
    LineRenderer current;
    MaterialPropertyBlock block;
    ParticleSystem sparks;
    float strength, heading = 1f, lastAlong, carry, phase;
    int pulsesAtStart, pulsesAtEnd;

    void Start()
    {
        wire = GetComponent<Wire>();
        players = Fx.Players(gameObject.scene);
        var line = GetComponent<LineRenderer>();

        current = new GameObject("Fx Current").AddComponent<LineRenderer>();
        current.transform.SetParent(transform, false);
        current.useWorldSpace = false;
        current.positionCount = 2;
        current.SetPositions(new[] { Vector3.zero, (Vector3)(wire.Direction * wire.Length) });
        current.widthMultiplier = 0.34f;
        current.textureMode = LineTextureMode.Stretch;
        current.sharedMaterial = Fx.Energy;
        current.sortingLayerID = line.sortingLayerID;
        current.sortingOrder = line.sortingOrder + 1;
        current.numCapVertices = 0;
        current.enabled = false;
        block = new MaterialPropertyBlock();
        sparks = Fx.Sparks(transform, line.sortingOrder + 2);
    }

    void Update()
    {
        var rider = players.FirstOrDefault(p => p && p.CurrentWire == wire);
        if (rider)
        {
            // Which way along the wire the rider is going.
            float along = Vector2.Dot((Vector2)rider.transform.position - (Vector2)transform.position, wire.Direction);
            if (Mathf.Abs(along - lastAlong) > 0.001f) heading = Mathf.Sign(along - lastAlong);
            lastAlong = along;
        }
        strength = Mathf.MoveTowards(strength, rider ? 1f : 0f, (rider ? 6f : 3f) * Time.deltaTime);

        current.enabled = strength > 0f;
        if (!current.enabled) return;
        phase += heading * FlowSpeed * Time.deltaTime;
        current.startColor = current.endColor = new Color(1f, 1f, 1f, strength);
        current.GetPropertyBlock(block);
        block.SetColor(ColorId, Current * 2.6f);
        block.SetFloat(LengthId, wire.Length);
        block.SetFloat(ScrollId, 0f);
        block.SetFloat(PhaseId, phase);
        block.SetFloat(NoiseId, 0.3f);
        block.SetFloat(PulseId, 1f);
        block.SetFloat(SpacingId, PulseSpacing);
        block.SetFloat(WidthId, 0.55f);
        block.SetFloat(CoreId, 0.8f);
        current.SetPropertyBlock(block);
        CrackleAtEnds();

        if (!rider) return;
        for (int n = Fx.Count(ref carry, 28f); n > 0; n--)
        {
            Vector2 velocity = Random.insideUnitCircle * 2.5f - wire.Direction * heading * 1.5f;
            Fx.Emit(sparks, (Vector2)rider.transform.position + Random.insideUnitCircle * 0.2f, velocity,
                Color.Lerp(Current, Color.white, 0.4f), Random.Range(0.05f, 0.12f), Random.Range(0.15f, 0.35f));
        }
    }

    // The pulses sit at phase + spacing x (k + 1/2) along the wire. Counting how many have passed each end
    // tells when one arrives at the end it's flowing toward.
    void CrackleAtEnds()
    {
        int atStart = PulsesPast(0f), atEnd = PulsesPast(wire.Length);
        if (strength > 0.3f)
        {
            if (heading > 0f && atEnd != pulsesAtEnd) Crackle(wire.Length, 1f);
            if (heading < 0f && atStart != pulsesAtStart) Crackle(0f, -1f);
        }
        pulsesAtStart = atStart;
        pulsesAtEnd = atEnd;
    }

    int PulsesPast(float along) => Mathf.FloorToInt((phase - along) / PulseSpacing + 0.5f);

    // A small spray of sparks off the end of the wire, mostly carrying on the way the pulse was going.
    void Crackle(float along, float outward)
    {
        Vector2 end = (Vector2)transform.position + wire.Direction * along, side = new(-wire.Direction.y, wire.Direction.x);
        Color hot = Color.Lerp(Current, Color.white, 0.5f);
        for (int i = Random.Range(6, 10); i > 0; i--)
        {
            Vector2 velocity = wire.Direction * outward * Random.Range(0.5f, 3.5f) + side * Random.Range(-3f, 3f);
            Fx.Emit(sparks, end, velocity, hot, Random.Range(0.04f, 0.1f), Random.Range(0.12f, 0.3f));
        }
    }
}
