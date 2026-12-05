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
        UsePlugArt();
        if (!socketRenderer) return;
        socketIdleColor = socketRenderer.color;
        UseSocketArt();
    }

    bool IsPositive => owner && owner.Ability == PlayerAbility.Dash;

    // The body colour of the plug drawings.
    Color DrawnColor => IsPositive ? new Color32(243, 165, 0, 255) : new Color32(83, 45, 115, 255);

    // Replaces the plug's plain shapes with its drawing, flipped so the prongs point down.
    void UsePlugArt()
    {
        var body = transform.Find("Body");
        if (!owner || !body || !body.TryGetComponent(out SpriteRenderer plain)) return;
        // The pivot is the middle of the drawn body, so it sits where the old body did.
        var sprite = ArtSprites.Get(IsPositive ? "PlugPositive" : "PlugNegative", 0.5f, new Vector2(0.5f, 154f / 410f));
        if (!sprite) return;

        foreach (var shape in GetComponentsInChildren<SpriteRenderer>()) shape.enabled = false;
        var art = new GameObject("Art").AddComponent<SpriteRenderer>();
        art.transform.SetParent(transform, false);
        art.sprite = sprite;
        art.flipY = true;
        art.sharedMaterial = plain.sharedMaterial;
        art.sortingLayerID = plain.sortingLayerID;
        art.sortingOrder = plain.sortingOrder;
        plain.color = DrawnColor; // the cable takes its colour from the body
    }

    // Draws the socket face, tinted with the socket's colour, and shrinks its +/- mark to fit between
    // the two holes.
    void UseSocketArt()
    {
        var face = ArtSprites.Get("SocketFace", 1f, new Vector2(0.5f, 0.5f));
        if (!face) return;
        socketRenderer.sprite = face;
        // Match the socket and its lead to the colour of the plug that goes in it.
        if (owner) socketIdleColor = DrawnColor;
        var lead = socketRenderer.transform.parent.Find("Cable");
        if (owner && lead && lead.TryGetComponent(out SpriteRenderer leadRenderer)) leadRenderer.color = DrawnColor;
        socketRenderer.color = socketIdleColor;

        foreach (Transform part in socketRenderer.transform.parent)
            if (part.name == "Stem" || part.name == "Bar")
                part.localScale = Vector3.Scale(part.localScale, new Vector3(0.5f, 0.5f, 1f));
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
