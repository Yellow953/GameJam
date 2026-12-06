using UnityEngine;

// Slides open while any of its pressure plates is held down, and shuts again when they're all released.
[RequireComponent(typeof(Collider2D))]
public class Door : MonoBehaviour, IHasArt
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
        ApplyArt();
    }

    // Swaps the plain block for the door drawing, stretched over it (turned upright for tall doors).
    public void ApplyArt()
    {
        if (!TryGetComponent(out SpriteRenderer plain)) return;
        var sprite = ArtSprites.Get("Door", 1f, new Vector2(0.5f, 0.5f));
        if (!sprite) return;

        Vector2 size = transform.lossyScale;
        bool upright = size.y > size.x;
        var art = ArtLayer.Add(transform, plain);
        // The block is a 1x1 square scaled to the door's size, so stretching the drawing to 1x1 fills it.
        art.transform.localRotation = Quaternion.Euler(0f, 0f, upright ? 90f : 0f);
        Vector2 drawn = sprite.bounds.size;
        art.transform.localScale = new Vector3(1f / drawn.x, 1f / drawn.y, 1f);
        art.sprite = sprite;
        ArtLayer.Hide(plain);
    }

    void FixedUpdate()
    {
        IsOpen = false;
        foreach (var plate in plates)
            if (plate && plate.IsPressed) IsOpen = true;
        if (IsOpen) Tip.Show("door", "A door opens while its button is held. Its button may be far away, so work together.");

        // The collider switches off as soon as it starts opening, so nobody gets stuck on a half-open door.
        blocker.enabled = !IsOpen;
        var target = closedPosition + (IsOpen ? Vector3.up * openHeight : Vector3.zero);
        transform.position = Vector3.MoveTowards(transform.position, target, speed * Time.fixedDeltaTime);
    }
}
