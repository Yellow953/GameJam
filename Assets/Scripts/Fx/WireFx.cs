using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Every wire drawn as glowing lines bending like vibrating strings, coloured by who rides it: violet and blue
// for "+" (vertical wires), warm orange and amber for "-" (horizontal wires), with soft swells
// of light drifting along (Shaders/FxWaves), in place of the plain wire drawing. Idle it moves slowly and
// dimly; while someone rides it, it bends faster and brighter and the light flows the rider's way, with
// sparks coming off the rider and a little crackle each time a swell reaches the end of the wire. When a
// player catches the wire or jumps off it, it flexes like a springy rope and wobbles back. Adds itself to every wire as a level loads. Delete this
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

    static readonly int LengthId = Shader.PropertyToID("_Length"), WidthId = Shader.PropertyToID("_Width"), MarginId = Shader.PropertyToID("_Margin"),
        PhaseId = Shader.PropertyToID("_Phase"), WaveTimeId = Shader.PropertyToID("_WaveTime"),
        SpacingId = Shader.PropertyToID("_PulseSpacing"), IntensityId = Shader.PropertyToID("_Intensity"),
        WaveHeightId = Shader.PropertyToID("_WaveHeight"), BounceId = Shader.PropertyToID("_Bounce"), BounceAtId = Shader.PropertyToID("_BounceAt"),
        ColorAId = Shader.PropertyToID("_ColorA"), ColorBId = Shader.PropertyToID("_ColorB"), ColorCId = Shader.PropertyToID("_ColorC");
    // The three waves' colours (bright, so they glow) for each rider, and softer versions for the sparks.
    static readonly Color[] PlusWaves = { new(0.75f, 0.45f, 1.6f), new(0.45f, 0.6f, 1.5f), new(1.1f, 0.45f, 1.3f) };   // violet, periwinkle, orchid
    static readonly Color[] MinusWaves = { new(1.6f, 0.7f, 0.25f), new(1.5f, 1.05f, 0.35f), new(1.5f, 0.45f, 0.3f) };  // orange, amber, red-orange
    static readonly Color[] PlusSparks = { new(0.8f, 0.6f, 1f), new(0.6f, 0.7f, 1f), new(0.95f, 0.6f, 1f) };
    static readonly Color[] MinusSparks = { new(1f, 0.65f, 0.3f), new(1f, 0.85f, 0.45f), new(1f, 0.5f, 0.35f) };
    Color[] waves, sparkColours;
    const float PulseSpacing = 1.6f, WaveHeight = 0.375f; // units between swells; half the height the lines bend within
    const float Width = 1.3f; // the strip, with room round the lines for the wire to flex
    // The flex: how far at most (a hard catch or jump), how fast it wobbles, how quickly it settles.
    const float MaxBounce = 0.3f, BounceHz = 3.5f, BounceDecay = 6f;
    const float AcrossSign = -1f; // the strip's "across" against the wire's left-hand side (LineRenderer's own orientation)
    const float Margin = 0.25f; // the strip runs this far past each end, for the glowing end nodes
    // Idle vs ridden: how fast the light drifts (units per second), how fast the lines bend, how bright.
    const float IdleFlow = 0.9f, RiddenFlow = 7.5f, IdleBend = 0.35f, RiddenBend = 1.6f, IdleBrightness = 0.5f;

    Wire wire;
    PlayerController[] players;
    LineRenderer current;
    MaterialPropertyBlock block;
    ParticleSystem sparks;
    float strength, heading = 1f, lastAlong, carry, phase, waveTime;
    int pulsesAtStart, pulsesAtEnd;
    PlayerController lastRider;
    Vector2[] lastPositions, lastVelocities;
    float bounceSize, bounceAt, bounceTime = 99f;

    void Start()
    {
        wire = GetComponent<Wire>();
        players = Fx.Players(gameObject.scene);
        var line = GetComponent<LineRenderer>();

        current = new GameObject("Fx Current").AddComponent<LineRenderer>();
        current.transform.SetParent(transform, false);
        current.useWorldSpace = false;
        current.positionCount = 2;
        current.SetPositions(new[] { (Vector3)(-wire.Direction * Margin), (Vector3)(wire.Direction * (wire.Length + Margin)) });
        current.widthMultiplier = Width;
        current.textureMode = LineTextureMode.Stretch;
        current.sharedMaterial = Fx.Waves;
        current.sortingLayerID = line.sortingLayerID;
        current.sortingOrder = line.sortingOrder + 1;
        current.numCapVertices = 0;
        line.enabled = false; // the waves are the wire's look now
        waveTime = Random.Range(0f, 100f); // so wires don't all bend in step
        phase = Random.Range(0f, PulseSpacing);
        block = new MaterialPropertyBlock();
        bool plus = wire.Rider == PlayerAbility.Dash;
        waves = plus ? PlusWaves : MinusWaves;
        sparkColours = plus ? PlusSparks : MinusSparks;
        sparks = Fx.Sparks(transform, line.sortingOrder + 2);
        lastPositions = players.Select(p => (Vector2)p.transform.position).ToArray();
        lastVelocities = new Vector2[players.Length];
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
        strength = Mathf.MoveTowards(strength, rider ? 1f : 0f, (rider ? 3f : 1.2f) * Time.deltaTime);
        Bounce(rider);

        // Eased so it speeds up and settles back down smoothly.
        float activity = strength * strength * (3f - 2f * strength);
        phase += heading * Mathf.Lerp(IdleFlow, RiddenFlow, activity) * Time.deltaTime;
        waveTime += Mathf.Lerp(IdleBend, RiddenBend, activity) * Time.deltaTime;
        current.GetPropertyBlock(block);
        block.SetFloat(LengthId, wire.Length);
        block.SetColor(ColorAId, waves[0]);
        block.SetColor(ColorBId, waves[1]);
        block.SetColor(ColorCId, waves[2]);
        block.SetFloat(WidthId, Width);
        block.SetFloat(MarginId, Margin);
        block.SetFloat(PhaseId, phase);
        block.SetFloat(SpacingId, PulseSpacing);
        block.SetFloat(WaveTimeId, waveTime);
        block.SetFloat(IntensityId, Mathf.Lerp(IdleBrightness, 1f, activity));
        block.SetFloat(WaveHeightId, WaveHeight);
        block.SetFloat(BounceAtId, bounceAt);
        block.SetFloat(BounceId, AcrossSign * bounceSize * Mathf.Exp(-BounceDecay * bounceTime) * Mathf.Cos(2f * Mathf.PI * BounceHz * bounceTime));
        current.SetPropertyBlock(block);
        CrackleAtEnds();

        if (!rider) return;
        for (int n = Fx.Count(ref carry, 28f); n > 0; n--)
        {
            Vector2 velocity = Random.insideUnitCircle * 2.5f - wire.Direction * heading * 1.5f;
            Fx.Emit(sparks, (Vector2)rider.transform.position + Random.insideUnitCircle * 0.2f, velocity,
                Spark(0.4f), Random.Range(0.05f, 0.12f), Random.Range(0.15f, 0.35f));
        }
    }

    // A catch flexes the wire the way the player was moving into it; jumping off kicks it the other way.
    // Only the part of their movement across the wire counts, and harder hits flex it further.
    void Bounce(PlayerController rider)
    {
        Vector2 side = new(-wire.Direction.y, wire.Direction.x);
        if (rider != lastRider)
        {
            if (lastRider) Kick(Along(lastRider), -Vector2.Dot(lastRider.GetComponent<Rigidbody2D>().linearVelocity, side));
            if (rider) Kick(Along(rider), Vector2.Dot(lastVelocities[System.Array.IndexOf(players, rider)], side));
            lastRider = rider;
        }
        // Everyone's movement over the last frame, so a catch knows how they arrived.
        for (int i = 0; i < players.Length; i++)
        {
            if (!players[i]) continue;
            Vector2 position = players[i].transform.position;
            if (Time.deltaTime > 0f) lastVelocities[i] = (position - lastPositions[i]) / Time.deltaTime;
            lastPositions[i] = position;
        }
        bounceTime += Time.deltaTime;
    }

    void Kick(float along, float speedAcross)
    {
        bounceAt = along;
        bounceSize = Mathf.Sign(speedAcross) * MaxBounce * Mathf.Clamp(Mathf.Abs(speedAcross) / 10f, 0.35f, 1f);
        bounceTime = 0f;
    }

    float Along(PlayerController player) =>
        Mathf.Clamp(Vector2.Dot((Vector2)player.transform.position - (Vector2)transform.position, wire.Direction), 0f, wire.Length);

    Color Spark(float white) => Color.Lerp(sparkColours[Random.Range(0, sparkColours.Length)], Color.white, white);

    // The swells sit at phase + spacing x (k + 1/2) along the wire. Counting how many have passed each end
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
        for (int i = Random.Range(6, 10); i > 0; i--)
        {
            Vector2 velocity = wire.Direction * outward * Random.Range(0.5f, 3.5f) + side * Random.Range(-3f, 3f);
            Fx.Emit(sparks, end, velocity, Spark(0.5f), Random.Range(0.04f, 0.1f), Random.Range(0.12f, 0.3f));
        }
    }
}
