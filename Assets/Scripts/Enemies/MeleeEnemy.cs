using UnityEngine;

/// <summary>Small, fast alien that runs at the player and punches after a short telegraph.</summary>
public class MeleeEnemy : Enemy
{
    private const float AttackRange = 1.9f;
    private const float HitRange = 2.5f;
    private const float Windup = 0.45f;
    private const float Recovery = 0.4f;
    private const float Cooldown = 0.9f;
    private const float Damage = 2f;

    private enum State { Chase, Windup, Recover }
    private State _state;
    private float _timer;
    private float _cooldown;
    [Tooltip("Greybox fist that telegraphs the punch (unused when an animated model is assigned).")]
    public Transform fist;
    private Vector3 _fistRest;

    protected override void Awake()
    {
        base.Awake();
        if (fist) _fistRest = fist.localPosition;
    }

    protected override void Think(float dt)
    {
        _cooldown -= dt;
        float dist = FlatDistanceToTarget();
        float dy = Mathf.Abs(Target.transform.position.y - transform.position.y);

        switch (_state)
        {
            case State.Chase:
                MoveTo(Target.transform.position, 0.2f);
                if (dist < AttackRange && dy < 1.8f && _cooldown <= 0f)
                {
                    _state = State.Windup;
                    _timer = Windup;
                    Stop();
                    SetTelegraph(true);
                    if (Animator) Animator.SetTrigger("Attack");
                }
                break;

            case State.Windup:
                FaceTarget(540f);
                _timer -= dt;
                if (fist) fist.localPosition = Vector3.Lerp(_fistRest + new Vector3(0.1f, 0.3f, -0.3f), _fistRest, _timer / Windup);
                if (_timer <= 0f)
                {
                    SetTelegraph(false);
                    Strike();
                    _state = State.Recover;
                    _timer = Recovery;
                }
                break;

            case State.Recover:
                _timer -= dt;
                if (fist) fist.localPosition = Vector3.Lerp(fist.localPosition, _fistRest, 10f * dt);
                if (_timer <= 0f)
                {
                    _state = State.Chase;
                    _cooldown = Cooldown;
                }
                break;
        }
    }

    private void Strike()
    {
        if (fist) fist.localPosition = _fistRest + new Vector3(0f, 0f, 0.6f);
        Sfx.At(Sfx.Swing, transform.position + Vector3.up, 0.7f);

        Vector3 to = Target.transform.position - transform.position;
        float dy = Mathf.Abs(to.y);
        to.y = 0f;
        if (to.magnitude < HitRange && dy < 2f && Vector3.Angle(transform.forward, to) < 75f)
        {
            Target.TakeDamage(new DamageInfo(Damage, Target.Center, to.normalized, Team.Enemy));
            Target.Movement.AddImpulse(to.normalized * 5f + Vector3.up * 2f);
        }
    }

    protected override void OnHurt(DamageInfo info)
    {
        // Getting shot staggers the windup a little, rewarding accurate fire.
        if (_state == State.Windup) _timer += 0.1f;
    }
}
