using UnityEngine;

// A laser beam on a timer: off, then a flickering warning line, then on. While it's on, a player touching
// the beam loses the level. The beam starts at this transform and runs along its local right (+x), so
// rotate the object to aim it.
public class Laser : MonoBehaviour
{
    [SerializeField, Min(0.5f)] float length = 10f;
    [Tooltip("Width of the part that hurts.")]
    [SerializeField, Min(0.05f)] float thickness = 0.2f;

    [Header("Timing (seconds)")]
    [SerializeField, Min(0.1f)] float offTime = 2.5f;
    [Tooltip("The warning flicker before it fires.")]
    [SerializeField, Min(0f)] float warnTime = 1f;
    [SerializeField, Min(0.1f)] float onTime = 1.5f;
    [Tooltip("Where in its cycle this laser starts, so two lasers can run out of step.")]
    [SerializeField, Min(0f)] float startOffset;

    [Header("Look")]
    [SerializeField] SpriteRenderer beam;
    [SerializeField] SpriteRenderer glow;
    [Tooltip("Thin line that flickers, faster and faster, while the laser is about to fire.")]
    [SerializeField] SpriteRenderer warning;
    [Tooltip("The emitter lights that pulse during the warning and glow while it's on.")]
    [SerializeField] SpriteRenderer[] lights;
    [SerializeField] Color color = new(1f, 0.22f, 0.3f);
    [SerializeField] Color lightIdle = new(0.3f, 0.12f, 0.16f);

    public bool IsOn { get; private set; }
    public bool IsWarning { get; private set; }
    // For effects (LaserFx): the beam's size and colour, where its emitter lights are, and how far through
    // the warning it is (0 at the start, 1 as it fires).
    public float Length => length;
    public float Thickness => thickness;
    public Color Colour => color;
    public SpriteRenderer[] Lights => lights;
    public float Charge => IsWarning && warnTime > 0f ? Mathf.Clamp01((Mathf.Repeat(clock, offTime + warnTime + onTime) - offTime) / warnTime) : IsOn ? 1f : 0f;

    LevelManager level;
    float clock;

    void Awake()
    {
        level = FindFirstObjectByType<LevelManager>();
        clock = startOffset;
        Layout();
        UpdateState();
    }

    void Update()
    {
        clock += Time.deltaTime; // paused time stops the cycle too
        UpdateState();
        if (IsWarning) Tip.Show("laser", "Lasers flicker just before they fire. Wait for the beam to go off, then run through.");
        UpdateLook();
    }

    void FixedUpdate()
    {
        if (!IsOn || !level || level.IsGameOver || level.IsComplete) return;

        Vector2 center = transform.TransformPoint(new Vector3(length * 0.5f, 0f, 0f));
        foreach (var hit in Physics2D.OverlapBoxAll(center, new Vector2(length, thickness), transform.eulerAngles.z))
        {
            if (hit.attachedRigidbody && hit.attachedRigidbody.TryGetComponent(out PlayerController player))
            {
                level.Hazard(player);
                return;
            }
        }
    }

    void UpdateState()
    {
        float t = Mathf.Repeat(clock, offTime + warnTime + onTime);
        bool wasOn = IsOn;
        IsWarning = t >= offTime && t < offTime + warnTime;
        IsOn = t >= offTime + warnTime;
        if (IsOn && !wasOn && Time.timeSinceLevelLoad > 0.1f) Audio.Play("SfxLaser", 0.7f);
    }

    void UpdateLook()
    {
        // 0 at the start of the warning, 1 when it fires.
        float charge = warnTime > 0f ? Mathf.Clamp01((Mathf.Repeat(clock, offTime + warnTime + onTime) - offTime) / warnTime) : 1f;
        bool flicker = Mathf.Repeat(clock * Mathf.Lerp(4f, 14f, charge), 1f) < 0.5f;

        if (beam) beam.enabled = IsOn;
        if (glow)
        {
            glow.enabled = IsOn;
            glow.color = new Color(color.r, color.g, color.b, 0.3f + 0.1f * Mathf.Sin(clock * 40f));
        }
        if (warning)
        {
            warning.enabled = IsWarning && flicker;
            warning.color = new Color(color.r, color.g, color.b, Mathf.Lerp(0.35f, 0.8f, charge));
        }

        Color lit = IsOn ? color : IsWarning ? (flicker ? Color.Lerp(lightIdle, color, 0.4f + 0.6f * charge) : lightIdle) : lightIdle;
        if (lights != null)
            foreach (var light in lights)
                if (light) light.color = lit;
    }

    // Stretches the beam sprites (1 x 1 unit squares) along the laser.
    void Layout()
    {
        void Fit(SpriteRenderer sr, float width)
        {
            if (!sr) return;
            sr.transform.localPosition = new Vector3(length * 0.5f, 0f, 0f);
            sr.transform.localRotation = Quaternion.identity;
            sr.transform.localScale = new Vector3(length, width, 1f);
        }
        Fit(beam, thickness * 0.6f);
        Fit(glow, thickness * 2.2f);
        Fit(warning, 0.05f);
        if (beam) beam.color = Color.Lerp(color, Color.white, 0.55f);
    }

    void OnValidate() => Layout();

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(1f, 0.3f, 0.3f, 0.6f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(new Vector3(length * 0.5f, 0f, 0f), new Vector3(length, thickness, 0f));
    }
}
