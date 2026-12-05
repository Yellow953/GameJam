using UnityEngine;

// Draws a cable from where the plug started (the box it's collected from) to the plug, sagging like a
// real cord. It follows the plug while it's carried and stays connected once it's plugged in.
// Visual only: no collisions.
[DefaultExecutionOrder(100)] // after Plug moves itself in LateUpdate
[RequireComponent(typeof(Plug), typeof(LineRenderer))]
public class PlugCable : MonoBehaviour
{
    [Tooltip("Where the cable meets the plug, in the plug's local space (top of the body).")]
    [SerializeField] Vector2 plugEnd = new(0f, 0.25f);
    [SerializeField, Min(2)] int segments = 24;
    [Tooltip("How far the middle sags per unit of cable length.")]
    [SerializeField] float sagPerUnit = 0.15f;
    [SerializeField] float maxSag = 1.6f;
    [Tooltip("Multiplied with the plug body's colour to tint the cable.")]
    [SerializeField] Color tint = new(0.65f, 0.65f, 0.65f);

    LineRenderer line;
    Vector3 anchor;

#if UNITY_EDITOR
    // Sets the line up when the component is added (Plug adds it automatically), so new plugs get a
    // working cable without any setup.
    void Reset()
    {
        var lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.sharedMaterial = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(
            "Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        lineRenderer.widthMultiplier = 0.08f;
        lineRenderer.numCapVertices = 4;
        lineRenderer.numCornerVertices = 2;
        lineRenderer.sortingOrder = 9; // under the players and plugs, over the level
        lineRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lineRenderer.receiveShadows = false;
    }
#endif

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = true;
        line.positionCount = segments + 1;
        anchor = transform.TransformPoint(plugEnd);

        var body = transform.Find("Body");
        if (body && body.TryGetComponent(out SpriteRenderer bodyRenderer))
            line.startColor = line.endColor = bodyRenderer.color * tint;
    }

    void LateUpdate()
    {
        Vector3 end = transform.TransformPoint(plugEnd);
        float sag = Mathf.Min(maxSag, Vector3.Distance(anchor, end) * sagPerUnit);
        for (int i = 0; i <= segments; i++)
        {
            float t = i / (float)segments;
            var point = Vector3.Lerp(anchor, end, t);
            point.y -= sag * 4f * t * (1f - t); // a parabola, deepest in the middle
            line.SetPosition(i, point);
        }
    }
}
