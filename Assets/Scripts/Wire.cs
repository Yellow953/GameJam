using UnityEngine;

// A live wire: one straight horizontal or vertical line starting at this transform's position.
// Touching it snaps a player on and carries them back and forth between its ends.
// The only way off is the player's ability (dash or double jump).
// Horizontal wires are for "-" (double jump) and vertical ones for "+" (dash). To the other player a wire
// is solid: a vertical one is a wall, a horizontal one a thin platform.
[RequireComponent(typeof(LineRenderer), typeof(EdgeCollider2D))]
public class Wire : MonoBehaviour
{
    public enum Axis { Horizontal, Vertical }

    [SerializeField] Axis axis = Axis.Vertical;
    [Tooltip("Runs right (horizontal) or up (vertical) from this object's position.")]
    [SerializeField, Min(0.5f)] float length = 5f;
    [SerializeField] float speed = 6f;
    [SerializeField] float touchRadius = 0.25f;
    [Tooltip("Thickness of the wire as a wall or platform for the player who can't ride it.")]
    [SerializeField] float solidRadius = 0.06f;
    [SerializeField] Color color = new(1f, 0.7f, 0.28f);

    public float Speed => speed;
    public float Length => length;
    public Vector2 Direction => axis == Axis.Horizontal ? Vector2.right : Vector2.up;
    public PlayerAbility Rider => axis == Axis.Horizontal ? PlayerAbility.DoubleJump : PlayerAbility.Dash;

    Vector2 Start => transform.position;

    void Awake()
    {
        Sync();

        // A second, solid edge that only the player who can't ride the wire bumps into.
        var solid = gameObject.AddComponent<EdgeCollider2D>();
        solid.edgeRadius = solidRadius;
        solid.points = new[] { Vector2.zero, Direction * length };
        foreach (var player in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            if (player.Ability == Rider) Physics2D.IgnoreCollision(solid, player.GetComponent<Collider2D>());
    }

#if UNITY_EDITOR
    // Deferred so editing in the Inspector updates the line and collider without OnValidate warnings.
    void OnValidate() => UnityEditor.EditorApplication.delayCall += () => { if (this) Sync(); };
#endif

    void Sync()
    {
        // Wires are world-aligned; rotation and scale would bend them off-axis.
        transform.rotation = Quaternion.identity;
        transform.localScale = Vector3.one;
        var end = Direction * length;

        var line = GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.positionCount = 2;
        line.SetPosition(0, Vector3.zero);
        line.SetPosition(1, end);
        line.startColor = line.endColor = color;

        var edge = GetComponent<EdgeCollider2D>();
        edge.isTrigger = true;
        edge.edgeRadius = touchRadius;
        edge.points = new[] { Vector2.zero, end };
    }

    void OnTriggerEnter2D(Collider2D other) => TryCatch(other);

    void OnTriggerStay2D(Collider2D other) => TryCatch(other);

    void TryCatch(Collider2D other)
    {
        if (other.attachedRigidbody && other.attachedRigidbody.TryGetComponent(out PlayerController player) && player.Ability == Rider)
            player.TryRideWire(this);
    }

    public Vector2 PointAt(float distance) => Start + Direction * Mathf.Clamp(distance, 0f, length);

    // Distance along the wire of the point closest to a world position.
    public float ClosestDistance(Vector2 position) => Mathf.Clamp(Vector2.Dot(position - Start, Direction), 0f, length);
}
