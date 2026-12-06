using UnityEngine;

// A platform that rises while any of its pressure plates is held, and comes back down when released.
// It waits rather than squash a player standing underneath.
[RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
public class Elevator : MonoBehaviour
{
    [SerializeField] PressurePlate[] plates;
    [Tooltip("How far the platform travels up from where it starts.")]
    [SerializeField] float rise = 6f;
    [SerializeField] float speed = 3f;

    public float VerticalSpeed { get; private set; }

    Rigidbody2D body;
    BoxCollider2D box;
    float bottom;
    bool wasUp;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        box = GetComponent<BoxCollider2D>();
        bottom = body.position.y;
    }

    void FixedUpdate()
    {
        bool up = false;
        foreach (var plate in plates)
            if (plate && plate.IsPressed) up = true;
        if (up && !wasUp)
        {
            Audio.Play("SfxElevatorActivate");
            Tip.Show("elevator", "The elevator rises while its button is held and sinks when you let go. It waits if someone is underneath.");
        }
        wasUp = up;

        float y = Mathf.MoveTowards(body.position.y, up ? bottom + rise : bottom, speed * Time.fixedDeltaTime);
        if (y < body.position.y && PlayerUnderneath()) y = body.position.y;

        VerticalSpeed = (y - body.position.y) / Time.fixedDeltaTime;
        body.MovePosition(new Vector2(body.position.x, y));
    }

    bool PlayerUnderneath()
    {
        var b = box.bounds;
        foreach (var hit in Physics2D.OverlapBoxAll(new Vector2(b.center.x, b.min.y - 0.45f), new Vector2(b.size.x * 0.95f, 0.8f), 0f))
            if (hit.attachedRigidbody && hit.attachedRigidbody.TryGetComponent(out PlayerController _))
                return true;
        return false;
    }
}
