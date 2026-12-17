using UnityEngine;

/// <summary>Mouse / stick look, camera roll from movement, speed FOV kick and zoom.</summary>
public class PlayerLook : MonoBehaviour
{
    public Transform cameraRig;
    public Camera cam;
    public PlayerMovement movement;

    public bool InputEnabled = true;
    /// <summary>When > 0 the camera zooms to this FOV (sniper scope).</summary>
    public float ZoomFov;

    private float _pitch;
    private float _recoil;
    private float _shake;

    private const float MouseDegreesPerPixel = 0.08f;
    private const float StickDegreesPerSecond = 200f;

    private void LateUpdate()
    {
        float dt = Time.unscaledDeltaTime;
        bool zoomed = ZoomFov > 0f;

        if (InputEnabled && Time.timeScale > 0f)
        {
            float sens = GameSettings.Sensitivity * (zoomed ? 0.4f : 1f);
            Vector2 delta = GameInput.Look.ReadValue<Vector2>() * (MouseDegreesPerPixel * sens);
            delta += GameInput.LookStick.ReadValue<Vector2>() * (StickDegreesPerSecond * sens * Time.deltaTime);
            if (GameSettings.InvertY) delta.y = -delta.y;

            transform.Rotate(0f, delta.x, 0f, Space.World);
            _pitch = Mathf.Clamp(_pitch - delta.y, -89f, 89f);
        }

        _recoil = Mathf.Lerp(_recoil, 0f, 12f * dt);
        _shake = Mathf.MoveTowards(_shake, 0f, 3f * dt);
        Vector2 shake = Random.insideUnitCircle * _shake;

        float roll = movement != null ? movement.CameraRoll : 0f;
        cameraRig.localRotation = Quaternion.Euler(_pitch - _recoil + shake.y, shake.x, roll);

        float momentum = movement != null ? movement.Momentum01 : 0f;
        float targetFov = zoomed ? ZoomFov : GameSettings.FieldOfView + momentum * 10f;
        cam.fieldOfView = Mathf.Lerp(cam.fieldOfView, targetFov, (zoomed ? 18f : 6f) * dt);
    }

    public void AddRecoil(float degrees) => _recoil += degrees;
    public void AddShake(float amount) => _shake = Mathf.Max(_shake, amount);

    public void SetLook(float yaw, float pitch)
    {
        transform.rotation = Quaternion.Euler(0f, yaw, 0f);
        _pitch = pitch;
    }
}
