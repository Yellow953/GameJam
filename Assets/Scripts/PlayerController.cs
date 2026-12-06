using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public enum PlayerAbility { Dash, DoubleJump }

// One of the two players: run, jump, its own ability (dash or double jump), and riding wires.
[RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
public class PlayerController : MonoBehaviour, IHasArt
{
    [System.Serializable]
    public struct Controls
    {
        public Key left, right, jump, ability;
    }

    [SerializeField] PlayerAbility ability = PlayerAbility.Dash;
    [SerializeField] Controls keys = new() { left = Key.A, right = Key.D, jump = Key.W, ability = Key.LeftShift };
    [Tooltip("Which connected gamepad also controls this player. -1 = keyboard only.")]
    [SerializeField] int gamepadIndex = 0;

    [Header("Movement")]
    [SerializeField] float moveSpeed = 6f;
    [SerializeField] float groundAcceleration = 60f;
    [SerializeField] float airAcceleration = 35f;
    [SerializeField] float jumpVelocity = 10f;
    [SerializeField] float coyoteTime = 0.1f;
    [SerializeField] float jumpBufferTime = 0.12f;
    [SerializeField] float fallOutY = -8f;

    [Header("Abilities")]
    [SerializeField] float dashSpeed = 20f;
    [SerializeField] float dashDuration = 0.18f;
    [Tooltip("Extra jumps in the air when the ability is Double Jump.")]
    [SerializeField] int extraJumps = 1;

    [Header("Wires")]
    [Tooltip("Seconds before the wire you just left can grab you again.")]
    [SerializeField] float wireRegrabDelay = 0.35f;

    public PlayerAbility Ability => ability;
    public bool IsGrounded { get; private set; }
    public bool IsOnWire => wire;
    public Wire CurrentWire => wire;
    // -1 looking left, 1 looking right.
    public float Facing => facing;

    Rigidbody2D body;
    CircleCollider2D circle;
    Vector2 spawnPoint;
    float gravityScale;
    float moveInput, facing = 1f;
    float coyoteTimer, jumpBufferTimer, dashTimer;
    int airJumpsLeft;
    float wind, floorSpeed;
    bool dashAvailable;
    Wire wire, lastWire;
    float wireDistance, wireHeading, regrabTime;

    void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        circle = GetComponent<CircleCollider2D>();
        circle.sharedMaterial = new PhysicsMaterial2D("Player") { friction = 0f };
        gravityScale = body.gravityScale;
        spawnPoint = body.position;
        ApplyArt();
    }

    // The character drawing in place of the plain circle: Lola for "+" (dash), Billy for "-" (double
    // jump), standing on the bottom of the circle. Only the look changes; the circle still collides.
    // Both are drawn at the same scale (Billy's hat makes him a little taller).
    // Both pictures are the same 128 x 128 square (ready for sprite sheets), feet on the bottom row, about
    // twice their size on a 1080p screen. Lola is 117 px tall in hers: 1.15 units.
    const float CharacterUnitsPerPixel = 1.15f / 117f;
    // The animated version, used when Resources/CharacterSheet is there: 128 x 128 frames, 7 to a row. Rows
    // from the top: Lola idle, Lola walking, Billy idle, Billy walking (walking faces right). Same scale as
    // the single pictures: Lola stands 97.4 px tall in her idle frames, 1.15 units.
    const string SheetName = "CharacterSheet";
    const int SheetFrame = 128, SheetFramesPerRow = 7;
    const float SheetUnitsPerPixel = 1.15f / 97.44f, SheetFps = 10f;
    static readonly Dictionary<int, Sprite[]> sheetRows = new();
    SpriteRenderer art, plain;
    Color plainColor;
    Sprite[] idleFrames, walkFrames;

    public void ApplyArt()
    {
        string drawing = ability == PlayerAbility.Dash ? "CharacterLola" : "CharacterBilly";
        var texture = Resources.Load<Texture2D>(drawing);
        plain = GetComponent<SpriteRenderer>();
        if (!texture || !plain) return;
        var sprite = ArtSprites.Get(drawing, texture.height * CharacterUnitsPerPixel, new Vector2(0.5f, 0f), byHeight: true);
        int firstRow = ability == PlayerAbility.Dash ? 0 : 2;
        idleFrames = SheetRow(firstRow);
        walkFrames = SheetRow(firstRow + 1);
        if (idleFrames != null && walkFrames != null) sprite = idleFrames[0];
        else idleFrames = walkFrames = null;
        art = ArtLayer.Add(transform, plain);
        art.sprite = sprite;
        var c = GetComponent<CircleCollider2D>();
        art.transform.localPosition = new Vector3(c.offset.x, c.offset.y - c.radius, 0f);
        art.transform.localScale = Vector3.one / Mathf.Max(0.0001f, transform.lossyScale.x);
        plainColor = plain.color;
        ArtLayer.Hide(plain);
        foreach (var part in GetComponentsInChildren<SpriteRenderer>(true))
            if (part != art && part != plain && !part.name.StartsWith("Art")) ArtLayer.Hide(part); // the +/- sign
    }

    // One row of the sheet as sprites with their pivot at the bottom middle, or null without the sheet.
    static Sprite[] SheetRow(int row)
    {
        if (sheetRows.TryGetValue(row, out var frames) && frames != null && frames[0]) return frames;
        var sheet = Resources.Load<Texture2D>(SheetName);
        if (!sheet || sheet.height < (row + 1) * SheetFrame) return null;
        frames = new Sprite[SheetFramesPerRow];
        float top = sheet.height - row * SheetFrame; // texture rows count from the bottom
        for (int i = 0; i < frames.Length; i++)
            frames[i] = Sprite.Create(sheet, new Rect(i * SheetFrame, top - SheetFrame, SheetFrame, SheetFrame),
                new Vector2(0.5f, 0f), 1f / SheetUnitsPerPixel, 0, SpriteMeshType.FullRect);
        return sheetRows[row] = frames;
    }

    // Faces the way it last moved, walks while moving, and darkens when the circle would (a laser hit).
    void LateUpdate()
    {
        if (!art) return;
        if (idleFrames != null)
        {
            bool walking = moveInput != 0f || (!IsGrounded && Mathf.Abs(body.linearVelocity.x) > 0.5f);
            var frames = walking ? walkFrames : idleFrames;
            art.sprite = frames[(int)(Time.time * SheetFps) % frames.Length];
        }
        art.flipX = facing < 0f;
        float Lum(Color c) => c.r * 0.3f + c.g * 0.59f + c.b * 0.11f;
        float k = Mathf.Clamp01(Lum(plain.color) / Mathf.Max(0.001f, Lum(plainColor)));
        art.color = new Color(k, k, k, plain.color.a);
    }

    void Update()
    {
        // Paused: keep the current input and state exactly as they were, so resuming carries on in place.
        if (LevelManager.InputBlocked) return;

        moveInput = ReadMove();
        if (moveInput != 0f) facing = Mathf.Sign(moveInput);
        if (JumpPressed()) jumpBufferTimer = jumpBufferTime;
        bool abilityPressed = AbilityPressed();

        jumpBufferTimer -= Time.deltaTime;
        coyoteTimer -= Time.deltaTime;

        if (transform.position.y < fallOutY) Respawn();

        // On a wire the ability is the only way off.
        if (wire)
        {
            if (ability == PlayerAbility.DoubleJump && jumpBufferTimer > 0f)
            {
                LeaveWire();
                Jump(); // the air jump is still there for a double jump off the wire
                Audio.Play("SfxDoubleJump");
            }
            else if (ability == PlayerAbility.Dash && abilityPressed)
            {
                LeaveWire();
                StartDash();
            }
            return;
        }

        if (jumpBufferTimer > 0f)
        {
            if (coyoteTimer > 0f) Jump();
            else if (ability == PlayerAbility.DoubleJump && airJumpsLeft > 0)
            {
                airJumpsLeft--;
                Jump();
                Audio.Play("SfxDoubleJump");
            }
        }
        if (abilityPressed && ability == PlayerAbility.Dash && dashAvailable && dashTimer <= 0f) StartDash();
    }

    void FixedUpdate()
    {
        float drift = wind; // a fan sets this again every step it's blowing on us
        wind = 0f;

        if (wire)
        {
            RideWire(Time.fixedDeltaTime);
            return;
        }

        // On a rising elevator "standing still" means moving up with it.
        IsGrounded = CheckGround() && body.linearVelocity.y <= floorSpeed + (floorSpeed > 0f ? 0.5f : 0.01f);
        if (IsGrounded)
        {
            coyoteTimer = coyoteTime;
            airJumpsLeft = extraJumps;
            dashAvailable = true;
        }

        if (dashTimer > 0f)
        {
            dashTimer -= Time.fixedDeltaTime;
            if (dashTimer <= 0f) EndDash();
            return;
        }

        var v = body.linearVelocity;
        v.x = Mathf.MoveTowards(v.x, moveInput * moveSpeed + drift, (IsGrounded ? groundAcceleration : airAcceleration) * Time.fixedDeltaTime);
        body.linearVelocity = v;
    }

    bool CheckGround()
    {
        var b = circle.bounds;
        floorSpeed = 0f;
        foreach (var hit in Physics2D.OverlapBoxAll(new Vector2(b.center.x, b.min.y - 0.05f), new Vector2(b.size.x * 0.6f, 0.1f), 0f))
            // Level geometry or the other player; not a wire this player passes through.
            if (hit != circle && !hit.isTrigger && !Physics2D.GetIgnoreCollision(circle, hit))
            {
                if (hit.TryGetComponent(out Elevator elevator)) floorSpeed = elevator.VerticalSpeed;
                return true;
            }
        return false;
    }

    void Jump()
    {
        jumpBufferTimer = 0f;
        coyoteTimer = 0f;
        body.linearVelocity = new Vector2(body.linearVelocity.x, jumpVelocity);
    }

    void StartDash()
    {
        dashAvailable = false;
        Audio.Play("SfxDash");
        dashTimer = dashDuration;
        float direction = moveInput != 0f ? Mathf.Sign(moveInput) : facing;
        body.gravityScale = 0f;
        body.linearVelocity = new Vector2(direction * dashSpeed, 0f);
    }

    void EndDash()
    {
        dashTimer = 0f;
        body.gravityScale = gravityScale;
        body.linearVelocity = new Vector2(body.linearVelocity.x * 0.4f, 0f);
    }

    // Sideways push from a fan, for the next physics step.
    public void SetWind(float speed) => wind = speed;

    public void TryRideWire(Wire target)
    {
        if (wire || (target == lastWire && Time.time < regrabTime)) return;

        wire = target;
        wireDistance = target.ClosestDistance(body.position);
        wireHeading = wireDistance < target.Length * 0.5f ? 1f : -1f; // head for the far end first
        dashTimer = 0f;
        IsGrounded = false;
        airJumpsLeft = extraJumps; // catching a wire refreshes your ability, so wires can be chained
        dashAvailable = true;
        body.bodyType = RigidbodyType2D.Kinematic;
        body.linearVelocity = Vector2.zero;
    }

    // Back and forth between the ends until the player uses their ability.
    void RideWire(float dt)
    {
        wireDistance += wireHeading * wire.Speed * dt;
        if (wireDistance >= wire.Length)
        {
            wireDistance = wire.Length;
            wireHeading = -1f;
        }
        else if (wireDistance <= 0f)
        {
            wireDistance = 0f;
            wireHeading = 1f;
        }
        body.MovePosition(wire.PointAt(wireDistance));
    }

    void LeaveWire()
    {
        Vector2 velocity = wire.Direction * (wireHeading * wire.Speed);
        lastWire = wire;
        regrabTime = Time.time + wireRegrabDelay;
        wire = null;

        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = gravityScale;
        body.linearVelocity = velocity;
        coyoteTimer = 0f;
    }

    // Stops this player for good (game over). Reloading the scene brings it back.
    public void Freeze(Vector2 position)
    {
        enabled = false; // no more input or fall-out respawn
        wire = null;
        body.linearVelocity = Vector2.zero;
        body.simulated = false; // no gravity, collisions or wire triggers
        transform.position = position;
    }

    public void Respawn()
    {
        wire = null;
        dashTimer = 0f;
        body.bodyType = RigidbodyType2D.Dynamic;
        body.gravityScale = gravityScale;
        body.linearVelocity = Vector2.zero;
        body.position = spawnPoint;
        transform.position = spawnPoint;
    }

    Gamepad Pad => gamepadIndex >= 0 && gamepadIndex < Gamepad.all.Count ? Gamepad.all[gamepadIndex] : null;

    float ReadMove()
    {
        float x = 0f;
        var kb = Keyboard.current;
        if (kb != null)
        {
            if (kb[keys.left].isPressed) x -= 1f;
            if (kb[keys.right].isPressed) x += 1f;
        }
        var pad = Pad;
        if (pad != null)
        {
            float stick = pad.leftStick.x.ReadValue() + pad.dpad.x.ReadValue();
            if (Mathf.Abs(stick) > 0.3f) x = Mathf.Sign(stick);
        }
        return x;
    }

    bool JumpPressed()
    {
        var kb = Keyboard.current;
        var pad = Pad;
        return (kb != null && kb[keys.jump].wasPressedThisFrame) || (pad != null && (pad.buttonWest.wasPressedThisFrame
            // Double jump is that player's special move, so it's on Cross too.
            || (ability == PlayerAbility.DoubleJump && pad.buttonSouth.wasPressedThisFrame)));
    }

    bool AbilityPressed()
    {
        var kb = Keyboard.current;
        var pad = Pad;
        return (kb != null && keys.ability != Key.None && kb[keys.ability].wasPressedThisFrame)
            || (pad != null && (pad.buttonSouth.wasPressedThisFrame || pad.rightShoulder.wasPressedThisFrame));
    }
}
