using System.Collections.Generic;
using UnityEngine;

public class Bullet : MonoBehaviour
{
    [Header("Settings")]
    public float speed = 32f;
    public float lifetime = 2.4f;
    public float hitRadius = 0.28f;

    [Header("Explosion")]
    public GameObject explosionEffectPrefab;
    public float explosionRadius = 2.6f;

    private float _damage;
    private bool _explodes;
    private bool _consumed;
    private int _pierceLeft = 1;
    private WeaponType _weaponType = WeaponType.AssaultRifle;
    private Color _vfxColor = new Color(1f, 0.82f, 0.25f);
    private Transform _rocketFlame;
    private float _smokeTimer;
    private readonly HashSet<EnemyBase> _hitEnemies = new HashSet<EnemyBase>();
    private static MaterialPropertyBlock _mpb;

    public void Init(
        Vector3 direction, float damage, bool explodes, int pierce = 0,
        float bulletSpeed = 0f, float scale = 1f,
        Color? bulletColor = null, Color? trailColor = null,
        WeaponType weaponType = WeaponType.AssaultRifle)
    {
        _damage = damage;
        _explodes = explodes;
        _weaponType = weaponType;
        _pierceLeft = Mathf.Max(1, pierce > 0 ? pierce : 1);
        _hitEnemies.Clear();

        if (bulletSpeed > 0f) speed = bulletSpeed;
        if (bulletColor.HasValue) _vfxColor = bulletColor.Value;

        var trail = GetComponent<TrailRenderer>();
        if (_weaponType == WeaponType.MachineGun)
        {
            transform.localScale = new Vector3(0.09f, 0.09f, 1.35f);
            hitRadius = 0.24f;
            if (trail != null) { trail.startWidth = 0.11f; trail.endWidth = 0.01f; trail.time = 0.08f; }
        }
        else if (_weaponType == WeaponType.RocketLauncher)
        {
            transform.localScale = new Vector3(0.24f, 0.24f, 0.72f);
            hitRadius = 0.44f;
            if (trail != null) { trail.startWidth = 0.34f; trail.endWidth = 0.06f; trail.time = 0.32f; }
            BuildRocketMeshVisual();
        }
        else
        {
            // Чёткая остроносая трассирующая пуля Автомата
            transform.localScale = new Vector3(0.11f, 0.11f, 0.75f) * scale;
            hitRadius = 0.26f;
            if (trail != null) { trail.startWidth = 0.15f; trail.endWidth = 0.02f; trail.time = 0.11f; }
        }

        if (bulletColor.HasValue)
            ApplyRendererColor(GetComponent<MeshRenderer>(), bulletColor.Value, 1.9f);

        if (trail != null && trailColor.HasValue)
        {
            trail.startColor = trailColor.Value;
            trail.endColor = new Color(trailColor.Value.r, trailColor.Value.g, trailColor.Value.b, 0f);
        }

        Destroy(gameObject, lifetime);

        if (direction.sqrMagnitude > 0.001f)
            transform.rotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
    }

    private void BuildRocketMeshVisual()
    {
        var vfxMat = Resources.Load<Material>("Mat_VFX");
        var laserMat = Resources.Load<Material>("Mat_LaserBeam") ?? vfxMat;

        ApplyRendererColor(GetComponent<MeshRenderer>(), new Color(0.28f, 0.34f, 0.30f), 0.15f);

        // Красная боеголовка спереди
        var nose = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        nose.name = "RocketWarhead";
        nose.transform.SetParent(transform, false);
        nose.transform.localPosition = new Vector3(0f, 0f, 0.48f);
        nose.transform.localScale = new Vector3(0.96f, 0.96f, 1.1f);
        Destroy(nose.GetComponent<Collider>());
        var noseMr = nose.GetComponent<MeshRenderer>();
        if (noseMr != null && vfxMat != null) noseMr.sharedMaterial = vfxMat;
        ApplyRendererColor(noseMr, new Color(0.95f, 0.18f, 0.10f), 0.7f);

        // Стабилизаторы сзади
        for (int i = 0; i < 2; i++)
        {
            var fin = GameObject.CreatePrimitive(PrimitiveType.Cube);
            fin.name = $"RocketFin_{i}";
            fin.transform.SetParent(transform, false);
            fin.transform.localPosition = new Vector3(0f, 0f, -0.36f);
            fin.transform.localRotation = Quaternion.Euler(0f, 0f, i * 90f);
            fin.transform.localScale = new Vector3(1.8f, 0.16f, 0.55f);
            Destroy(fin.GetComponent<Collider>());
            var fMr = fin.GetComponent<MeshRenderer>();
            if (fMr != null && vfxMat != null) fMr.sharedMaterial = vfxMat;
            ApplyRendererColor(fMr, new Color(0.92f, 0.68f, 0.12f), 0.25f);
        }

        // Реактивное пламя сопла
        var flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flame.name = "RocketFlame";
        flame.transform.SetParent(transform, false);
        flame.transform.localPosition = new Vector3(0f, 0f, -0.78f);
        flame.transform.localScale = new Vector3(0.85f, 0.85f, 1.45f);
        Destroy(flame.GetComponent<Collider>());
        var flMr = flame.GetComponent<MeshRenderer>();
        if (flMr != null && laserMat != null) flMr.sharedMaterial = laserMat;
        ApplyRendererColor(flMr, new Color(1f, 0.55f, 0.08f), 2.8f);
        _rocketFlame = flame.transform;
    }

    private static void ApplyRendererColor(MeshRenderer mr, Color col, float emissionMult)
    {
        if (mr == null) return;
        if (_mpb == null) _mpb = new MaterialPropertyBlock();
        mr.GetPropertyBlock(_mpb);
        _mpb.SetColor("_BaseColor", col);
        _mpb.SetColor("_Color", col);
        _mpb.SetColor("_EmissionColor", col * emissionMult);
        mr.SetPropertyBlock(_mpb);
    }

    private void Update()
    {
        if (_consumed) return;

        if (_weaponType == WeaponType.RocketLauncher)
        {
            if (_rocketFlame != null)
            {
                float pulse = 0.85f + Mathf.Sin(Time.time * 55f) * 0.22f;
                _rocketFlame.localScale = new Vector3(0.85f * pulse, 0.85f * pulse, 1.45f * pulse);
            }
            _smokeTimer += Time.deltaTime;
            if (_smokeTimer >= 0.035f)
            {
                _smokeTimer = 0f;
                HitEffect.Spawn(transform.position - transform.forward * 0.55f, new Color(1f, 0.58f, 0.18f), 0.18f, 0.42f, 0.16f);
            }
        }

        float step = speed * Time.deltaTime;
        if (_pierceLeft > 1)
        {
            RaycastHit[] hits = Physics.SphereCastAll(transform.position, hitRadius, transform.forward, step, ~0, QueryTriggerInteraction.Collide);
            System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
            for (int i = 0; i < hits.Length && !_consumed; i++)
                TryHit(hits[i].collider);
        }
        else if (Physics.SphereCast(transform.position, hitRadius, transform.forward, out RaycastHit hit, step, ~0, QueryTriggerInteraction.Collide))
        {
            if (TryHit(hit.collider))
                return;
        }

        if (!_consumed)
            transform.Translate(Vector3.forward * step, Space.Self);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (_consumed) return;
        TryHit(other);
    }

    private bool TryHit(Collider other)
    {
        if (_consumed || other == null) return false;

        EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
        if (enemy != null && !enemy.IsDead)
        {
            if (!_hitEnemies.Add(enemy))
                return false;

            if (_explodes)
            {
                _consumed = true;
                Explode();
                Destroy(gameObject);
                return true;
            }

            enemy.TakeDamage(_damage);
            SpawnImpactVFX(enemy.transform.position + Vector3.up * 0.9f);

            _pierceLeft--;
            if (_pierceLeft <= 0)
            {
                _consumed = true;
                Destroy(gameObject);
                return true;
            }
            return false;
        }

        BuffBase buff = other.GetComponentInParent<BuffBase>();
        if (buff != null && !buff.IsCollected)
        {
            _consumed = true;
            buff.TakeDamage(_damage);
            HitEffect.Spawn(transform.position, new Color(0.4f, 1f, 0.5f), 0.24f, 0.65f, 0.14f);
            HitEffect.SpawnSparks(transform.position, transform.forward, new Color(0.4f, 1f, 0.6f), 5, 6.5f);
            Destroy(gameObject);
            return true;
        }

        return false;
    }

    private void SpawnImpactVFX(Vector3 hitCenter)
    {
        Vector3 fxPos = new Vector3(transform.position.x, hitCenter.y, transform.position.z);
        if (_weaponType == WeaponType.MachineGun)
        {
            HitEffect.Spawn(fxPos, new Color(1f, 0.85f, 0.25f), 0.14f, 0.40f, 0.08f);
            HitEffect.SpawnSparks(fxPos, transform.forward, new Color(1f, 0.78f, 0.20f), 4, 7.5f);
        }
        else
        {
            HitEffect.Spawn(fxPos, _vfxColor, 0.20f, 0.58f, 0.11f);
            HitEffect.SpawnSparks(fxPos, transform.forward, _vfxColor, 6, 8.0f);
        }
    }

    private void Explode()
    {
        AudioManager.Instance?.PlayExplosion();
        CameraShake.Instance?.Shake(0.28f);

        if (explosionEffectPrefab != null)
        {
            Instantiate(explosionEffectPrefab, transform.position, Quaternion.identity);
        }
        else
        {
            HitEffect.Spawn(transform.position, new Color(1f, 0.95f, 0.70f), 0.45f, explosionRadius * 1.15f, 0.18f);
            HitEffect.Spawn(transform.position, new Color(1f, 0.42f, 0.08f), 0.75f, explosionRadius * 2.05f, 0.30f);
            HitEffect.SpawnRing(new Vector3(transform.position.x, 0.16f, transform.position.z), new Color(1f, 0.58f, 0.14f), 0.8f, explosionRadius * 2.35f, 0.34f);
            HitEffect.SpawnSparks(transform.position, Vector3.forward, new Color(1f, 0.65f, 0.15f), 14, 11f);
        }

        Collider[] hits = Physics.OverlapSphere(transform.position, explosionRadius, ~0, QueryTriggerInteraction.Collide);
        HashSet<EnemyBase> damaged = new HashSet<EnemyBase>();
        foreach (var hit in hits)
        {
            EnemyBase e = hit.GetComponentInParent<EnemyBase>();
            if (e != null && !e.IsDead && damaged.Add(e))
                e.TakeDamage(_damage);
        }
    }
}
