using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Opens every scene with a circle wipe: black, with a circle growing from the middle until the screen is
// clear. Runs as each scene loads, on unscaled time. Delete this file (or revert its commit) to remove it.
public class IrisFx : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Open;
        SceneManager.sceneLoaded += Open;
    }

    static void Open(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Single) return;
        var material = Resources.Load<Material>("FxIris");
        if (!material) return;
        var go = new GameObject("Fx Iris");
        SceneManager.MoveGameObjectToScene(go, scene);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;
        var image = new GameObject("Wipe").AddComponent<RawImage>();
        image.transform.SetParent(go.transform, false);
        image.raycastTarget = false;
        var rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        image.material = new Material(material);
        go.AddComponent<IrisFx>().image = image;
    }

    const float Duration = 0.6f;
    static readonly int RadiusId = Shader.PropertyToID("_Radius"), AspectId = Shader.PropertyToID("_Aspect");

    RawImage image;
    float time;
    bool started;

    void Update()
    {
        // The first frame after a load can be long; start the wipe from there rather than skipping ahead.
        time += started ? Mathf.Min(Time.unscaledDeltaTime, 0.05f) : 0f;
        started = true;
        float t = Mathf.Clamp01(time / Duration);
        float aspect = (float)Screen.width / Mathf.Max(1, Screen.height);
        float fullyOpen = 0.5f * Mathf.Sqrt(aspect * aspect + 1f) + 0.02f; // reaches the corners
        image.material.SetFloat(RadiusId, fullyOpen * (1f - (1f - t) * (1f - t)));
        image.material.SetFloat(AspectId, aspect);
        if (t >= 1f)
        {
            Destroy(image.material);
            Destroy(gameObject);
        }
    }
}
