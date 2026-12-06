using UnityEngine;

// A fan: a box of moving air starting at this transform. Blowing up, it lifts players; blowing
// sideways, it drifts them along. Players riding a wire are not affected.
// It only blows while someone is riding its Power Wire; a fan without one stays off.
public class Fan : MonoBehaviour, IHasArt
{
    [SerializeField] Vector2 direction = Vector2.up;
    [Tooltip("How far the air reaches along Direction.")]
    [SerializeField, Min(0.5f)] float reach = 8f;
    [SerializeField, Min(0.5f)] float width = 2.4f;
    [Tooltip("Rise speed (blowing up) or drift speed (blowing sideways).")]
    [SerializeField] float speed = 7f;
    [Tooltip("How quickly the air gets a player to full speed (up, or along a side wind). An updraft's must beat gravity (about 30).")]
    [SerializeField] float lift = 70f;
    [Tooltip("Optional sprites that stream along the air so it can be seen.")]
    [SerializeField] Transform[] streaks;

    [Header("Power")]
    [Tooltip("The wire that switches the fan on while someone rides it. Only the player allowed on that kind of wire can.")]
    [SerializeField] Wire powerWire;
    [Tooltip("Optional cable drawn from the power wire to the fan; lights up while powered.")]
    [SerializeField] LineRenderer link;
    [SerializeField] Color onColor = new(1f, 0.7f, 0.28f);
    [SerializeField] Color offColor = new(0.35f, 0.3f, 0.25f);

    [Header("Look")]
    [Tooltip("How fast the blades turn at full power, in turns per second.")]
    [SerializeField, Min(0.1f)] float spinRate = 3f;
    [Tooltip("Seconds the blades take to reach full speed.")]
    [SerializeField, Min(0.01f)] float spinUpTime = 0.6f;
    [Tooltip("About how long the blades take to stop once the power goes (the air stops at once). They ease out and come to rest in the drawing's pose.")]
    [SerializeField, Min(0.01f)] float spinDownTime = 0.9f;
    [Tooltip("Motion blur across each blade at full speed, as a fraction of the blade picture's height.")]
    [SerializeField, Range(0f, 0.5f)] float maxBlur = 0.3f;

    const float SideWindSink = 0.8f; // how fast a player sinks while a side wind carries them

    public bool IsPowered
    {
        get
        {
            if (!powerWire) return false;
            foreach (var player in players)
                if (player && player.CurrentWire == powerWire) return true;
            return false;
        }
    }

    PlayerController[] players = new PlayerController[0];
    SpriteRenderer still, hub;
    readonly SpriteRenderer[] blades = new SpriteRenderer[3];
    Sprite bladeSharp, bladeBlurred;
    MaterialPropertyBlock bladeBlock;
    float spin; // blade speed, radians per second
    float angle = Mathf.PI * 0.5f; // the turn; starts like the drawing, one blade pointing at the viewer
    float stopAt = -1f; // while coasting to a stop: the turn the blades will come to rest at
    int hubOrder;

    // The drawing (495 px across, drawn as wide as the air column) is a three-bladed fan seen from slightly
    // above. From it: the hub, and one blade measured from the hub's centre (with room above and below for
    // the blur). These are its measurements, in drawing pixels.
    const float DrawingWidthPixels = 495f, HubWidthPixels = 162f, BladeWidthPixels = 249f;
    const float HubHeightPixels = 110f;  // the hub's centre above the bottom of the drawing
    const float Foreshorten = 0.45f;     // a blade pointing at the viewer looks this much shorter
    const float BladeTiltDegrees = 12f;  // the blade is drawn leaning up this much; the turn supplies the tilt
    // The drawing's pose (one blade at the viewer) comes round every third of a turn.
    const float RestAngle = Mathf.PI * 0.5f, RestStep = Mathf.PI * 2f / 3f;
    static readonly Vector2 HubPivot = new(0.494f, 0.731f), BladePivot = new(0f, 0.281f);
    static readonly int BlurId = Shader.PropertyToID("_Blur"), BlurDirId = Shader.PropertyToID("_BlurDir");

    void Awake()
    {
        players = FindObjectsByType<PlayerController>(FindObjectsSortMode.None);
        ApplyArt();
    }

    // Replaces the plain base bar with the fan drawing, as wide as the air column and facing Direction.
    // Standing still it's the drawing itself; while the blades turn it's a hub with three blades going
    // round it (see Spin).
    public void ApplyArt()
    {
        float unit = width / DrawingWidthPixels; // world units per drawing pixel
        var stillSprite = ArtSprites.Get("FanStill", width, new Vector2(0.5f, 0f));
        var hubSprite = ArtSprites.Get("FanHub", HubWidthPixels * unit, HubPivot);
        bladeSharp = ArtSprites.Get("FanBlade", BladeWidthPixels * unit, BladePivot);
        bladeBlurred = ArtSprites.Get("FanBladeBlur", BladeWidthPixels * unit, BladePivot);
        if (!stillSprite || !hubSprite || !bladeSharp || !bladeBlurred) return;

        var fanBase = transform.Find("Base");
        var plain = fanBase ? fanBase.GetComponent<SpriteRenderer>() : null;
        still = ArtLayer.Add(transform, plain);
        still.transform.localRotation = Quaternion.FromToRotation(Vector3.up, Dir);
        still.sprite = stillSprite;

        hub = ArtLayer.Add(transform, plain, "Art Hub");
        hub.transform.localRotation = Quaternion.FromToRotation(Vector3.up, Dir);
        hub.transform.localPosition = Dir * (HubHeightPixels * unit);
        hub.sprite = hubSprite;
        hubOrder = hub.sortingOrder;

        var blur = Resources.Load<Material>("FanSpin");
        for (int i = 0; i < blades.Length; i++)
        {
            blades[i] = ArtLayer.Add(hub.transform, plain, "Art Blade " + (i + 1));
            blades[i].sprite = bladeSharp;
            if (blur) blades[i].sharedMaterial = blur;
        }
        PlaceBlades();
        ShowSpinning(false);
        if (plain) ArtLayer.Hide(plain);
    }

    // The still drawing while the blades are stopped, the turning hub and blades while they move.
    void ShowSpinning(bool spinning)
    {
        if (still) still.enabled = !spinning;
        if (hub) hub.enabled = spinning;
        foreach (var blade in blades)
            if (blade) blade.enabled = spinning;
    }

    Vector2 Dir => direction.normalized;
    Vector2 Center => (Vector2)transform.position + Dir * (reach * 0.5f);
    Vector2 Size => Mathf.Abs(Dir.y) > Mathf.Abs(Dir.x) ? new Vector2(width, reach) : new Vector2(reach, width);
    // The moving air, for effects (FanAirFx).
    public Vector2 AirDirection => Dir;
    public float AirReach => reach;
    public float AirWidth => width;
    public float AirSpeed => speed;

    bool wasPowered;

    void FixedUpdate()
    {
        if (!IsPowered) return;

        foreach (var hit in Physics2D.OverlapBoxAll(Center, Size, 0f))
        {
            var body = hit.attachedRigidbody;
            if (!body || body.bodyType != RigidbodyType2D.Dynamic || !body.TryGetComponent(out PlayerController player)) continue;

            if (Mathf.Abs(Dir.y) > Mathf.Abs(Dir.x))
            {
                var v = body.linearVelocity;
                v.y = Mathf.MoveTowards(v.y, speed * Mathf.Sign(Dir.y), lift * Time.fixedDeltaTime);
                body.linearVelocity = v;
            }
            else
            {
                // Sideways: the player drifts with the wind, is shoved up to its speed (at the same rate an
                // updraft lifts) and held up, only sinking slowly, so the fan carries them along its air.
                float wind = speed * Mathf.Sign(Dir.x);
                player.SetWind(wind);
                var v = body.linearVelocity;
                if (v.x * Mathf.Sign(wind) < Mathf.Abs(wind)) v.x = Mathf.MoveTowards(v.x, wind, lift * Time.fixedDeltaTime);
                if (v.y < -SideWindSink) v.y = Mathf.MoveTowards(v.y, -SideWindSink, lift * Time.fixedDeltaTime);
                body.linearVelocity = v;
            }
        }
    }

    void Update()
    {
        bool powered = IsPowered;
        if (powered && !wasPowered)
        {
            Audio.PlayAny(1f, "SfxFanActivate", "SfxFanActivate2");
            Tip.Show("fan", "A fan switched on. Step into its air to be pushed along. It stops when its wire is let go.");
        }
        wasPowered = powered;
        if (link) link.startColor = link.endColor = powered ? onColor : offColor;
        Spin(powered);

        if (streaks == null) return;
        var side = new Vector2(-Dir.y, Dir.x);
        for (int i = 0; i < streaks.Length; i++)
        {
            streaks[i].gameObject.SetActive(powered);
            float t = Mathf.Repeat(Time.time * speed / reach + i / (float)streaks.Length, 1f);
            float across = (Mathf.Repeat(i * 0.618f, 1f) - 0.5f) * width * 0.8f;
            streaks[i].position = (Vector2)transform.position + Dir * (t * reach) + side * across;
        }
    }

    // Spins the blades up while powered and down when not, and blurs them by how fast they go.
    void Spin(bool powered)
    {
        if (!hub) return;
        float fullSpeed = spinRate * 2f * Mathf.PI;
        if (powered)
        {
            stopAt = -1f;
            spin = Mathf.MoveTowards(spin, fullSpeed, fullSpeed / spinUpTime * Time.deltaTime);
            angle = Mathf.Repeat(angle + spin * Time.deltaTime, 2f * Mathf.PI);
        }
        else if (spin > 0f) CoastToRest(fullSpeed / spinDownTime);
        ShowSpinning(spin > 0f);
        PlaceBlades();

        float speed01 = spin / fullSpeed;
        bladeBlock ??= new MaterialPropertyBlock();
        foreach (var blade in blades)
        {
            if (!blade) continue;
            blade.sprite = speed01 > 0.5f ? bladeBlurred : bladeSharp;
            blade.GetPropertyBlock(bladeBlock);
            bladeBlock.SetFloat(BlurId, speed01 * maxBlur);
            bladeBlock.SetVector(BlurDirId, new Vector4(0f, 1f, 0f, 0f)); // across the blade, the way it sweeps
            blade.SetPropertyBlock(bladeBlock);
        }
    }

    // Brakes evenly so the blades stop exactly in the drawing's pose, where the still drawing takes over
    // without a jump: picks the first such pose they can stop at, then follows the braking curve
    // (speed = sqrt(2 x braking x distance left)) down to it.
    void CoastToRest(float braking)
    {
        if (stopAt < 0f)
        {
            float stoppingDistance = spin * spin / (2f * braking);
            stopAt = angle + Mathf.Repeat(RestAngle - angle, RestStep);
            while (stopAt - angle < stoppingDistance) stopAt += RestStep;
        }
        float left = stopAt - angle;
        spin = Mathf.Min(spin, Mathf.Sqrt(2f * braking * Mathf.Max(left, 0f)));
        angle += spin * Time.deltaTime;
        if (spin < 0.05f || angle >= stopAt)
        {
            angle = RestAngle;
            spin = 0f;
            stopAt = -1f;
        }
    }

    // Each blade turns in a flat circle seen from slightly above: across the screen it moves with the
    // cosine of its turn, and toward the viewer (lower down, foreshortened) with the sine. Blades on the
    // near side are drawn wider and in front of the hub; far ones narrower and behind it.
    void PlaceBlades()
    {
        for (int i = 0; i < blades.Length; i++)
        {
            if (!blades[i]) continue;
            float turn = angle + i * 2f * Mathf.PI / blades.Length;
            float across = Mathf.Cos(turn), toward = Mathf.Sin(turn);
            var reach = new Vector2(across, -toward * Foreshorten);
            // Mirror the drawing for blades pointing left instead of turning it upside down, so every tip
            // keeps the drawing's upward tilt.
            float side = across < 0f ? -1f : 1f;
            var t = blades[i].transform;
            t.localRotation = Quaternion.Euler(0f, 0f, side * (Mathf.Atan2(reach.y, Mathf.Abs(reach.x)) * Mathf.Rad2Deg - BladeTiltDegrees));
            float thickness = toward > 0f ? 1f + 0.8f * toward : 1f + 0.3f * toward; // nearer looks bigger
            t.localScale = new Vector3(side * reach.magnitude, thickness, 1f);
            blades[i].sortingOrder = hubOrder + (toward > 0f ? 1 : -1);
        }
    }

    void OnDrawGizmos()
    {
        Gizmos.color = new Color(0.5f, 0.85f, 1f, 0.6f);
        Gizmos.DrawWireCube(Center, Size);
    }
}
