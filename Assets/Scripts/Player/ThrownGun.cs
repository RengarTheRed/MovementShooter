using UnityEngine;

/// <summary>
/// The player's gun after being thrown. Hitting an enemy deals damage and refills all ammo,
/// then the gun flies back to the player's hand (it's "automatically caught").
/// </summary>
public class ThrownGun : MonoBehaviour
{
    private const float Damage = 3f;
    private const float Radius = 0.35f;
    private const float OutTime = 0.6f;
    private const float ReturnTime = 0.25f;

    private PlayerWeapons _owner;
    private Transform _hand;
    private Vector3 _velocity;
    private float _timer;
    private bool _returning;
    private bool _hitEnemy;
    private Vector3 _returnFrom;

    public void Launch(PlayerWeapons owner, Vector3 velocity, Transform hand)
    {
        _owner = owner;
        _hand = hand;
        _velocity = velocity;
        foreach (var r in GetComponentsInChildren<Renderer>()) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        _timer += dt;

        if (!_returning)
        {
            _velocity += Vector3.down * 9f * dt;
            float dist = _velocity.magnitude * dt;
            if (Physics.SphereCast(transform.position, Radius, _velocity.normalized, out var hit, dist,
                    Layers.ShootMask, QueryTriggerInteraction.Ignore))
            {
                var target = Combat.Find(hit.collider);
                if (target != null && target.Team == Team.Player)
                {
                    transform.position += _velocity * dt; // ignore our own collider
                }
                else
                {
                    if (target != null && target.IsAlive)
                    {
                        _hitEnemy = target.Team == Team.Enemy;
                        target.TakeDamage(new DamageInfo(Damage, hit.point, _velocity.normalized, Team.Player));
                        if (_hitEnemy) HUD.HitMarker();
                    }
                    Fx.Burst(hit.point, Mats.Interact, 0.5f);
                    Sfx.At(Sfx.Hit, hit.point, 0.8f);
                    StartReturn();
                }
            }
            else transform.position += _velocity * dt;

            transform.Rotate(720f * dt, 0f, 0f, Space.Self);
            if (_timer > OutTime) StartReturn();
        }
        else
        {
            float t = Mathf.Clamp01(_timer / ReturnTime);
            transform.position = Vector3.Lerp(_returnFrom, _hand.position, t * t);
            transform.Rotate(0f, 900f * dt, 0f, Space.Self);
            if (t >= 1f)
            {
                _owner.OnGunReturned(_hitEnemy);
                Destroy(gameObject);
            }
        }
    }

    private void StartReturn()
    {
        _returning = true;
        _returnFrom = transform.position;
        _timer = 0f;
    }
}
