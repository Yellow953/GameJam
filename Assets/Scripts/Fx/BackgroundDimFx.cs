using UnityEngine;
using UnityEngine.SceneManagement;

// A see-through black layer over the background drawings (behind everything else) so the platforms stand
// out. It fades away when the level is won, with the background landmark lighting up. Added to every level
// that has a "Background Back" as it loads. Delete this file (or revert its commit) to remove it.
public class BackgroundDimFx : MonoBehaviour
{
    const float Dim = 0.25f;        // how dark: 0 = off, 1 = black
    const int SortingOrder = -50;   // above the background layers (-101 to -98), below the level (0 and up)

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        var level = Fx.InScene<LevelManager>(scene);
        var back = GameObject.Find("Background Back");
        if (level.Length == 0 || !back || !back.TryGetComponent(out SpriteRenderer backRenderer)) return;
        var dim = new GameObject("Fx Background Dim").AddComponent<BackgroundDimFx>();
        dim.level = level[0];
        dim.material = backRenderer.sharedMaterial;
    }

    static Sprite white;
    LevelManager level;
    Material material;
    SpriteRenderer layer;
    float fadeSeconds = 1f, alpha = Dim;

    void Start()
    {
        if (!white) white = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f), 4f);
        layer = gameObject.AddComponent<SpriteRenderer>();
        layer.sprite = white;
        layer.sharedMaterial = material;
        layer.sortingOrder = SortingOrder;
        layer.color = new Color(0f, 0f, 0f, alpha);

        // Covers the whole view, with room to spare.
        var cam = Camera.main;
        if (cam)
        {
            float height = cam.orthographicSize * 2f;
            transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, 0f);
            transform.localScale = new Vector3(height * cam.aspect * 1.5f, height * 1.5f, 1f);
        }
        // Fade out together with the landmark lighting up, if the level has one.
        var prop = FindFirstObjectByType<BackgroundProp>();
        if (prop) fadeSeconds = prop.FadeSeconds;
    }

    void Update()
    {
        if (!level || !level.IsComplete || alpha <= 0f) return;
        alpha = Mathf.Max(0f, alpha - Dim * Time.unscaledDeltaTime / Mathf.Max(0.01f, fadeSeconds));
        layer.color = new Color(0f, 0f, 0f, alpha);
    }
}
