using UnityEngine;
using UnityEngine.SceneManagement;

// Power flowing along a fan's cable (its "Fan Link" line, from the power wire to the fan) while the fan
// is on. Adds itself to every fan with a cable as a level loads. Delete this file (or revert its commit)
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
        ScrollId = Shader.PropertyToID("_Scroll"), NoiseId = Shader.PropertyToID("_Noise"), PulseId = Shader.PropertyToID("_Pulse"),
        SpacingId = Shader.PropertyToID("_PulseSpacing"), WidthId = Shader.PropertyToID("_PulseWidth"), CoreId = Shader.PropertyToID("_Core");
    static readonly Color Power = new(1f, 0.6f, 0.2f);

    Fan fan;
    LineRenderer power;
    MaterialPropertyBlock block;
    float strength, length;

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
    }

    void Update()
    {
        strength = Mathf.MoveTowards(strength, fan.IsPowered ? 1f : 0f, 4f * Time.deltaTime);
        power.enabled = strength > 0f;
        if (!power.enabled) return;
        power.startColor = power.endColor = new Color(1f, 1f, 1f, strength);
        power.GetPropertyBlock(block);
        block.SetColor(ColorId, Power * 2.4f);
        block.SetFloat(LengthId, length);
        block.SetFloat(ScrollId, 7f); // from the wire end toward the fan
        block.SetFloat(NoiseId, 0.2f);
        block.SetFloat(PulseId, 1f);
        block.SetFloat(SpacingId, 1.1f);
        block.SetFloat(WidthId, 0.45f);
        block.SetFloat(CoreId, 0.9f);
        power.SetPropertyBlock(block);
    }
}
