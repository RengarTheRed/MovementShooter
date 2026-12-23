using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// Bigger, slower alien with a semi-auto rifle. Keeps its distance, strafes, and fires slow,
/// clearly visible projectiles that a moving player can dodge.
/// </summary>
public class GunEnemy : Enemy
{
    private const float PreferredMin = 8f;
    private const float PreferredMax = 20f;
    private const float Windup = 0.6f;
    private const float ShotSpeed = 17f;
    private const float Damage = 2f;

    public Transform muzzle;
    [Tooltip("Glowing power cell that heats up before each burst.")]
    public Renderer gunGlow;

    private float _fireTimer;
    private float _windup = -1f;
    private int _burstLeft;
    private float _burstTimer;
    private float _strafeTimer;
    private float _losTimer;
    private bool _hasLos;

    protected override void Awake()
    {
        base.Awake();
        _fireTimer = Random.Range(1f, 2f);
    }

    protected override void Think(float dt)
    {
        float dist = FlatDistanceToTarget();

        _losTimer -= dt;
        if (_losTimer <= 0f)
        {
            _losTimer = 0.2f;
            _hasLos = CanSeeTarget(muzzle.position);
        }

        // Movement: approach if we can't see or are far, back off if crowded, otherwise strafe.
        if (!_hasLos || dist > PreferredMax) MoveTo(Target.transform.position, 0.4f);
        else if (dist < PreferredMin)
        {
            Vector3 away = transform.position + (transform.position - Target.transform.position).normalized * 5f;
            MoveTo(away, 0.4f);
        }
        else
        {
            _strafeTimer -= dt;
            if (_strafeTimer <= 0f)
            {
                _strafeTimer = Random.Range(1.8f, 3f);
                Vector3 side = Vector3.Cross(Vector3.up, Target.transform.position - transform.position).normalized;
                Vector3 dest = transform.position + side * Random.Range(-5f, 5f);
                if (NavMesh.SamplePosition(dest, out var hit, 3f, NavMesh.AllAreas))
                {
                    Agent.isStopped = false;
                    Agent.SetDestination(hit.position);
                }
            }
        }

        // Face the player when we can see them, otherwise face where we're walking.
        if (_hasLos) FaceTarget(240f);
        else if (Agent.velocity.sqrMagnitude > 0.1f)
            transform.rotation = Quaternion.RotateTowards(transform.rotation,
                Quaternion.LookRotation(new Vector3(Agent.velocity.x, 0f, Agent.velocity.z)), 240f * dt);

        // Shooting: telegraphed 2-round burst.
        float interval = GameSettings.Difficulty == Difficulty.Hard ? 1.7f : 2.3f;
        if (_windup >= 0f)
        {
            _windup -= dt;
            Mats.Tint(gunGlow, Mats.EnemyShot, Mathf.Lerp(4f, 0.5f, _windup / Windup));
            if (_windup < 0f)
            {
                _burstLeft = 2;
                _burstTimer = 0f;
            }
        }
        else if (_burstLeft > 0)
        {
            _burstTimer -= dt;
            if (_burstTimer <= 0f)
            {
                Shoot();
                _burstLeft--;
                _burstTimer = 0.2f;
                if (_burstLeft == 0) Mats.Tint(gunGlow, Mats.EnemyShot, 0.5f);
            }
        }
        else
        {
            _fireTimer -= dt;
            if (_fireTimer <= 0f && _hasLos && dist < 35f)
            {
                _windup = Windup;
                _fireTimer = interval;
                Sfx.At(Sfx.Click, transform.position + Vector3.up * 1.5f, 0.8f);
            }
        }
    }

    private void Shoot()
    {
        Vector3 aim = Target.Center + Random.insideUnitSphere * 0.4f;
        Vector3 dir = (aim - muzzle.position).normalized;
        Projectile.Spawn(muzzle.position, dir * ShotSpeed, Damage, Team.Enemy, Mats.EnemyShot, 0.2f, 0, 5f);
        Fx.Burst(muzzle.position, Mats.EnemyShot, 0.5f);
        if (Animator) Animator.SetTrigger("Attack");
        Sfx.At(Sfx.Rifle, muzzle.position, 0.6f, 0.15f);
    }
}
