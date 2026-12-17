using UnityEngine;

/// <summary>Player health, regen, power-ups, death/respawn and interaction.</summary>
public class Player : MonoBehaviour, IDamageable
{
    public float maxHealth = 10f;
    public float regenDelay = 5f;
    public float regenPerSecond = 0.5f;
    public float interactRange = 3.5f;

    [Header("Parts")]
    public PlayerMovement movement;
    public PlayerLook look;
    public PlayerWeapons weapons;
    public Camera playerCamera;

    public float Health { get; private set; }
    public bool Dead { get; private set; }
    public float InvincibleTime { get; private set; }
    public IInteractable Focused { get; private set; }

    public PlayerMovement Movement => movement;
    public PlayerLook Look => look;
    public PlayerWeapons Weapons => weapons;
    public Camera Camera => playerCamera;

    public Team Team => Team.Player;
    public bool IsAlive => !Dead;
    public Vector3 Center => transform.position + Vector3.up * (Movement != null && Movement.Crouching ? 0.6f : 1.1f);
    public Vector3 EyePosition => Camera.transform.position;

    private float _lastDamageTime = -100f;
    private bool _controls;

    private void Awake()
    {
        Health = maxHealth;
    }

    public void SetControls(bool enabled)
    {
        _controls = enabled;
        Movement.InputEnabled = enabled;
        Look.InputEnabled = enabled;
        Weapons.InputEnabled = enabled;
    }

    public void SetCameraActive(bool active)
    {
        Camera.enabled = active;
        var listener = Camera.GetComponent<AudioListener>();
        if (listener) listener.enabled = active;
        Weapons.SetViewModelVisible(active);
    }

    private void Update()
    {
        if (Dead) return;
        float dt = Time.deltaTime;

        if (InvincibleTime > 0f) InvincibleTime -= dt;

        if (Health < maxHealth && Time.time - _lastDamageTime > regenDelay)
            Health = Mathf.Min(maxHealth, Health + regenPerSecond * dt);

        UpdateInteraction();
    }

    private void UpdateInteraction()
    {
        Focused = null;
        if (!_controls) return;

        var ray = new Ray(Camera.transform.position, Camera.transform.forward);
        if (Physics.Raycast(ray, out var hit, interactRange, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
        {
            var interactable = hit.collider.GetComponentInParent<IInteractable>();
            if (interactable != null && interactable.CanInteract) Focused = interactable;
        }

        if (Focused != null && GameInput.Interact.WasPressedThisFrame()) Focused.Interact(this);
    }

    public void TakeDamage(DamageInfo info)
    {
        if (Dead || InvincibleTime > 0f) return;

        // Moving fast makes you harder to pin down: up to 40% less damage at full momentum.
        float amount = info.Amount * GameSettings.DamageTakenMultiplier * (1f - 0.4f * Movement.Momentum01);
        Health -= amount;
        _lastDamageTime = Time.time;

        Sfx.UI(Sfx.PlayerHurt, 0.8f);
        Look.AddShake(Mathf.Clamp(amount * 0.6f, 0.3f, 2f));
        HUD.DamageFlash(info.Direction);

        if (Health <= 0f) Die();
    }

    public bool Heal(float amount)
    {
        if (Dead || Health >= maxHealth) return false;
        Health = Mathf.Min(maxHealth, Health + amount);
        return true;
    }

    public void GiveInvincibility(float seconds) => InvincibleTime = Mathf.Max(InvincibleTime, seconds);

    /// <summary>Fell into a pit: small penalty, back to the checkpoint.</summary>
    public void FellOut()
    {
        if (Dead) return;
        Health -= 2f * GameSettings.DamageTakenMultiplier;
        _lastDamageTime = Time.time;
        if (Health <= 0f) { Die(); return; }
        Sfx.UI(Sfx.PlayerHurt, 0.8f);
        GameManager.Instance.ReturnToCheckpoint();
    }

    private void Die()
    {
        if (Dead) return;
        Dead = true;
        Health = 0f;
        Weapons.CancelZoom();
        SetControls(false);
        Movement.Velocity = Vector3.zero;
        GameManager.Instance.OnPlayerDied();
    }

    public void Respawn(Vector3 position, Quaternion rotation)
    {
        Dead = false;
        Health = maxHealth;
        InvincibleTime = 1.5f;
        Movement.Teleport(position, rotation);
        Look.SetLook(rotation.eulerAngles.y, 0f);
        Weapons.RefillAll();
    }
}
