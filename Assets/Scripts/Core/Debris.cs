using UnityEngine;

/// <summary>
/// Cheap physics-free chunk (enemy gibs, explosion debris): flies, bounces off level geometry with a
/// raycast, tumbles, then shrinks away. No Rigidbody, so it never pushes the player around.
/// </summary>
public class Debris : MonoBehaviour
{
    private Vector3 _velocity, _spin, _scale;
    private float _life, _age;
    private Renderer _renderer;

    public static void Spawn(Vector3 position, Color color, int count, float speed, float size, float glow = 0f)
    {
        var assets = GameAssets.Instance;
        if (assets == null || assets.debris == null) return;
        for (int i = 0; i < count; i++)
        {
            var r = Instantiate(assets.debris, position + Random.insideUnitSphere * 0.3f, Random.rotation);
            var d = r.GetComponent<Debris>();
            if (d == null) d = r.gameObject.AddComponent<Debris>();
            float s = size * Random.Range(0.6f, 1.3f);
            r.transform.localScale = new Vector3(s, s * Random.Range(0.5f, 1f), s * Random.Range(0.6f, 1.2f));
            Mats.Tint(r, color, glow);
            Vector3 dir = Random.insideUnitSphere;
            dir.y = Mathf.Abs(dir.y) + 0.4f;
            d.Init(r, dir.normalized * speed * Random.Range(0.5f, 1.2f), Random.Range(1.2f, 2f));
        }
    }

    private void Init(Renderer r, Vector3 velocity, float life)
    {
        _renderer = r;
        _velocity = velocity;
        _spin = Random.insideUnitSphere * 720f;
        _life = life;
        _scale = transform.localScale;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        _age += dt;
        _velocity += Vector3.down * 20f * dt;
        Vector3 step = _velocity * dt;
        if (Physics.Raycast(transform.position, step.normalized, out var hit, step.magnitude + 0.05f,
                Layers.EnvironmentMask, QueryTriggerInteraction.Ignore))
        {
            transform.position = hit.point + hit.normal * 0.05f;
            _velocity = Vector3.Reflect(_velocity, hit.normal) * 0.35f;
            _spin *= 0.5f;
        }
        else transform.position += step;
        transform.Rotate(_spin * dt, Space.World);

        float k = Mathf.Clamp01((_age - (_life - 0.4f)) / 0.4f);
        transform.localScale = _scale * (1f - k);
        if (_age >= _life) Destroy(gameObject);
    }
}
