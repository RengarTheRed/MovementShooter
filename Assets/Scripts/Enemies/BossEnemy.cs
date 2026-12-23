using UnityEngine;

/// <summary>
/// Alien leader: huge, slow, massive health pool. Fires a charged railgun with a long, visible
/// tracking laser (keep moving to dodge), and stomps if you get too close. Shielded (takes heavily
/// reduced damage) while any of its minions are alive.
/// </summary>
public class BossEnemy : Enemy
{
    private const float ChargeTime = 1.8f;
    private const float RailDamage = 5f;
    private const float AimTrackSpeed = 9f; // m/s the laser can follow you at; sprinting outruns it
    private const float StompRange = 5f;

    private enum State { Advance, Charge, Stomp }
    private State _state;
    private float _timer;
    public Transform muzzle;
    [Tooltip("Charge-up aiming laser.")]
    public LineRenderer laser;
    [Tooltip("Orbs that circle the boss while it is shielded.")]
    public Transform[] shieldOrbs;
    [Tooltip("Optional: bubble shown while it is shielded.")]
    public GameObject shieldBubble;

    private Vector3 _aimPoint;
    private bool _shielded;

    public bool Shielded => _shielded;

    protected override void Awake()
    {
        base.Awake();
        laser.enabled = false;
        _state = State.Advance;
        _timer = 2.5f;
    }

    public void SetShielded(bool shielded)
    {
        _shielded = shielded;
        DamageTakenMultiplier = shielded ? 0.2f : 1f;
        foreach (var orb in shieldOrbs) if (orb) orb.gameObject.SetActive(shielded);
        if (shieldBubble) shieldBubble.SetActive(shielded);
    }

    protected override void Update()
    {
        base.Update();
        if (!IsAlive) return;
        // Orbiting shield emitters.
        for (int i = 0; i < shieldOrbs.Length; i++)
        {
            float a = Time.time * 1.5f + i * Mathf.PI * 2f / shieldOrbs.Length;
            shieldOrbs[i].position = transform.position + new Vector3(Mathf.Cos(a) * 2.4f, 2.5f + Mathf.Sin(a * 2f) * 0.8f, Mathf.Sin(a) * 2.4f);
        }
    }

    protected override void Think(float dt)
    {
        float dist = FlatDistanceToTarget();

        switch (_state)
        {
            case State.Advance:
                MoveTo(Target.transform.position, 0.5f);
                FaceTarget(50f);
                _timer -= dt;
                if (dist < StompRange)
                {
                    _state = State.Stomp;
                    _timer = 0.9f;
                    Stop();
                    if (Animator) Animator.SetTrigger("Stomp");
                    Sfx.At(Sfx.Charge, transform.position, 0.6f);
                }
                else if (_timer <= 0f && CanSeeTarget(muzzle.position))
                {
                    _state = State.Charge;
                    _timer = ChargeTime;
                    _aimPoint = Target.Center;
                    laser.enabled = true;
                    Stop();
                    if (Animator) Animator.SetBool("Charging", true);
                    Sfx.At(Sfx.Charge, muzzle.position, 1f, 0f);
                }
                break;

            case State.Charge:
                _timer -= dt;
                FaceTarget(35f);
                _aimPoint = Vector3.MoveTowards(_aimPoint, Target.Center, AimTrackSpeed * dt);
                Vector3 dir = (_aimPoint - muzzle.position).normalized;
                Vector3 end = muzzle.position + dir * 150f;
                if (Physics.Raycast(muzzle.position, dir, out var hit, 150f, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
                    end = hit.point;
                laser.SetPosition(0, muzzle.position);
                laser.SetPosition(1, end);
                laser.widthMultiplier = Mathf.Lerp(0.15f, 0.03f, _timer / ChargeTime);
                if (_timer <= 0f) FireRail(dir);
                break;

            case State.Stomp:
                _timer -= dt;
                Body.localPosition = Vector3.up * Mathf.Sin(Mathf.Clamp01(1f - _timer / 0.9f) * Mathf.PI) * 0.8f;
                if (_timer <= 0f)
                {
                    Body.localPosition = Vector3.zero;
                    Fx.Explosion(transform.position + Vector3.up * 0.5f, StompRange);
                    Sfx.At(Sfx.Explosion, transform.position, 1f);
                    Combat.Explode(transform.position + Vector3.up, StompRange, 3f, Team.Enemy, 1f);
                    Target.Look.AddShake(1.5f);
                    _state = State.Advance;
                    _timer = 2f;
                }
                break;
        }
    }

    private void FireRail(Vector3 dir)
    {
        laser.enabled = false;
        if (Animator)
        {
            Animator.SetBool("Charging", false);
            Animator.SetTrigger("Attack");
        }
        Vector3 start = muzzle.position;
        Vector3 end = start + dir * 150f;
        if (Physics.Raycast(start, dir, out var hit, 150f, Layers.ShootMask, QueryTriggerInteraction.Ignore))
        {
            end = hit.point;
            var target = Combat.Find(hit.collider);
            if (target != null && target.Team == Team.Player)
            {
                target.TakeDamage(new DamageInfo(RailDamage, hit.point, dir, Team.Enemy));
                Target.Movement.AddImpulse(dir * 10f + Vector3.up * 3f);
            }
        }
        Fx.Tracer(start, end, Mats.Hazard, 0.5f, 0.3f);
        Fx.Burst(end, Mats.Hazard, 1.5f);
        Sfx.At(Sfx.Rail, start, 1f, 0f);
        if (Target != null) Target.Look.AddShake(0.8f);
        _state = State.Advance;
        _timer = GameSettings.Difficulty == Difficulty.Hard ? 2.2f : 3f;
    }

    protected override void Die()
    {
        laser.enabled = false;
        foreach (var orb in shieldOrbs) if (orb) orb.gameObject.SetActive(false);
        if (shieldBubble) shieldBubble.SetActive(false);
        Fx.Explosion(transform.position + Vector3.up * 2.5f, 8f);
        Sfx.At(Sfx.Explosion, transform.position, 1f);
        Debris.Spawn(transform.position + Vector3.up * 3f, Mats.Hazard, 14, 12f, 0.5f, 3f);
        base.Die();
        if (GameManager.Instance != null) GameManager.Instance.SlowMotion(0.25f, 1.4f);
        if (Target != null) Target.Look.AddShake(2f);
    }
}
