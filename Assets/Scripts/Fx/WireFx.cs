using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

// Current in a wire while someone rides it: glowing pulses flowing along it in the rider's direction
// (fading in and out as they get on and off), and sparks coming off the rider. Adds itself to every wire
// as a level loads. Delete this file (or revert its commit) to remove it.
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
        ScrollId = Shader.PropertyToID("_Scroll"), NoiseId = Shader.PropertyToID("_Noise"), PulseId = Shader.PropertyToID("_Pulse"),
        SpacingId = Shader.PropertyToID("_PulseSpacing"), WidthId = Shader.PropertyToID("_PulseWidth"), CoreId = Shader.PropertyToID("_Core");
    static readonly Color Current = new(1f, 0.85f, 0.35f);

    Wire wire;
    PlayerController[] players;
    LineRenderer current;
    MaterialPropertyBlock block;
    ParticleSystem sparks;
    float strength, heading = 1f, lastAlong, carry;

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
        if (current.enabled)
        {
            var fade = new Color(1f, 1f, 1f, strength);
            current.startColor = current.endColor = fade;
            current.GetPropertyBlock(block);
            block.SetColor(ColorId, Current * 2.6f);
            block.SetFloat(LengthId, wire.Length);
            block.SetFloat(ScrollId, heading * 9f);
            block.SetFloat(NoiseId, 0.3f);
            block.SetFloat(PulseId, 1f);
            block.SetFloat(SpacingId, 1.3f);
            block.SetFloat(WidthId, 0.55f);
            block.SetFloat(CoreId, 0.8f);
            current.SetPropertyBlock(block);
        }

        if (!rider) return;
        for (int n = Fx.Count(ref carry, 28f); n > 0; n--)
        {
            Vector2 velocity = Random.insideUnitCircle * 2.5f - wire.Direction * heading * 1.5f;
            Fx.Emit(sparks, (Vector2)rider.transform.position + Random.insideUnitCircle * 0.2f, velocity,
                Color.Lerp(Current, Color.white, 0.4f), Random.Range(0.05f, 0.12f), Random.Range(0.15f, 0.35f));
        }
    }
}
