using UnityEngine;
using UnityEngine.SceneManagement;

// Hazard stripes sliding across a door's drawing while the door moves. Adds itself to every door with art
// as a level loads. Delete this file (or revert its commit) to remove it.
public class DoorStripesFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        foreach (var door in Fx.InScene<Door>(scene))
            if (!door.GetComponent<DoorStripesFx>()) door.gameObject.AddComponent<DoorStripesFx>();
    }

    static readonly int AmountId = Shader.PropertyToID("_Amount"), OffsetId = Shader.PropertyToID("_Offset"), CountId = Shader.PropertyToID("_Count");

    SpriteRenderer stripes;
    MaterialPropertyBlock block;
    Vector3 lastPosition;
    float amount, slide;

    void Start()
    {
        var art = transform.Find("Art");
        var material = Resources.Load<Material>("FxStripes");
        if (!art || !material || !art.TryGetComponent(out SpriteRenderer drawing)) return;
        stripes = new GameObject("Fx Stripes").AddComponent<SpriteRenderer>();
        stripes.transform.SetParent(art, false);
        stripes.sprite = drawing.sprite;
        stripes.sharedMaterial = material;
        stripes.sortingLayerID = drawing.sortingLayerID;
        stripes.sortingOrder = drawing.sortingOrder + 1;
        block = new MaterialPropertyBlock();
        lastPosition = transform.position;
    }

    void Update()
    {
        if (!stripes) return;
        float moved = (transform.position - lastPosition).magnitude;
        lastPosition = transform.position;
        bool moving = moved > 0.0001f;
        // Full while it moves, lingering a little after it stops (some doors only take a moment).
        amount = moving ? 1f : Mathf.MoveTowards(amount, 0f, 2f * Time.deltaTime);
        slide += moved * 1.5f;
        stripes.enabled = amount > 0f;
        stripes.GetPropertyBlock(block);
        block.SetFloat(AmountId, amount);
        block.SetFloat(OffsetId, slide);
        block.SetFloat(CountId, 5f); // bands along the door
        stripes.SetPropertyBlock(block);
    }
}
