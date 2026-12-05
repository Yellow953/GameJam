using UnityEngine;

// A plug only its owner can pick up. Carry it to its socket to plug it in; once in, it stays.
public class Plug : MonoBehaviour
{
    [SerializeField] PlayerController owner;
    [SerializeField] Transform socket;
    [SerializeField] SpriteRenderer socketRenderer;
    [SerializeField] Color pluggedColor = new(0.45f, 0.95f, 0.6f);
    [SerializeField] float pickupRadius = 0.7f;
    [SerializeField] float plugRadius = 0.7f;
    [Tooltip("How far behind the owner the plug trails while carried.")]
    [SerializeField] float trailDistance = 0.7f;

    public bool IsCarried { get; private set; }
    public bool IsPlugged { get; private set; }

    void FixedUpdate()
    {
        if (IsPlugged || !owner) return;

        Vector2 player = owner.transform.position;
        if (!IsCarried) IsCarried = Vector2.Distance(player, transform.position) <= pickupRadius;
        else if (Vector2.Distance(player, socket.position) <= plugRadius) PlugIn();
    }

    void LateUpdate()
    {
        if (IsCarried) transform.position = owner.transform.position + Vector3.left * (owner.Facing * trailDistance);
    }

    void PlugIn()
    {
        IsCarried = false;
        IsPlugged = true;
        transform.position = socket.position;
        if (socketRenderer) socketRenderer.color = pluggedColor;
    }
}
