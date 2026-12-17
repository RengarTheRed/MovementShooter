using UnityEngine;

public enum PickupType { Health, InfiniteAmmo, Invincibility }

/// <summary>Floating pickup. Health is only consumed if you're hurt.</summary>
public class Pickup : MonoBehaviour
{
    public PickupType type;
    [Tooltip("Child that bobs and spins.")]
    public Transform visual;

    private Vector3 _basePos;
    private float _phase;

    private void Awake()
    {
        if (visual) _basePos = visual.localPosition;
        _phase = Random.value * 10f;
    }

    private void Update()
    {
        if (visual == null) return;
        visual.localPosition = _basePos + Vector3.up * Mathf.Sin((Time.time + _phase) * 2.5f) * 0.12f;
        visual.Rotate(0f, 90f * Time.deltaTime, 0f, Space.World);
    }

    private void OnTriggerEnter(Collider other)
    {
        var player = other.GetComponentInParent<Player>();
        if (player == null || player.Dead) return;

        bool used;
        switch (type)
        {
            case PickupType.Health:
                used = player.Heal(4f);
                if (used) HUD.Toast("+4 HEALTH", 1f);
                break;
            case PickupType.InfiniteAmmo:
                player.Weapons.GiveInfiniteAmmo(8f);
                HUD.Toast("INFINITE AMMO", 1.5f);
                used = true;
                break;
            default:
                player.GiveInvincibility(6f);
                HUD.Toast("INVINCIBLE", 1.5f);
                used = true;
                break;
        }

        if (!used) return;
        Sfx.UI(Sfx.Pickup, 0.8f);
        Destroy(gameObject);
    }

    /// <summary>Enemy drop: mostly health, sometimes a power-up. Disappears after a while.</summary>
    public static void DropRandom(Vector3 position)
    {
        var assets = GameAssets.Instance;
        if (assets == null) return;
        float r = Random.value;
        var t = r < 0.7f ? PickupType.Health : r < 0.85f ? PickupType.InfiniteAmmo : PickupType.Invincibility;
        var prefab = assets.PickupPrefab(t);
        if (prefab == null) return;
        // Drop onto the floor below the enemy.
        if (Physics.Raycast(position, Vector3.down, out var hit, 5f, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
            position = hit.point;
        var p = Instantiate(prefab, position, Quaternion.identity);
        Destroy(p.gameObject, 25f);
    }
}
