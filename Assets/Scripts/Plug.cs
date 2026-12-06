using UnityEngine;

// A plug only its owner can pick up. The owner holds it against themselves (it has no collider, so it
// never changes where they can go). Bring it to its socket to plug it in; walk away again and it
// unplugs and comes along, so both players have to be at their sockets at the same time.
// A plug that stays in alone pops back out after a moment: plugging in and waiting doesn't count, the
// other player has to plug in within that moment. It can't go back in until its owner steps away.
[RequireComponent(typeof(PlugCable))] // every plug gets a cable back to where it was collected
public class Plug : MonoBehaviour, IHasArt
{
    [SerializeField] PlayerController owner;
    [SerializeField] Transform socket;
    [SerializeField] SpriteRenderer socketRenderer;
    [SerializeField] Color pluggedColor = new(0.45f, 0.95f, 0.6f);
    [SerializeField] float pickupRadius = 0.7f;
    [SerializeField] float plugRadius = 0.7f;
    [Tooltip("Unplugs once the owner is this far from the socket. Bigger than Plug Radius so it doesn't flicker at the edge.")]
    [SerializeField] float unplugRadius = 1.0f;
    [Tooltip("Seconds a plug stays in before popping out, unless the other plugs are in by then too. The window for plugging in together.")]
    [SerializeField] float syncWindow = 1f;
    [Tooltip("Where the owner holds the plug: x is forward (toward where they face), y is up.")]
    [SerializeField] Vector2 holdOffset = new(0.45f, -0.05f);

    public bool IsCarried { get; private set; }
    public bool IsPlugged { get; private set; }

    Color socketIdleColor;
    float pluggedAt;
    bool ejected, locked; // ejected: must step away before plugging in again. locked: the level is won

    void Awake() => ApplyArt();

    public void ApplyArt()
    {
        UsePlugArt();
        if (!socketRenderer) return;
        socketIdleColor = socketRenderer.color;
        UseSocketArt();
    }

    bool IsPositive => owner && owner.Ability == PlayerAbility.Dash;

    // The body colour of the plug drawings.
    Color DrawnColor => IsPositive ? new Color32(83, 45, 115, 255) : new Color32(243, 165, 0, 255);

    // Replaces the plug's plain shapes with its drawing, flipped so the prongs point down.
    void UsePlugArt()
    {
        var body = transform.Find("Body");
        if (!owner || !body || !body.TryGetComponent(out SpriteRenderer plain)) return;
        // The pivot is the middle of the drawn body, so it sits where the old body did.
        var sprite = ArtSprites.Get(IsPositive ? "PlugPositive" : "PlugNegative", 0.5f, new Vector2(0.5f, 154f / 410f));
        if (!sprite) return;

        foreach (var shape in GetComponentsInChildren<SpriteRenderer>()) ArtLayer.Hide(shape);
        var art = ArtLayer.Add(transform, plain);
        art.sprite = sprite;
        art.flipY = true;
        if (!ArtLayer.Previewing) plain.color = DrawnColor; // the cable takes its colour from the body
    }

    // Draws the socket face, tinted with the socket's colour, and shrinks its +/- mark to fit between
    // the two holes.
    void UseSocketArt()
    {
        var face = ArtSprites.Get("SocketFace", 1f, new Vector2(0.5f, 0.5f));
        if (!face) return;
        if (ArtLayer.Previewing)
        {
            PreviewSocketArt(face);
            return;
        }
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

    // The editor preview of UseSocketArt: the same look, drawn over the socket instead of changing it.
    void PreviewSocketArt(Sprite face)
    {
        var drawn = ArtLayer.Add(socketRenderer.transform, socketRenderer);
        drawn.sprite = face;
        drawn.color = owner ? DrawnColor : socketRenderer.color;
        ArtLayer.Hide(socketRenderer);
        foreach (Transform part in socketRenderer.transform.parent)
        {
            bool mark = part.name == "Stem" || part.name == "Bar";
            bool lead = part.name == "Cable" && owner;
            if ((!mark && !lead) || !part.TryGetComponent(out SpriteRenderer shape)) continue;
            var copy = ArtLayer.Add(part, shape, "Art " + part.name);
            copy.sprite = shape.sprite;
            copy.color = mark ? shape.color : DrawnColor;
            if (mark) copy.transform.localScale = new Vector3(0.5f, 0.5f, 1f);
            ArtLayer.Hide(shape);
        }
    }

    void FixedUpdate()
    {
        if (!owner) return;

        Vector2 player = owner.transform.position;
        if (locked) return;
        if (ejected && Vector2.Distance(player, socket.position) > unplugRadius) ejected = false;

        if (IsPlugged)
        {
            if (Vector2.Distance(player, socket.position) > unplugRadius) Unplug();
            else if (Time.time - pluggedAt > syncWindow)
            {
                // Nobody joined in time: out it pops, and the owner has to step away and try again.
                Unplug();
                ejected = true;
                Audio.Play("SfxPlugPickup");
            }
        }
        else if (!IsCarried)
        {
            IsCarried = Vector2.Distance(player, transform.position) <= pickupRadius;
            if (IsCarried)
            {
                Audio.Play("SfxPlugPickup");
                Tip.Show("pickup", "You picked up your plug. Carry it to your socket.");
            }
        }
        else if (!ejected && Vector2.Distance(player, socket.position) <= plugRadius) PlugIn();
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
        pluggedAt = Time.time;
        Audio.Play("SfxPlugIn");
        Tip.Show("plugin", "Plugged in! Your partner has to plug in within a second, or the plug pops out.");
        transform.position = socket.position;
        if (socketRenderer) socketRenderer.color = pluggedColor;
    }

    // The level is won: every plug stays in.
    public void Lock() => locked = true;

    void Unplug()
    {
        IsPlugged = false;
        IsCarried = true;
        if (socketRenderer) socketRenderer.color = socketIdleColor;
    }
}
