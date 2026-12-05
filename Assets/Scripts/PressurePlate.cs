using UnityEngine;

// A floor button that is pressed while any player stands on it. Doors listen to it.
public class PressurePlate : MonoBehaviour
{
    [Tooltip("Area above the plate that counts as standing on it (local space).")]
    [SerializeField] Vector2 detectSize = new(1.2f, 0.7f);
    [SerializeField] Vector2 detectOffset = new(0f, 0.35f);
    [SerializeField] SpriteRenderer plate;
    [SerializeField] Color idleColor = new(1f, 0.82f, 0.3f);
    [SerializeField] Color pressedColor = new(0.45f, 0.95f, 0.6f);

    public bool IsPressed { get; private set; }

    Vector3 plateRest;

    void Awake()
    {
        if (plate) plateRest = plate.transform.localPosition;
    }

    void FixedUpdate()
    {
        IsPressed = false;
        foreach (var hit in Physics2D.OverlapBoxAll((Vector2)transform.position + detectOffset, detectSize, 0f))
            if (hit.attachedRigidbody && hit.attachedRigidbody.TryGetComponent(out PlayerController _))
            {
                IsPressed = true;
                break;
            }

        if (!plate) return;
        plate.color = IsPressed ? pressedColor : idleColor;
        plate.transform.localPosition = plateRest + (IsPressed ? Vector3.down * 0.06f : Vector3.zero);
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.82f, 0.3f, 0.5f);
        Gizmos.DrawWireCube(transform.position + (Vector3)detectOffset, detectSize);
    }
}
