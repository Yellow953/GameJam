using UnityEngine;
using UnityEngine.SceneManagement;

// Keeps the whole 16:9 view that every level is framed for on any screen shape: on a narrower screen
// (16:10, 4:3) or a wider one (21:9) the camera draws into a centred 16:9 area with black bars round it,
// instead of cutting off the sides. Added to each scene's main camera as it loads.
public class Letterbox : MonoBehaviour
{
    const float Aspect = 16f / 9f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Setup;
        SceneManager.sceneLoaded += Setup;
    }

    static void Setup(Scene scene, LoadSceneMode mode)
    {
        var cam = Camera.main;
        if (cam && !cam.GetComponent<Letterbox>()) cam.gameObject.AddComponent<Letterbox>();
    }

    // The part of a width x height screen (as a viewport rect) that shows a centred 16:9 picture.
    public static Rect Fit(float width, float height)
    {
        float screen = width / Mathf.Max(1f, height);
        if (screen > Aspect)
        {
            float w = Aspect / screen; // bars left and right
            return new Rect((1f - w) * 0.5f, 0f, w, 1f);
        }
        float h = screen / Aspect;     // bars above and below
        return new Rect(0f, (1f - h) * 0.5f, 1f, h);
    }

    Camera cam, bars;
    int width, height;

    void Awake()
    {
        cam = GetComponent<Camera>();
        // A camera behind the main one that only clears the whole screen to black: the bars.
        bars = new GameObject("Letterbox Bars").AddComponent<Camera>();
        bars.transform.SetParent(transform, false);
        bars.depth = cam.depth - 1f;
        bars.clearFlags = CameraClearFlags.SolidColor;
        bars.backgroundColor = Color.black;
        bars.cullingMask = 0;
        bars.orthographic = true;
        bars.enabled = false;
    }

    void LateUpdate()
    {
        if (Screen.width == width && Screen.height == height) return;
        width = Screen.width;
        height = Screen.height;
        cam.rect = Fit(width, height);
        bars.enabled = cam.rect.width < 0.999f || cam.rect.height < 0.999f; // only when there are bars to draw
    }
}
