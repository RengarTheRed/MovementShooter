using UnityEngine;

/// <summary>
/// Momentum-based first person movement on a CharacterController:
/// sprint, jump (with coyote time + buffering), crouch, crouch-slide (faster down slopes), wall running,
/// wall jumps, ledge mantling and jump-pad launches.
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
    [Tooltip("Top speed when sliding down a slope.")]
    public float slopeSlideMaxSpeed = 26f;
    public float slideFriction = 6f;
    public float slideCooldown = 0.6f;

    [Header("Wall run")]
    public float wallRunSpeed = 11.5f;
    public float wallRunMinSpeed = 4.5f;
    public float wallRunMaxTime = 1.8f;
    public float wallJumpPush = 7.5f;
    public float wallCheckDistance = 0.95f;

    [Header("Mantle")]
    [Tooltip("Highest ledge (above your feet) you can pull yourself onto while airborne.")]
    public float mantleMaxHeight = 2.0f;
    public float mantleTime = 0.28f;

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
    public bool Mantling { get; private set; }
    public float HorizontalSpeed => new Vector3(Velocity.x, 0, Velocity.z).magnitude;
    /// <summary>0 at walking pace, 1 at very high speed. Drives damage reduction, ammo regen and FOV.</summary>
    public float Momentum01 => Mathf.InverseLerp(walkSpeed + 0.5f, 15f, HorizontalSpeed);
    public float CameraRoll { get; private set; }
    /// <summary>Set for one frame when landing: the downward speed we hit the ground at.</summary>
    public float LandImpact { get; private set; }

    private CharacterController _cc;
    private float _coyote, _jumpBuffer, _wallRunTime, _wallCooldown, _slideCooldownTimer, _ungroundTimer;
    private float _launchTimer, _stepDistance, _airTime;
    private Vector3 _wallNormal, _lastWallNormal, _groundNormal = Vector3.up;
    private float _wallRunSpeedCurrent;
    private bool _wasGrounded;
    private float _fallSpeed;

    // Mantle path.
    private Vector3 _mantleFrom, _mantleTo;
    private float _mantleT, _mantleExitSpeed;

    private void Awake()
    {
        _cc = GetComponent<CharacterController>();
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        LandImpact = 0f;

        if (Mantling)
        {
            UpdateMantle(dt);
            return;
        }

        Vector2 input = InputEnabled ? Vector2.ClampMagnitude(GameInput.Move.ReadValue<Vector2>(), 1f) : Vector2.zero;
        bool jumpPressed = InputEnabled && GameInput.Jump.WasPressedThisFrame();
        bool crouchPressed = InputEnabled && GameInput.Crouch.WasPressedThisFrame();
        bool crouchHeld = InputEnabled && GameInput.Crouch.IsPressed();
        if (InputEnabled && GameInput.Sprint.WasPressedThisFrame()) Sprinting = true;
        if (input.y < 0.1f) Sprinting = false;

        _jumpBuffer = jumpPressed ? 0.15f : _jumpBuffer - dt;
        _wallCooldown -= dt;
        _slideCooldownTimer -= dt;
        _ungroundTimer -= dt;
        _launchTimer -= dt;

        if (!Grounded) _fallSpeed = Mathf.Max(_fallSpeed, -Velocity.y);
        GroundCheck();
        if (Grounded)
        {
            _coyote = 0.12f;
            _lastWallNormal = Vector3.zero;
            if (WallRunning) EndWallRun();
        }
        else _coyote -= dt;

        bool justLanded = Grounded && !_wasGrounded;
        if (justLanded)
        {
            LandImpact = _fallSpeed;
            if (_airTime > 0.25f || _fallSpeed > 6f)
                Sfx.UI(Sfx.Land, Mathf.Clamp(0.25f + _fallSpeed * 0.03f, 0.25f, 0.8f), 0.1f);
            _launchTimer = 0f;
        }
        if (Grounded) { _fallSpeed = 0f; _airTime = 0f; }
        else _airTime += dt;

        Vector3 wishDir = transform.right * input.x + transform.forward * input.y;
        Vector3 h = new Vector3(Velocity.x, 0f, Velocity.z);

        // Slide: crouch while moving fast on the ground (or land while holding crouch).
        if (Grounded && !Sliding && h.magnitude > walkSpeed * 0.85f &&
            (crouchPressed || (justLanded && crouchHeld)))
            StartSlide(ref h);

        if (WallRunning) UpdateWallRun(dt, input, crouchPressed, ref h);
        else if (Grounded) GroundMove(dt, wishDir, crouchHeld, ref h);
        else
        {
            AirMove(dt, wishDir, ref h);
            TryStartWallRun(input, crouchHeld, ref h);
            if (!WallRunning && TryStartMantle(input)) return;
        }

        UpdateCrouch(dt, crouchHeld || Sliding);
        Footsteps(dt, h);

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
        _groundNormal = Vector3.up;
        if (_ungroundTimer > 0f || Velocity.y > 1f) return;

        float r = _cc.radius * 0.9f;
        Vector3 origin = transform.position + Vector3.up * (r + 0.1f);
        if (Physics.SphereCast(origin, r, Vector3.down, out var hit, 0.3f, Layers.EnvironmentMask,
                QueryTriggerInteraction.Ignore) && hit.normal.y > 0.6f)
        {
            Grounded = true;
            // The sphere cast normal is smoothed on edges; a ray gives the real surface slope.
            _groundNormal = Physics.Raycast(transform.position + Vector3.up * 0.3f, Vector3.down, out var ray, 0.8f,
                Layers.EnvironmentMask, QueryTriggerInteraction.Ignore) && ray.normal.y > 0.6f ? ray.normal : hit.normal;
        }
    }

    private void GroundMove(float dt, Vector3 wishDir, bool crouchHeld, ref Vector3 h)
    {
        // Downhill direction on the floor we're standing on (zero on flat ground).
        Vector3 downhill = new Vector3(_groundNormal.x, 0f, _groundNormal.z);
        float slopeSin = downhill.magnitude;
        if (slopeSin > 0.001f) downhill /= slopeSin;
        bool onSlope = slopeSin > 0.1f;

        if (Sliding)
        {
            float speed = h.magnitude;
            Vector3 dir = h.sqrMagnitude > 0.01f ? h.normalized : transform.forward;
            float along = onSlope ? Vector3.Dot(dir, downhill) : 0f;
            if (along > 0.2f)
            {
                // Sliding downhill picks up speed, so chutes and ramps fling you forward.
                speed = Mathf.Min(slopeSlideMaxSpeed, speed + gravity * slopeSin * along * 1.3f * dt);
                dir = Vector3.RotateTowards(dir, downhill, 0.6f * dt, 0f);
            }
            else speed = Mathf.Max(0f, speed - slideFriction * (1f - along * 2f) * dt);

            // Small amount of steering while sliding.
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

        // Keep the controller glued to slopes and steps, including when running fast downhill.
        float stick = 3f;
        if (onSlope)
        {
            float downhillSpeed = Vector3.Dot(h, downhill);
            if (downhillSpeed > 0f) stick += downhillSpeed * slopeSin / Mathf.Max(0.3f, _groundNormal.y);
        }
        Velocity.y = -stick;

        if (_jumpBuffer > 0f && _coyote > 0f) DoJump();
    }

    private void AirMove(float dt, Vector3 wishDir, ref Vector3 h)
    {
        float before = h.magnitude;
        // Less steering while a jump pad is carrying you, so you land where it aims.
        h += wishDir * (airAccel * (_launchTimer > 0f ? 0.3f : 1f) * dt);
        float cap = Mathf.Max(before, sprintSpeed);
        if (h.magnitude > cap) h = h.normalized * cap;

        // Coyote jump just after running off a ledge.
        if (_jumpBuffer > 0f && _coyote > 0f)
        {
            DoJump();
            return;
        }

        Velocity.y = Mathf.Max(Velocity.y - gravity * dt, -terminalVelocity);
    }

    private void DoJump()
    {
        Velocity.y = Mathf.Sqrt(2f * gravity * jumpHeight);
        _jumpBuffer = 0f;
        _coyote = 0f;
        _ungroundTimer = 0.1f;
        Grounded = false;
        Sliding = false;
        Sfx.UI(Sfx.Jump, 0.35f, 0.08f);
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
        Sfx.UI(Sfx.Slide, 0.55f);
    }

    private void Footsteps(float dt, Vector3 h)
    {
        bool onFeet = (Grounded && !Sliding) || WallRunning;
        if (!onFeet) { _stepDistance = 1.2f; return; }
        _stepDistance -= h.magnitude * dt;
        if (_stepDistance > 0f) return;
        _stepDistance = Crouching ? 1.6f : Mathf.Lerp(2.1f, 3.2f, Mathf.InverseLerp(walkSpeed, sprintSpeed + 2f, h.magnitude));
        if (h.magnitude > 1.5f) Sfx.UI(Sfx.Footstep, Crouching ? 0.12f : 0.22f, 0.15f);
    }

    // ---------------------------------------------------------------------------------

    private bool ProbeWall(Vector3 direction, out RaycastHit hit)
    {
        Vector3 origin = transform.position + Vector3.up * (_cc.height * 0.5f);
        if (Physics.Raycast(origin, direction, out hit, _cc.radius + wallCheckDistance, Layers.EnvironmentMask,
                QueryTriggerInteraction.Ignore))
            return Mathf.Abs(hit.normal.y) < 0.3f;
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
        _launchTimer = 0f;
        _wallNormal = hit.normal;
        _wallRunTime = 0f;
        _wallRunSpeedCurrent = Mathf.Max(h.magnitude, wallRunSpeed);
        Velocity.y = Mathf.Clamp(Velocity.y, 0.5f, 3f);
        h = along * _wallRunSpeedCurrent;
        _stepDistance = 0f;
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
        Velocity.y = Mathf.Max(Velocity.y - gravity * gScale * dt, -5f);

        if (_jumpBuffer > 0f)
        {
            Vector3 look = transform.forward;
            look.y = 0f;
            h = along * _wallRunSpeedCurrent + _wallNormal * wallJumpPush + look.normalized * 1.5f;
            Velocity.y = Mathf.Sqrt(2f * gravity * jumpHeight) * 0.95f;
            _jumpBuffer = 0f;
            EndWallRun();
            Sfx.UI(Sfx.Jump, 0.4f, 0.08f);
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

    /// <summary>
    /// Airborne and pushing into a ledge that's within reach: pull yourself up onto it.
    /// Makes platforming forgiving: a jump that comes up a little short still lands.
    /// </summary>
    private bool TryStartMantle(Vector2 input)
    {
        if (input.y < 0.3f || Velocity.y > 7f || _launchTimer > 0.15f) return false;

        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        fwd.Normalize();
        Vector3 feet = transform.position;
        float reach = _cc.radius + 0.45f;

        // Something in front of the chest...
        if (!Physics.Raycast(feet + Vector3.up * 0.9f, fwd, out var wall, reach, Layers.EnvironmentMask,
                QueryTriggerInteraction.Ignore) || Mathf.Abs(wall.normal.y) > 0.3f) return false;
        if (Vector3.Dot(fwd, -wall.normal) < 0.5f) return false;

        // ...with a walkable top we can reach.
        Vector3 inward = -new Vector3(wall.normal.x, 0f, wall.normal.z).normalized;
        Vector3 probe = wall.point + inward * (_cc.radius + 0.15f);
        probe.y = feet.y + mantleMaxHeight + 0.3f;
        if (!Physics.Raycast(probe, Vector3.down, out var top, mantleMaxHeight + 0.3f, Layers.EnvironmentMask,
                QueryTriggerInteraction.Ignore) || top.normal.y < 0.7f) return false;
        float rise = top.point.y - feet.y;
        if (rise < 0.35f || rise > mantleMaxHeight) return false;

        // Room to stand up there?
        float r = _cc.radius * 0.95f;
        Vector3 standAt = new Vector3(probe.x, top.point.y + 0.03f, probe.z);
        if (Physics.CheckCapsule(standAt + Vector3.up * (r + 0.05f), standAt + Vector3.up * (standHeight - r), r,
                Layers.EnvironmentMask, QueryTriggerInteraction.Ignore)) return false;

        Mantling = true;
        WallRunning = Sliding = false;
        _mantleFrom = feet;
        _mantleTo = standAt;
        _mantleT = 0f;
        _mantleExitSpeed = Mathf.Max(HorizontalSpeed * 0.6f, walkSpeed * 0.8f);
        Velocity = Vector3.zero;
        _cc.enabled = false;
        Sfx.UI(Sfx.Mantle, 0.5f, 0.08f);
        return true;
    }

    private void UpdateMantle(float dt)
    {
        _mantleT += dt / mantleTime;
        float k = Mathf.Clamp01(_mantleT);
        // Up first, then over the edge.
        float ky = 1f - (1f - k) * (1f - k);
        float kxz = k * k;
        Vector3 p = new Vector3(
            Mathf.Lerp(_mantleFrom.x, _mantleTo.x, kxz),
            Mathf.Lerp(_mantleFrom.y, _mantleTo.y, ky),
            Mathf.Lerp(_mantleFrom.z, _mantleTo.z, kxz));
        transform.position = p;
        CameraRoll = Mathf.Lerp(CameraRoll, 0f, 10f * dt);

        if (k >= 1f)
        {
            Mantling = false;
            _cc.enabled = true;
            Vector3 fwd = transform.forward;
            fwd.y = 0f;
            Velocity = fwd.normalized * _mantleExitSpeed + Vector3.down * 2f;
            _wasGrounded = true;
            _coyote = 0.12f;
            _fallSpeed = 0f;
        }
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

    /// <summary>Jump pads: replaces the velocity and briefly damps air control so the arc lands on target.</summary>
    public void Launch(Vector3 velocity, float flightTime)
    {
        if (Mantling) return;
        Velocity = velocity;
        WallRunning = Sliding = false;
        _ungroundTimer = 0.2f;
        _launchTimer = flightTime * 0.85f;
        _coyote = 0f;
        _jumpBuffer = 0f;
        Grounded = false;
    }

    public void Teleport(Vector3 position, Quaternion rotation)
    {
        Mantling = false;
        _cc.enabled = false;
        transform.SetPositionAndRotation(position, Quaternion.Euler(0f, rotation.eulerAngles.y, 0f));
        _cc.enabled = true;
        Velocity = Vector3.zero;
        WallRunning = Sliding = Sprinting = false;
        _lastWallNormal = Vector3.zero;
        _launchTimer = 0f;
        _fallSpeed = 0f;
        _wasGrounded = true;
    }
}
