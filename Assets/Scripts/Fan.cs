using UnityEngine;

// A fan: a box of moving air starting at this transform. Blowing up, it lifts players; blowing
// sideways, it drifts them along. Players riding a wire are not affected.
// With a Power Wire set, it only blows while the Power Rider is riding that wire.
public class Fan : MonoBehaviour
{
    [SerializeField] Vector2 direction = Vector2.up;
    [Tooltip("How far the air reaches along Direction.")]
    [SerializeField, Min(0.5f)] float reach = 8f;
    [SerializeField, Min(0.5f)] float width = 2.4f;
    [Tooltip("Rise speed (blowing up) or drift speed (blowing sideways).")]
    [SerializeField] float speed = 7f;
    [Tooltip("How quickly an updraft gets a player to full speed. Must beat gravity (about 30).")]
    [SerializeField] float lift = 70f;
    [Tooltip("Optional sprites that stream along the air so it can be seen.")]
    [SerializeField] Transform[] streaks;

    [Header("Power (leave empty for a fan that's always on)")]
    [SerializeField] Wire powerWire;
    [SerializeField] PlayerController powerRider;
    [Tooltip("Optional cable drawn from the power wire to the fan; lights up while powered.")]
    [SerializeField] LineRenderer link;
    [SerializeField] Color onColor = new(1f, 0.7f, 0.28f);
    [SerializeField] Color offColor = new(0.35f, 0.3f, 0.25f);

    public bool IsPowered => !powerWire || (powerRider && powerRider.CurrentWire == powerWire);

    Vector2 Dir => direction.normalized;
    Vector2 Center => (Vector2)transform.position + Dir * (reach * 0.5f);
    Vector2 Size => Mathf.Abs(Dir.y) > Mathf.Abs(Dir.x) ? new Vector2(width, reach) : new Vector2(reach, width);

    void FixedUpdate()
    {
        if (!IsPowered) return;

        foreach (var hit in Physics2D.OverlapBoxAll(Center, Size, 0f))
        {
            var body = hit.attachedRigidbody;
            if (!body || body.bodyType != RigidbodyType2D.Dynamic || !body.TryGetComponent(out PlayerController player)) continue;

            if (Mathf.Abs(Dir.y) > Mathf.Abs(Dir.x))
            {
                var v = body.linearVelocity;
                v.y = Mathf.MoveTowards(v.y, speed * Mathf.Sign(Dir.y), lift * Time.fixedDeltaTime);
                body.linearVelocity = v;
            }
            else player.SetWind(speed * Mathf.Sign(Dir.x));
        }
    }

    void Update()
    {
        bool powered = IsPowered;
        if (link) link.startColor = link.endColor = powered ? onColor : offColor;

        if (streaks == null) return;
        var side = new Vector2(-Dir.y, Dir.x);
        for (int i = 0; i < streaks.Length; i++)
        {
            streaks[i].gameObject.SetActive(powered);
            float t = Mathf.Repeat(Time.time * speed / reach + i / (float)streaks.Length, 1f);
            float across = (Mathf.Repeat(i * 0.618f, 1f) - 0.5f) * width * 0.8f;
            streaks[i].position = (Vector2)transform.position + Dir * (t * reach) + side * across;
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.5f, 0.85f, 1f, 0.6f);
        Gizmos.DrawWireCube(Center, Size);
    }
}
