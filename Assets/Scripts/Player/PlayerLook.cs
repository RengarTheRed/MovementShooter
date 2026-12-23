using UnityEngine;

/// <summary>
/// Mouse / stick look, plus everything the camera does to sell movement: roll from wall runs,
/// speed FOV, FOV kicks (jump pads, slides), landing dip, subtle head bob, recoil, shake and zoom.
/// </summary>
public class PlayerLook : MonoBehaviour
{
    public Transform cameraRig;
    public Camera cam;
    public PlayerMovement movement;

    public bool InputEnabled = true;
    /// <summary>When > 0 the camera zooms to this FOV (sniper scope).</summary>
    public float ZoomFov;
    /// <summary>Look input applied this frame (degrees), used for weapon sway.</summary>
    public Vector2 LookDelta { get; private set; }

    private float _pitch;
    private float _recoil;
    private float _shake;
    private float _fovKick;
    private float _dip, _dipVelocity;
    private float _bobPhase;
    private bool _wasSliding;

    private const float MouseDegreesPerPixel = 0.08f;
    private const float StickDegreesPerSecond = 200f;

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        float gdt = Time.deltaTime;
        bool zoomed = ZoomFov > 0f;
        LookDelta = Vector2.zero;

        if (InputEnabled && Time.timeScale > 0f)
        {
            float sens = GameSettings.Sensitivity * (zoomed ? 0.4f : 1f);
            Vector2 delta = GameInput.Look.ReadValue<Vector2>() * (MouseDegreesPerPixel * sens);
            delta += GameInput.LookStick.ReadValue<Vector2>() * (StickDegreesPerSecond * sens * Time.deltaTime);
            if (GameSettings.InvertY) delta.y = -delta.y;

            transform.Rotate(0f, delta.x, 0f, Space.World);
            _pitch = Mathf.Clamp(_pitch - delta.y, -89f, 89f);
            LookDelta = delta;
        }

        _recoil = Mathf.Lerp(_recoil, 0f, 12f * dt);
        _shake = Mathf.MoveTowards(_shake, 0f, 3f * dt);
        _fovKick = Mathf.Lerp(_fovKick, 0f, 4f * dt);
        Vector2 shake = Random.insideUnitCircle * _shake;

        // Landing dip: a damped spring pushed down by the impact speed.
        if (movement != null)
        {
            if (movement.LandImpact > 4f) _dipVelocity -= Mathf.Min(movement.LandImpact, 25f) * 0.22f;
            if (movement.Sliding && !_wasSliding) _fovKick += 5f;
            _wasSliding = movement.Sliding;
        }
        _dipVelocity += (-_dip * 120f - _dipVelocity * 14f) * gdt;
        _dip += _dipVelocity * gdt;

        // Very subtle head bob while running on the ground.
        float bob = 0f;
        if (movement != null && movement.Grounded && !movement.Sliding && gdt > 0f)
        {
            float speed = movement.HorizontalSpeed;
            _bobPhase += gdt * Mathf.Lerp(0f, 11f, Mathf.Clamp01(speed / movement.sprintSpeed));
            bob = Mathf.Sin(_bobPhase) * 0.025f * Mathf.Clamp01(speed / movement.walkSpeed);
        }

        float roll = movement != null ? movement.CameraRoll : 0f;
        cameraRig.localRotation = Quaternion.Euler(_pitch - _recoil + shake.y - _dip * 8f, shake.x, roll);
        cam.transform.localPosition = new Vector3(0f, Mathf.Max(_dip, -0.35f) + bob, 0f);

        float momentum = movement != null ? movement.Momentum01 : 0f;
        float targetFov = zoomed ? ZoomFov : GameSettings.FieldOfView + momentum * 10f + _fovKick;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, (zoomed ? 18f : 8f) * dt);
    }

    public void AddRecoil(float degrees) => _recoil += degrees;
    public void AddShake(float amount) => _shake = Mathf.Max(_shake, amount);
    /// <summary>Brief FOV widening (jump pads, boosts).</summary>
    public void AddKick(float fovDegrees) => _fovKick = Mathf.Max(_fovKick, fovDegrees);

    public void SetLook(float yaw, float pitch)
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        _pitch = pitch;
        _dip = _dipVelocity = 0f;
    }
}
