using UnityEngine;

/// <summary>
/// Momentum-based first person movement on a CharacterController:
/// sprint, jump (with coyote time + buffering), crouch, crouch-slide, wall running and wall jumps.
/// Speed is preserved through the air and decays slowly on the ground so chaining moves pays off.
/// </summary>
[RequireComponent(typeof(CharacterController))]
public class PlayerMovement : MonoBehaviour
{
    [Header("Ground")]
    public float walkSpeed = 7f;
    public float sprintSpeed = 11f;
    public float crouchSpeed = 3.5f;
    public float groundAccel = 70f;
    public float groundDecel = 55f;
    public float overspeedDecay = 9f;

    [Header("Air")]
    public float airAccel = 20f;
    public float gravity = 24f;
    public float jumpHeight = 1.5f;
    public float terminalVelocity = 45f;

    [Header("Slide")]
    public float slideBoost = 4f;
    public float slideMaxSpeed = 17f;
    public float slideFriction = 6f;
    public float slideCooldown = 0.6f;

    [Header("Wall run")]
    public float wallRunSpeed = 11.5f;
    public float wallRunMinSpeed = 4.5f;
    public float wallRunMaxTime = 1.8f;
    public float wallJumpPush = 7.5f;
    public float wallCheckDistance = 0.75f;

    [Header("Crouch")]
    public float standHeight = 1.8f;
    public float crouchHeight = 1.0f;
    public float standEye = 1.6f;
    public float crouchEye = 0.85f;

    [Header("Parts")]
    [Tooltip("Eye pivot; lowered while crouching.")]
    public Transform cameraRig;

    public Vector3 Velocity;
    public bool InputEnabled = true;
    public bool Grounded { get; private set; }
    public bool WallRunning { get; private set; }
    public bool Sliding { get; private set; }
    public bool Crouching { get; private set; }
    public bool Sprinting { get; private set; }
    public float HorizontalSpeed => new Vector3(Velocity.x, 0, Velocity.z).magnitude;
    /// <summary>0 at walking pace, 1 at very high speed. Drives damage reduction, ammo regen and FOV.</summary>
    public float Momentum01 => Mathf.InverseLerp(walkSpeed + 0.5f, 15f, HorizontalSpeed);
    public float CameraRoll { get; private set; }
    public float GravityScale { get; private set; } = 1f;

    private CharacterController _cc;
    private float _coyote, _jumpBuffer, _wallRunTime, _wallCooldown, _slideCooldownTimer, _ungroundTimer;
    private Vector3 _wallNormal, _lastWallNormal;
    private float _wallRunSpeedCurrent;
    private MovingPlatform _platform;
    private bool _wasGrounded;

    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        Vector2 input = InputEnabled ? Vector2.ClampMagnitude(GameInput.Move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        bool jumpPressed = InputEnabled && GameInput.Jump.WasPressedThisFrame();
        bool crouchPressed = InputEnabled && GameInput.Crouch.WasPressedThisFrame();
        bool crouchHeld = InputEnabled && GameInput.Crouch.IsPressed();
        if (InputEnabled && GameInput.Sprint.WasPressedThisFrame()) Sprinting = true;
        if (input.y < 0.1f) Sprinting = false;

        GravityScale = LowGravityZone.GetScale(transform.position + Vector3.up);
        _jumpBuffer = jumpPressed ? 0.15f : _jumpBuffer - dt;
        _wallCooldown -= dt;
        _slideCooldownTimer -= dt;
        _ungroundTimer -= dt;

        GroundCheck();
        if (Grounded)
        {
            _coyote = 0.12f;
            _lastWallNormal = Vector3.zero;
            if (WallRunning) EndWallRun();
        }
        else _coyote -= dt;

        // Ride moving platforms.
        if (Grounded && _platform != null && _platform.Delta != Vector3.zero) _cc.Move(_platform.Delta);

        Vector3 wishDir = transform.right * input.x + transform.forward * input.y;
        Vector3 h = new Vector3(Velocity.x, 0f, Velocity.z);

        // Slide: crouch while moving fast on the ground (or land while holding crouch).
        bool justLanded = Grounded && !_wasGrounded;
        if (Grounded && !Sliding && h.magnitude > walkSpeed * 0.85f &&
            (crouchPressed || (justLanded && crouchHeld)))
            StartSlide(ref h);

        if (WallRunning) UpdateWallRun(dt, input, crouchPressed, ref h);
        else if (Grounded) GroundMove(dt, wishDir, crouchHeld, ref h);
        else
        {
            AirMove(dt, wishDir, ref h);
            TryStartWallRun(input, crouchHeld, ref h);
        }

        UpdateCrouch(dt, crouchHeld || Sliding);

        Velocity = new Vector3(h.x, Velocity.y, h.z);
        _wasGrounded = Grounded;
        _cc.Move(Velocity * dt);

        // Camera roll toward/away from walls while wall running, slight lean while sliding.
        float targetRoll = 0f;
        if (WallRunning) targetRoll = Vector3.Dot(transform.right, -_wallNormal) * 12f;
        else if (Sliding) targetRoll = -4f;
        CameraRoll = Mathf.Lerp(CameraRoll, targetRoll, 10f * dt);
    }

    // ---------------------------------------------------------------------------------

    private void GroundCheck()
    {
        Grounded = false;
        _platform = null;
        if (_ungroundTimer > 0f || Velocity.y > 1f) return;

        float r = _cc.radius * 0.9f;
        Vector3 origin = transform.position + Vector3.up * (r + 0.1f);
        if (Physics.SphereCast(origin, r, Vector3.down, out var hit, 0.25f, Layers.EnvironmentMask,
                QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f)
        {
            Grounded = true;
            _platform = hit.collider.GetComponentInParent<MovingPlatform>();
        }
    }

    private void GroundMove(float dt, Vector3 wishDir, bool crouchHeld, ref Vector3 h)
    {
        if (Sliding)
        {
            float speed = Mathf.Max(0f, h.magnitude - slideFriction * dt);
            // Small amount of steering while sliding.
            Vector3 dir = h.sqrMagnitude > 0.01f ? h.normalized : transform.forward;
            if (wishDir.sqrMagnitude > 0.01f) dir = Vector3.RotateTowards(dir, wishDir, 1.2f * dt, 0f);
            h = dir * speed;
            if (speed < crouchSpeed + 0.5f || !crouchHeld) Sliding = false;
        }
        else
        {
            float target = Crouching ? crouchSpeed : Sprinting ? sprintSpeed : walkSpeed;
            float current = h.magnitude;
            Vector3 desired = wishDir * target;
            float rate = groundAccel;

            if (wishDir.sqrMagnitude < 0.01f) rate = groundDecel;
            else if (current > target && Vector3.Dot(h / current, wishDir.normalized) > 0.5f)
                desired = wishDir.normalized * Mathf.Max(target, current - overspeedDecay * dt);

            h = Vector3.MoveTowards(h, desired, rate * dt);
        }

        Velocity.y = -3f; // keep the controller glued to slopes and steps

        if (_jumpBuffer > 0f && _coyote > 0f) DoJump();
    }

    private void AirMove(float dt, Vector3 wishDir, ref Vector3 h)
    {
        float before = h.magnitude;
        h += wishDir * (airAccel * dt);
        float cap = Mathf.Max(before, sprintSpeed);
        if (h.magnitude > cap) h = h.normalized * cap;

        // Coyote jump just after running off a ledge.
        if (_jumpBuffer > 0f && _coyote > 0f)
        {
            DoJump();
            return;
        }

        Velocity.y = Mathf.Max(Velocity.y - gravity * GravityScale * dt, -terminalVelocity);
    }

    private void DoJump()
    {
        // Jump speed is based on normal gravity so low-gravity zones give big floaty jumps.
        Velocity.y = Mathf.Sqrt(2f * gravity * jumpHeight);
        _jumpBuffer = 0f;
        _coyote = 0f;
        _ungroundTimer = 0.1f;
        Grounded = false;
        Sliding = false;
    }

    private void StartSlide(ref Vector3 h)
    {
        Sliding = true;
        Sprinting = false;
        if (_slideCooldownTimer <= 0f)
        {
            h = h.normalized * Mathf.Min(h.magnitude + slideBoost, slideMaxSpeed);
            _slideCooldownTimer = slideCooldown;
        }
        Sfx.UI(Sfx.Swing, 0.5f);
    }

    // ---------------------------------------------------------------------------------

    private bool ProbeWall(Vector3 direction, out RaycastHit hit)
    {
        Vector3 origin = transform.position + Vector3.up * (_cc.height * 0.5f);
        if (Physics.Raycast(origin, direction, out hit, _cc.radius + wallCheckDistance, Layers.EnvironmentMask,
                QueryTriggerInteraction.Ignore))
            return Mathf.Abs(hit.normal.y) < 0.3f && hit.collider.GetComponentInParent<MovingPlatform>() == null;
        return false;
    }

    private void TryStartWallRun(Vector2 input, bool crouchHeld, ref Vector3 h)
    {
        if (_wallCooldown > 0f || crouchHeld || input.y < 0.1f || h.magnitude < wallRunMinSpeed) return;

        // Need some clearance under us so we don't wall run while basically on the floor.
        if (Physics.Raycast(transform.position + Vector3.up * 0.1f, Vector3.down, 0.6f, Layers.EnvironmentMask,
                QueryTriggerInteraction.Ignore)) return;

        RaycastHit hit;
        bool found = ProbeWall(transform.right, out hit) || ProbeWall(-transform.right, out hit) ||
                     ProbeWall((transform.forward + transform.right).normalized, out hit) ||
                     ProbeWall((transform.forward - transform.right).normalized, out hit);
        if (!found) return;

        // Can't immediately re-run the wall you just jumped off; land or use a different wall.
        if (_lastWallNormal != Vector3.zero && Vector3.Dot(hit.normal, _lastWallNormal) > 0.8f) return;

        Vector3 along = Vector3.Cross(hit.normal, Vector3.up);
        if (Vector3.Dot(along, h) < 0f) along = -along;
        // Must be moving roughly along the wall, not straight into it.
        if (Vector3.Dot(along, h.normalized) < 0.25f) return;

        WallRunning = true;
        Sliding = false;
        _wallNormal = hit.normal;
        _wallRunTime = 0f;
        _wallRunSpeedCurrent = Mathf.Max(h.magnitude, wallRunSpeed);
        Velocity.y = Mathf.Clamp(Velocity.y, 0.5f, 3f);
        h = along * _wallRunSpeedCurrent;
    }

    private void UpdateWallRun(float dt, Vector2 input, bool crouchPressed, ref Vector3 h)
    {
        _wallRunTime += dt;

        if (!ProbeWall(-_wallNormal, out var hit) || _wallRunTime > wallRunMaxTime || input.y < -0.1f ||
            crouchPressed)
        {
            EndWallRun();
            AirMove(dt, Vector3.zero, ref h);
            return;
        }

        _wallNormal = hit.normal;
        Vector3 along = Vector3.Cross(_wallNormal, Vector3.up);
        if (Vector3.Dot(along, h) < 0f) along = -along;

        // Keep entry speed but bleed off any excess slowly.
        _wallRunSpeedCurrent = Mathf.Max(wallRunSpeed, _wallRunSpeedCurrent - 2f * dt);
        h = along * _wallRunSpeedCurrent - _wallNormal * 1.5f; // small push keeps us on the wall

        // Very light gravity at first, heavier as the run runs out.
        float gScale = Mathf.Lerp(0.05f, 0.7f, _wallRunTime / wallRunMaxTime);
        Velocity.y = Mathf.Max(Velocity.y - gravity * GravityScale * gScale * dt, -5f);

        if (_jumpBuffer > 0f)
        {
            Vector3 look = transform.forward;
            look.y = 0f;
            h = along * _wallRunSpeedCurrent + _wallNormal * wallJumpPush + look.normalized * 1.5f;
            Velocity.y = Mathf.Sqrt(2f * gravity * jumpHeight) * 0.95f;
            _jumpBuffer = 0f;
            EndWallRun();
            Sfx.UI(Sfx.Swing, 0.4f);
        }
    }

    private void EndWallRun()
    {
        if (!WallRunning) return;
        WallRunning = false;
        _lastWallNormal = _wallNormal;
        _wallCooldown = 0.2f;
    }

    // ---------------------------------------------------------------------------------

    private void UpdateCrouch(float dt, bool wantCrouch)
    {
        if (WallRunning) wantCrouch = false;

        if (!wantCrouch && Crouching)
        {
            // Stand up only if there's head room.
            float r = _cc.radius * 0.9f;
            Vector3 bottom = transform.position + Vector3.up * (r + 0.05f);
            Vector3 top = transform.position + Vector3.up * (standHeight - r);
            if (Physics.CheckCapsule(bottom, top, r, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
                wantCrouch = true;
        }

        Crouching = wantCrouch;
        float targetHeight = Crouching ? crouchHeight : standHeight;
        _cc.height = Mathf.MoveTowards(_cc.height, targetHeight, 8f * dt);
        _cc.center = Vector3.up * (_cc.height * 0.5f);

        if (cameraRig != null)
        {
            float eye = Mathf.Lerp(crouchEye, standEye,
                Mathf.InverseLerp(crouchHeight, standHeight, _cc.height));
            var p = cameraRig.localPosition;
            cameraRig.localPosition = new Vector3(p.x, eye, p.z);
        }
    }

    private void OnControllerColliderHit(ControllerColliderHit hit)
    {
        // Bonk on ceilings.
        if (hit.normal.y < -0.5f && Velocity.y > 0f) Velocity.y = 0f;

        // Lose the part of our velocity going into walls (keeps momentum when glancing).
        if (!WallRunning && Mathf.Abs(hit.normal.y) < 0.5f)
        {
            Vector3 n = new Vector3(hit.normal.x, 0f, hit.normal.z).normalized;
            float into = Vector3.Dot(Velocity, n);
            if (into < 0f) Velocity -= n * into;
        }
    }

    public void AddImpulse(Vector3 impulse)
    {
        Velocity += impulse;
        if (impulse.y > 0f) _ungroundTimer = 0.15f;
    }

    public void Teleport(Vector3 position, Quaternion rotation)
    {
        _cc.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
        _cc.enabled = true;
        Velocity = Vector3.zero;
        WallRunning = Sliding = Sprinting = false;
        _lastWallNormal = Vector3.zero;
    }
}
