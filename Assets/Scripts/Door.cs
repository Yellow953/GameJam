using UnityEngine;

// Slides open while any of its pressure plates is held down, and shuts again when they're all released.
[RequireComponent(typeof(Collider2D))]
public class Door : MonoBehaviour
{
    [SerializeField] PressurePlate[] plates;
    [Tooltip("How far the door slides up when open.")]
    [SerializeField] float openHeight = 3f;
    [SerializeField] float speed = 12f;

    public bool IsOpen { get; private set; }

    Collider2D blocker;
    Vector3 closedPosition;

    void Awake()
    {
        blocker = GetComponent<Collider2D>();
        closedPosition = transform.position;
    }

    void FixedUpdate()
    {
        IsOpen = false;
        foreach (var plate in plates)
            if (plate && plate.IsPressed) IsOpen = true;

        // The collider switches off as soon as it starts opening, so nobody gets stuck on a half-open door.
        blocker.enabled = !IsOpen;
        var target = closedPosition + (IsOpen ? Vector3.up * openHeight : Vector3.zero);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.fixedDeltaTime);
    }
}
