using UnityEngine;

// A plug only its owner can pick up. The owner holds it against themselves (it has no collider, so it
// never changes where they can go). Bring it to its socket to plug it in; walk away again and it
// unplugs and comes along, so both players have to be at their sockets at the same time.
[RequireComponent(typeof(PlugCable))] // every plug gets a cable back to where it was collected
public class Plug : MonoBehaviour
{
    [SerializeField] PlayerController owner;
    [SerializeField] Transform socket;
    [SerializeField] SpriteRenderer socketRenderer;
    [SerializeField] Color pluggedColor = new(0.45f, 0.95f, 0.6f);
    [SerializeField] float pickupRadius = 0.7f;
    [SerializeField] float plugRadius = 0.7f;
    [Tooltip("Unplugs once the owner is this far from the socket. Bigger than Plug Radius so it doesn't flicker at the edge.")]
    [SerializeField] float unplugRadius = 1.0f;
    [Tooltip("Where the owner holds the plug: x is forward (toward where they face), y is up.")]
    [SerializeField] Vector2 holdOffset = new(0.45f, -0.05f);

    public bool IsCarried { get; private set; }
    public bool IsPlugged { get; private set; }

    Color socketIdleColor;

    void Awake()
    {
        if (socketRenderer) socketIdleColor = socketRenderer.color;
    }

    void FixedUpdate()
    {
        if (!owner) return;

        Vector2 player = owner.transform.position;
        if (IsPlugged)
        {
            if (Vector2.Distance(player, socket.position) > unplugRadius) Unplug();
        }
        else if (!IsCarried) IsCarried = Vector2.Distance(player, transform.position) <= pickupRadius;
        else if (Vector2.Distance(player, socket.position) <= plugRadius) PlugIn();
    }

    void LateUpdate()
    {
        if (IsCarried)
            transform.position = owner.transform.position + new Vector3(holdOffset.x * owner.Facing, holdOffset.y, 0f);
    }

    void PlugIn()
    {
        IsCarried = false;
        IsPlugged = true;
        transform.position = socket.position;
        if (socketRenderer) socketRenderer.color = pluggedColor;
    }

    void Unplug()
    {
        IsPlugged = false;
        IsCarried = true;
        if (socketRenderer) socketRenderer.color = socketIdleColor;
    }
}
