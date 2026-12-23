using UnityEngine;

/// <summary>Prefabs that gameplay spawns at runtime (enemies, portals, pickups, projectiles, effects).</summary>
[DefaultExecutionOrder(-900)]
public class GameAssets : MonoBehaviour
{
    public static GameAssets Instance { get; private set; }

    [Header("Enemies")]
    public Enemy meleeAlien;
    public Enemy gunAlien;
    public Enemy bossAlien;
    public Portal portal;

    [Header("Pickups")]
    public Pickup healthPickup;
    public Pickup infiniteAmmoPickup;
    public Pickup invincibilityPickup;

    [Header("Combat + effects")]
    public Projectile projectile;
    public LineRenderer tracer;
    public Renderer burst;
    [Tooltip("Particle hit spark, tinted per shot.")]
    public FxParticles impact;
    [Tooltip("Particle fireball, authored for a 1 m radius.")]
    public FxParticles explosion;
    [Tooltip("Small cube used for gibs and explosion debris.")]
    public Renderer debris;

    private void Awake() => Instance = this;

    private void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public Enemy EnemyPrefab(EnemyType type) => type switch
    {
        EnemyType.Gun => gunAlien,
        EnemyType.Boss => bossAlien,
        _ => meleeAlien
    };

    public Pickup PickupPrefab(PickupType type) => type switch
    {
        PickupType.InfiniteAmmo => infiniteAmmoPickup,
        PickupType.Invincibility => invincibilityPickup,
        _ => healthPickup
    };
}
