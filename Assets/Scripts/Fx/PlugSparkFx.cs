using UnityEngine;
using UnityEngine.SceneManagement;

// A burst of sparks and a quick flash at the socket when a plug goes in. Adds itself to every plug as a
// level loads. Delete this file (or revert its commit) to remove it.
public class PlugSparkFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        foreach (var plug in Fx.InScene<Plug>(scene))
            if (!plug.GetComponent<PlugSparkFx>()) plug.gameObject.AddComponent<PlugSparkFx>();
    }

    static Sprite white;

    Plug plug;
    ParticleSystem sparks;
    SpriteRenderer flash;
    bool wasPlugged;
    float flashTime = 1f;
    Color colour;

    void Start()
    {
        plug = GetComponent<Plug>();
        sparks = Fx.Sparks(transform, 14);
        var body = transform.Find("Body");
        colour = body && body.TryGetComponent(out SpriteRenderer sprite) ? sprite.color : Color.white;
        if (!white) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        flash = new GameObject("Fx Flash").AddComponent<SpriteRenderer>();
        flash.transform.SetParent(transform, false);
        flash.sprite = white;
        flash.sharedMaterial = Fx.Glow;
        flash.sortingOrder = 14;
        flash.enabled = false;
    }

    void Update()
    {
        if (plug.IsPlugged && !wasPlugged)
        {
            Color hot = Color.Lerp(colour, Color.white, 0.5f);
            for (int i = 0; i < 26; i++)
                Fx.Emit(sparks, transform.position, Random.insideUnitCircle.normalized * Random.Range(2f, 6f), hot,
                    Random.Range(0.06f, 0.14f), Random.Range(0.2f, 0.45f));
            flashTime = 0f;
        }
        wasPlugged = plug.IsPlugged;

        // The flash grows and fades over a quarter of a second.
        flashTime += Time.deltaTime / 0.25f;
        flash.enabled = flashTime < 1f;
        if (flash.enabled)
        {
            flash.transform.localScale = Vector3.one * Mathf.Lerp(0.6f, 2.4f, flashTime);
            flash.color = new Color(1f, 1f, 1f, 1f - flashTime);
        }
    }
}
