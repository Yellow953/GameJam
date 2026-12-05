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
    SpriteRenderer art;
    Sprite upSprite, downSprite;

    void Awake()
    {
        if (!plate) return;
        plateRest = plate.transform.localPosition;
        UseArt();
    }

    // Swaps the plain bar for the drawn button, if the drawings are there.
    void UseArt()
    {
        var bottomCentre = new Vector2(0.5f, 0f);
        upSprite = ArtSprites.Get("ButtonUp", 1.2f, bottomCentre);
        downSprite = ArtSprites.Get("ButtonDown", 1.2f, bottomCentre);
        if (!upSprite || !downSprite) return;

        art = new GameObject("Art").AddComponent<SpriteRenderer>();
        art.transform.SetParent(transform, false);
        art.sprite = upSprite;
        art.sharedMaterial = plate.sharedMaterial;
        art.sortingLayerID = plate.sortingLayerID;
        art.sortingOrder = plate.sortingOrder;
        plate.enabled = false;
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

        if (art) art.sprite = IsPressed ? downSprite : upSprite;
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
