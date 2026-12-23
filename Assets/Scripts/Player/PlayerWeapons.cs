using UnityEngine;

[System.Serializable]
public class WeaponDef
{
    public string name;
    public bool automatic;
    public float fireInterval;
    public float damage;
    public int maxAmmo;
    public bool hitscan;
    public float projectileSpeed;
    public int bounces;
    public float spread;
    public float zoomFov;
    public float recoil;
    public float regenDelay;
    public float regenPerSecond;
    public Color color;

    public static WeaponDef Rifle() => new()
    {
        name = "PLASMA RIFLE", automatic = true, fireInterval = 0.11f, damage = 1f, maxAmmo = 40,
        projectileSpeed = 55f, bounces = 2, spread = 0.8f, recoil = 0.35f,
        regenDelay = 1.2f, regenPerSecond = 12f, color = Mats.PlayerShot
    };

    public static WeaponDef Sniper() => new()
    {
        name = "RAIL SNIPER", automatic = false, fireInterval = 0.85f, damage = 6f, maxAmmo = 6,
        hitscan = true, spread = 0f, zoomFov = 30f, recoil = 3f,
        regenDelay = 1.5f, regenPerSecond = 1.5f, color = new Color(1f, 0.6f, 0.15f)
    };
}

/// <summary>
/// Two weapons (auto plasma rifle with bouncing orbs + hitscan rail sniper). No manual reload:
/// ammo trickles back when you stop firing (faster at high momentum), and throwing the gun into
/// an enemy refills everything instantly.
/// </summary>
public class PlayerWeapons : MonoBehaviour
{
    public bool InputEnabled = true;

    [Tooltip("Weapon stats; the order matches the view models below.")]
    public WeaponDef[] weapons = { WeaponDef.Rifle(), WeaponDef.Sniper() };

    [Header("Parts")]
    public Player player;
    [Tooltip("Parent of the view models, under the camera.")]
    public Transform viewRoot;
    public GameObject[] models;
    public Transform[] muzzles;
    public GameObject[] flashes;
    [Tooltip("Flashes on each shot so muzzle flashes light up the room.")]
    public Light muzzleLight;

    public WeaponDef[] Defs => weapons;
    public float[] Ammo { get; private set; }
    public int Current { get; private set; }
    public WeaponDef CurrentDef => weapons[Current];
    public bool InfiniteAmmo => _infiniteTime > 0f;
    public float InfiniteAmmoTime => _infiniteTime;
    public bool IsThrown => _thrown != null;
    public bool Zoomed { get; private set; }
    /// <summary>The gun is fully raised: the HUD shows the scope and the view model is hidden.</summary>
    public bool Scoped => Zoomed && _zoomTime > 0.11f;
    private float _zoomTime;

    private float _cooldown;
    private float _lastFire = -10f;
    private float _infiniteTime;
    private float _switchAnim;
    private float _kick;
    private float _flashTimer;
    private ThrownGun _thrown;
    private bool _viewVisible = true;
    private Vector2 _sway;

    private void Awake()
    {
        Ammo = new float[weapons.Length];
        for (int i = 0; i < weapons.Length; i++) Ammo[i] = weapons[i].maxAmmo;
        foreach (var f in flashes) if (f) f.SetActive(false);
        Current = -1;
        Select(0, true);
    }

    public void SetViewModelVisible(bool visible)
    {
        _viewVisible = visible;
        if (viewRoot != null) viewRoot.gameObject.SetActive(visible);
    }

    private void Select(int index, bool instant = false)
    {
        if (index == Current && !instant) return;
        CancelZoom();
        Current = index;
        for (int i = 0; i < models.Length; i++) models[i].SetActive(i == index && _thrown == null);
        _switchAnim = instant ? 0f : 1f;
        _cooldown = Mathf.Max(_cooldown, instant ? 0f : 0.25f);
        if (!instant) Sfx.UI(Sfx.Click, 0.5f);
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;

        _cooldown -= dt;
        if (_infiniteTime > 0f) _infiniteTime -= dt;
        Regenerate(dt);

        if (InputEnabled && _thrown == null)
        {
            if (GameInput.SwitchWeapon.WasPressedThisFrame()) Select((Current + 1) % Defs.Length);
            if (GameInput.Weapon1.WasPressedThisFrame()) Select(0);
            if (GameInput.Weapon2.WasPressedThisFrame()) Select(1);
            float scroll = GameInput.Scroll.ReadValue<float>();
            if (Mathf.Abs(scroll) > 0.1f) Select((Current + (scroll > 0 ? 1 : Defs.Length - 1)) % Defs.Length);

            // ADS / scope: not available while wall running or sliding.
            bool canZoom = CurrentDef.zoomFov > 0f && !player.Movement.WallRunning && !player.Movement.Sliding;
            Zoomed = canZoom && GameInput.Zoom.IsPressed();
            player.Look.ZoomFov = Zoomed ? CurrentDef.zoomFov : 0f;

            bool wantFire = CurrentDef.automatic ? GameInput.Fire.IsPressed() : GameInput.Fire.WasPressedThisFrame();
            if (wantFire && _cooldown <= 0f) Fire();

            if (GameInput.Throw.WasPressedThisFrame()) Throw();
        }
        else if (!InputEnabled) CancelZoom();

        AnimateViewModel(dt);
    }

    private void Regenerate(float dt)
    {
        float momentumBoost = 1f + player.Movement.Momentum01 * 2f;
        for (int i = 0; i < Defs.Length; i++)
        {
            var d = Defs[i];
            bool delayed = i == Current && Time.time - _lastFire < d.regenDelay;
            if (!delayed && Ammo[i] < d.maxAmmo)
                Ammo[i] = Mathf.Min(d.maxAmmo, Ammo[i] + d.regenPerSecond * momentumBoost * dt);
        }
    }

    private void Fire()
    {
        var d = CurrentDef;
        if (!InfiniteAmmo && Ammo[Current] < 1f)
        {
            if (GameInput.Fire.WasPressedThisFrame()) Sfx.UI(Sfx.Empty, 0.6f);
            _cooldown = 0.2f;
            return;
        }

        if (!InfiniteAmmo) Ammo[Current] -= 1f;
        _cooldown = d.fireInterval;
        _lastFire = Time.time;
        _kick = 1f;
        _flashTimer = 0.05f;
        player.Look.AddRecoil(Zoomed ? d.recoil * 0.4f : d.recoil);

        Transform cam = player.Camera.transform;
        Vector3 dir = cam.forward;
        if (d.spread > 0f && !Zoomed)
            dir = Quaternion.Euler(Random.Range(-d.spread, d.spread), Random.Range(-d.spread, d.spread), 0f) * dir;

        // Aim point from the camera so shots land on the crosshair.
        Vector3 aimPoint = cam.position + dir * 200f;
        bool hitSomething = Physics.Raycast(cam.position, dir, out var hit, 200f, Layers.ShootMask,
            QueryTriggerInteraction.Ignore);
        if (hitSomething) aimPoint = hit.point;

        Vector3 muzzle = muzzles[Current].position;
        // If the muzzle is poking through a wall, fire from the camera instead.
        if (Physics.Linecast(cam.position, muzzle, Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
            muzzle = cam.position;

        if (muzzleLight)
        {
            muzzleLight.color = d.color;
            muzzleLight.intensity = d.hitscan ? 14f : 6f;
        }

        if (d.hitscan)
        {
            player.Look.AddShake(0.35f);
            Sfx.UI(Sfx.Sniper, 0.9f);
            Fx.Tracer(muzzle, aimPoint, d.color, 0.06f, 0.15f);
            if (hitSomething)
            {
                Fx.Burst(hit.point, d.color, 0.4f);
                var target = Combat.Find(hit.collider);
                if (target != null && target.IsAlive && target.Team != Team.Player)
                {
                    target.TakeDamage(new DamageInfo(d.damage, hit.point, dir, Team.Player));
                    if (target.Team == Team.Enemy) HUD.HitMarker();
                }
            }
        }
        else
        {
            Sfx.UI(Sfx.Rifle, 0.45f, 0.1f);
            Vector3 shotDir = (aimPoint - muzzle).normalized;
            Projectile.Spawn(muzzle, shotDir * d.projectileSpeed, d.damage, Team.Player, d.color, 0.09f, d.bounces, 3f);
        }
    }

    private void Throw()
    {
        if (_thrown != null) return;
        CancelZoom();
        var model = models[Current];
        var copy = Instantiate(model, model.transform.position, model.transform.rotation);
        copy.transform.localScale = Vector3.one * 1.6f;
        var hands = copy.transform.Find("Hands"); // only the gun leaves
        if (hands) hands.gameObject.SetActive(false);
        model.SetActive(false);
        _thrown = copy.AddComponent<ThrownGun>();
        Transform cam = player.Camera.transform;
        _thrown.Launch(this, cam.forward * 32f + Vector3.up * 1.5f, viewRoot);
        Sfx.UI(Sfx.Throw, 0.7f);
    }

    /// <summary>Called by the thrown gun once it is back in hand.</summary>
    public void OnGunReturned(bool hitEnemy)
    {
        _thrown = null;
        models[Current].SetActive(true);
        _switchAnim = 0.6f;
        if (hitEnemy)
        {
            RefillAll();
            HUD.Toast("AMMO RESTORED", 1f);
        }
        Sfx.UI(Sfx.Catch, 0.6f);
    }

    public void RefillAll()
    {
        for (int i = 0; i < Defs.Length; i++) Ammo[i] = Defs[i].maxAmmo;
    }

    public void GiveInfiniteAmmo(float seconds)
    {
        _infiniteTime = Mathf.Max(_infiniteTime, seconds);
        RefillAll();
    }

    public void CancelZoom()
    {
        Zoomed = false;
        if (player != null && player.Look != null) player.Look.ZoomFov = 0f;
    }

    private void AnimateViewModel(float dt)
    {
        if (viewRoot == null) return;
        _switchAnim = Mathf.MoveTowards(_switchAnim, 0f, 4f * dt);
        _kick = Mathf.MoveTowards(_kick, 0f, 10f * dt);
        _flashTimer -= dt;
        for (int i = 0; i < flashes.Length; i++)
        {
            bool on = i == Current && _flashTimer > 0f;
            flashes[i].SetActive(on);
            // Random roll so consecutive flashes don't look identical.
            if (on) flashes[i].transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        }
        if (muzzleLight)
        {
            muzzleLight.intensity = Mathf.MoveTowards(muzzleLight.intensity, 0f, 120f * dt);
            muzzleLight.enabled = muzzleLight.intensity > 0.05f;
        }

        var m = player.Movement;
        float bob = m.Grounded && !m.Sliding ? Mathf.Sin(Time.time * 12f) * 0.012f * Mathf.Clamp01(m.HorizontalSpeed / 8f) : 0f;
        Vector3 basePos = Zoomed ? new Vector3(0f, -0.12f, 0.35f) : new Vector3(0.26f, -0.24f, 0.45f);
        Vector3 target = basePos + new Vector3(0f, bob - _switchAnim * 0.3f, -_kick * 0.06f);
        // Sway: the gun lags behind mouse movement and dips when you land.
        Vector2 look = player.Look.LookDelta;
        _sway = Vector2.Lerp(_sway, Vector2.ClampMagnitude(look * (Zoomed ? 0.1f : 0.6f), 4f), 10f * dt);
        target += new Vector3(-_sway.x * 0.006f, -_sway.y * 0.006f, 0f);
        if (m.Sliding) target += new Vector3(-0.04f, -0.03f, 0f);
        viewRoot.localPosition = Vector3.Lerp(viewRoot.localPosition, target, 20f * dt);
        viewRoot.localRotation = Quaternion.Euler(-_kick * 4f + _sway.y * 1.5f, -_sway.x * 1.5f,
            m.CameraRoll * -0.5f + _sway.x * 2f + (m.Sliding ? 8f : 0f));
        _zoomTime = Zoomed ? _zoomTime + dt : 0f;
        viewRoot.localScale = Scoped ? Vector3.zero : Vector3.one; // looking through the scope, not at it
        if (_viewVisible && viewRoot.gameObject.activeSelf == false) viewRoot.gameObject.SetActive(true);
    }
}
