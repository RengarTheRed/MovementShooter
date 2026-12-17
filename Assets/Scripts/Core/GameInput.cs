using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Static access to the gameplay actions in Assets/Input/GameControls.inputactions
/// (the "Gameplay" map). Rebind keys by editing that asset.
/// </summary>
public static class GameInput
{
    public static InputAction Move, Look, LookStick, Jump, Fire, Zoom, Crouch, Sprint,
        Interact, Throw, SwitchWeapon, Weapon1, Weapon2, Scroll, Pause;

    private static InputActionMap _map;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _map?.Disable();
        _map = null;
    }

    public static void Init(InputActionAsset asset)
    {
        var map = asset.FindActionMap("Gameplay", true);
        if (_map == map) return;
        _map?.Disable();
        _map = map;

        Move = map.FindAction("Move", true);
        Look = map.FindAction("Look", true);
        LookStick = map.FindAction("LookStick", true);
        Jump = map.FindAction("Jump", true);
        Fire = map.FindAction("Fire", true);
        Zoom = map.FindAction("Zoom", true);
        Crouch = map.FindAction("Crouch", true);
        Sprint = map.FindAction("Sprint", true);
        Interact = map.FindAction("Interact", true);
        Throw = map.FindAction("Throw", true);
        SwitchWeapon = map.FindAction("SwitchWeapon", true);
        Weapon1 = map.FindAction("Weapon1", true);
        Weapon2 = map.FindAction("Weapon2", true);
        Scroll = map.FindAction("Scroll", true);
        Pause = map.FindAction("Pause", true);
        map.Enable();
    }

    public static bool UsingGamepad => Gamepad.current != null &&
                                       Gamepad.current.lastUpdateTime > (Mouse.current?.lastUpdateTime ?? 0);
}
