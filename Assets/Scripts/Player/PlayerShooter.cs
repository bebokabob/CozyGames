using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerShooter : MonoBehaviour
{
    [Header("Shooting")]
    public GameObject bulletPrefab;
    public Transform firePoint;
    public float baseFireRate = 2.4f;
    public float baseDamage = 10f;
    public bool aimAtNearestEnemy = false;

    [Header("Extra Shooters (Squad)")]
    public GameObject[] squadMembers;
    public Transform[] extraFirePoints;

    public float CurrentDamage => baseDamage * _damageMult;
    public float CurrentFireRate => baseFireRate * _fireRateMult;
    public int ActiveExtraShooters { get; private set; }
    public bool BulletsExplode => _weaponExplodes || _buffExplosionActive;
    public Transform NearestTarget => _currentTarget;
    public bool IsActivelyFiring => _hasEnemies && (GameManager.Instance == null || GameManager.Instance.CurrentState == GameManager.GameState.Playing);

    private float _damageMult = 1f;
    private float _fireRateMult = 1f;
    private bool _buffExplosionActive;

    private string _weaponName = "АВТОМАТ";
    private int _weaponTypeIndex = 0;
    private WeaponType _weaponType = WeaponType.AssaultRifle;
    private int _weaponPierce = 1;
    private float _weaponBulletSpeed = 34f;
    private float _weaponBulletScale = 1f;
    private Color? _weaponBulletColor;
    private Color? _weaponTrailColor;
    private float _weaponExplosionRadius = 2.6f;
    private bool _weaponExplodes;

    private float _fireTimer;
    private Transform _currentTarget;
    private bool _hasEnemies;

    private HeroRigController _mainRig;
    private HeroRigController[] _squadRigs;

    private void Awake()
    {
        CacheRigs();
        ResetStats();
    }

    private void Start()
    {
        RefreshWeaponVisuals();
        NotifyStatsUI();
    }

    private void CacheRigs()
    {
        // Главный HeroRigController висит на самом корне Player
        _mainRig = GetComponent<HeroRigController>();
        if (squadMembers != null)
        {
            _squadRigs = new HeroRigController[squadMembers.Length];
            for (int i = 0; i < squadMembers.Length; i++)
            {
                if (squadMembers[i] != null)
                    _squadRigs[i] = squadMembers[i].GetComponent<HeroRigController>();
            }
        }
    }

    private void ResetStats()
    {
        _damageMult = 1f;
        _fireRateMult = 1f;
        _buffExplosionActive = false;
        ActiveExtraShooters = 0;
        _weaponName = "АВТОМАТ";
        _weaponType = WeaponType.AssaultRifle;
        _weaponTypeIndex = 0;
        _weaponPierce = 1;
        _weaponBulletSpeed = 34f;
        _weaponBulletScale = 1f;
        _weaponBulletColor = new Color(1f, 0.85f, 0.26f);
        _weaponTrailColor = new Color(1f, 0.68f, 0.16f, 0.92f);
        _weaponExplosionRadius = 2.6f;
        _weaponExplodes = false;
        RefreshSquadVisuals();
        RefreshWeaponVisuals();
    }

    public void ApplyWeapon(WeaponData wd)
    {
        if (wd == null) return;
        baseDamage = wd.damage;
        baseFireRate = wd.fireRate;
        _weaponName = wd.displayName;
        _weaponType = wd.type;
        _weaponTypeIndex = (int)wd.type;
        _weaponPierce = Mathf.Max(1, wd.pierce);
        _weaponBulletSpeed = wd.bulletSpeed;
        _weaponBulletScale = wd.bulletScale;
        _weaponBulletColor = wd.bulletColor;
        _weaponTrailColor = wd.trailColor;
        _weaponExplosionRadius = wd.explosionRadius > 0f ? wd.explosionRadius : 2.6f;
        _weaponExplodes = wd.explodes;
        RefreshWeaponVisuals();
        NotifyStatsUI();
    }

    private void NotifyStatsUI()
    {
        UIManager.Instance?.UpdateWeaponStats(CurrentDamage, CurrentFireRate, 1 + ActiveExtraShooters, _weaponName);
    }

    private void RefreshWeaponVisuals()
    {
        if (_mainRig != null)
            _mainRig.SetWeaponType(_weaponType);
        else
            UpdateWeaponChildrenOn(transform, _weaponTypeIndex);

        if (squadMembers != null)
        {
            for (int i = 0; i < squadMembers.Length; i++)
            {
                if (_squadRigs != null && i < _squadRigs.Length && _squadRigs[i] != null)
                    _squadRigs[i].SetWeaponType(_weaponType);
                else if (squadMembers[i] != null)
                    UpdateWeaponChildrenOn(squadMembers[i].transform, _weaponTypeIndex);
            }
        }
    }

    private static void UpdateWeaponChildrenOn(Transform root, int activeIdx)
    {
        for (int i = 0; i < 4; i++)
        {
            Transform t = root.Find($"WeaponModel_{i}");
            if (t != null) t.gameObject.SetActive(i == activeIdx);
        }
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        FindTarget();

        _fireTimer += Time.deltaTime;
        float fireInterval = 1f / Mathf.Max(0.1f, CurrentFireRate);

        if (_fireTimer >= fireInterval && _hasEnemies)
        {
            _fireTimer = 0f;
            Shoot();
        }
    }

    private void FindTarget()
    {
        EnemyBase[] enemies = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
        float minDist = float.MaxValue;
        _currentTarget = null;
        _hasEnemies = false;

        foreach (var enemy in enemies)
        {
            if (enemy.IsDead) continue;
            _hasEnemies = true;
            float dist = Vector3.Distance(transform.position, enemy.transform.position);
            if (dist < minDist)
            {
                minDist = dist;
                _currentTarget = enemy.transform;
            }
        }
    }

    private void Shoot()
    {
        if (_weaponType == WeaponType.LaserRifle)
            AudioManager.Instance?.PlayLaserShoot();
        else if (_weaponType == WeaponType.RocketLauncher)
            AudioManager.Instance?.PlayRocketShoot();
        else if (_weaponType == WeaponType.MachineGun)
            AudioManager.Instance?.PlayMinigunShoot();
        else
            AudioManager.Instance?.PlayShoot();

        FireFromPoint(firePoint, aimAtNearestEnemy ? _currentTarget : null, _mainRig);

        if (extraFirePoints != null)
        {
            int count = Mathf.Min(ActiveExtraShooters, extraFirePoints.Length);
            for (int i = 0; i < count; i++)
            {
                HeroRigController rig = (_squadRigs != null && i < _squadRigs.Length) ? _squadRigs[i] : null;
                FireFromPoint(extraFirePoints[i], aimAtNearestEnemy ? _currentTarget : null, rig);
            }
        }
    }

    private void FireFromPoint(Transform from, Transform target, HeroRigController rig)
    {
        if (from == null) return;
        rig?.TriggerRecoil();

        // HeroRigController уже выровнял firePoint прямо на дуло активной пушки в конце кадра
        Vector3 muzzlePos = from.position;
        Vector3 dir = Vector3.forward;
        if (target != null)
        {
            dir = target.position - muzzlePos;
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.001f) dir = Vector3.forward;
        }
        if (_weaponType == WeaponType.MachineGun)
            dir = Quaternion.Euler(0f, Random.Range(-3.5f, 3.5f), 0f) * dir;
        else if (_weaponType == WeaponType.AssaultRifle)
            dir = Quaternion.Euler(0f, Random.Range(-1.0f, 1.0f), 0f) * dir;

        dir.Normalize();

        if (_weaponType == WeaponType.LaserRifle)
        {
            FireFalloutLaserBeam(muzzlePos, dir);
            return;
        }

        if (bulletPrefab != null)
        {
            GameObject b = Instantiate(bulletPrefab, muzzlePos, Quaternion.identity);
            Bullet bullet = b.GetComponent<Bullet>();
            if (bullet != null)
            {
                bullet.Init(dir, CurrentDamage, BulletsExplode, _weaponPierce, _weaponBulletSpeed, _weaponBulletScale, _weaponBulletColor, _weaponTrailColor, _weaponType);
                if (BulletsExplode) bullet.explosionRadius = _weaponExplosionRadius;
            }
        }

        SpawnMuzzleVFX(muzzlePos, dir);
    }

    private void FireFalloutLaserBeam(Vector3 muzzlePos, Vector3 dir)
    {
        const float maxRange = 42f;
        const float beamRadius = 0.44f;

        RaycastHit[] hits = Physics.SphereCastAll(muzzlePos, beamRadius, dir, maxRange, ~0, QueryTriggerInteraction.Collide);
        System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

        HashSet<EnemyBase> hitEnemies = new HashSet<EnemyBase>();
        int pierceRemaining = _weaponPierce;
        Vector3 endPos = muzzlePos + dir * maxRange;

        for (int i = 0; i < hits.Length; i++)
        {
            var col = hits[i].collider;
            if (col == null) continue;

            EnemyBase enemy = col.GetComponentInParent<EnemyBase>();
            if (enemy != null && !enemy.IsDead && hitEnemies.Add(enemy))
            {
                Vector3 hitPos = new Vector3(enemy.transform.position.x, muzzlePos.y, enemy.transform.position.z);
                if (BulletsExplode)
                {
                    AudioManager.Instance?.PlayExplosion();
                    HitEffect.Spawn(hitPos, new Color(1f, 0.45f, 0.12f), 0.4f, _weaponExplosionRadius * 1.6f, 0.24f);
                    HitEffect.SpawnRing(new Vector3(hitPos.x, 0.16f, hitPos.z), new Color(1f, 0.35f, 0.10f), 0.6f, _weaponExplosionRadius * 2f, 0.28f);
                }

                enemy.TakeDamage(CurrentDamage);
                HitEffect.Spawn(hitPos, new Color(1f, 0.30f, 0.12f), 0.28f, 0.92f, 0.16f);
                HitEffect.SpawnRing(new Vector3(hitPos.x, hitPos.y * 0.55f, hitPos.z), new Color(1f, 0.16f, 0.08f), 0.3f, 1.5f, 0.18f);
                HitEffect.SpawnSparks(hitPos, dir, new Color(1f, 0.35f, 0.12f), 7, 9.5f);

                endPos = hitPos;
                pierceRemaining--;
                if (pierceRemaining <= 0)
                    break;
                continue;
            }

            BuffBase buff = col.GetComponentInParent<BuffBase>();
            if (buff != null && !buff.IsCollected)
            {
                buff.TakeDamage(CurrentDamage);
                Vector3 bPos = new Vector3(buff.transform.position.x, muzzlePos.y, buff.transform.position.z);
                HitEffect.Spawn(bPos, new Color(1f, 0.5f, 0.25f), 0.25f, 0.72f, 0.14f);
                HitEffect.SpawnSparks(bPos, dir, new Color(1f, 0.45f, 0.15f), 5, 7.5f);
                endPos = bPos;
                break;
            }
        }

        if (hitEnemies.Count == 0 || pierceRemaining > 0)
            endPos = muzzlePos + dir * maxRange;

        LaserBeamVFX.Spawn(muzzlePos, endPos, new Color(1f, 0.95f, 0.85f), new Color(1f, 0.14f, 0.06f), 0.22f, 0.36f);
        HitEffect.SpawnMuzzleStar(muzzlePos, Quaternion.LookRotation(dir, Vector3.up), new Color(1f, 0.22f, 0.10f), 0.46f, 0.09f);
        CameraShake.Instance?.Shake(0.03f);
    }

    private void SpawnMuzzleVFX(Vector3 pos, Vector3 dir)
    {
        Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);
        switch (_weaponType)
        {
            case WeaponType.MachineGun:
                HitEffect.SpawnMuzzleStar(pos, rot, new Color(1f, 0.80f, 0.22f), 0.34f, 0.055f);
                HitEffect.SpawnShellCasing(pos - Vector3.forward * 0.42f + Vector3.right * 0.08f, Vector3.right);
                break;
            case WeaponType.RocketLauncher:
                HitEffect.SpawnMuzzleStar(pos, rot, new Color(1f, 0.55f, 0.12f), 0.55f, 0.12f);
                HitEffect.Spawn(pos - Vector3.forward * 0.95f, new Color(1f, 0.40f, 0.10f), 0.26f, 0.85f, 0.18f);
                CameraShake.Instance?.Shake(0.08f);
                break;
            default:
                HitEffect.SpawnMuzzleStar(pos, rot, new Color(1f, 0.85f, 0.28f), 0.30f, 0.065f);
                HitEffect.SpawnShellCasing(pos - Vector3.forward * 0.38f + Vector3.right * 0.08f, Vector3.right);
                break;
        }
    }

    private void RefreshSquadVisuals()
    {
        if (squadMembers == null) return;
        for (int i = 0; i < squadMembers.Length; i++)
        {
            if (squadMembers[i] != null)
                squadMembers[i].SetActive(i < ActiveExtraShooters);
        }
    }

    public Coroutine ApplyDamageBoost(float multiplier, float duration)
        => StartCoroutine(DamageBoostRoutine(multiplier, duration));

    private IEnumerator DamageBoostRoutine(float multiplier, float duration)
    {
        _damageMult *= multiplier;
        NotifyStatsUI();
        yield return new WaitForSeconds(duration);
        _damageMult = Mathf.Max(1f, _damageMult / multiplier);
        NotifyStatsUI();
    }

    public Coroutine ApplyFireRateBoost(float multiplier, float duration)
        => StartCoroutine(FireRateBoostRoutine(multiplier, duration));

    private IEnumerator FireRateBoostRoutine(float multiplier, float duration)
    {
        _fireRateMult *= multiplier;
        NotifyStatsUI();
        yield return new WaitForSeconds(duration);
        _fireRateMult = Mathf.Max(1f, _fireRateMult / multiplier);
        NotifyStatsUI();
    }

    public Coroutine ApplyExtraShooter(float duration)
        => StartCoroutine(ExtraShooterRoutine(duration));

    private IEnumerator ExtraShooterRoutine(float duration)
    {
        int maxMembers = squadMembers != null ? squadMembers.Length : 4;
        if (ActiveExtraShooters < maxMembers)
        {
            ActiveExtraShooters++;
            RefreshSquadVisuals();
            RefreshWeaponVisuals();
            NotifyStatsUI();
            yield return new WaitForSeconds(duration);
            ActiveExtraShooters = Mathf.Max(0, ActiveExtraShooters - 1);
            RefreshSquadVisuals();
            NotifyStatsUI();
        }
        else
        {
            yield return new WaitForSeconds(duration);
        }
    }

    public Coroutine ApplyExplosionBullets(float duration)
        => StartCoroutine(ExplosionBulletsRoutine(duration));

    private IEnumerator ExplosionBulletsRoutine(float duration)
    {
        _buffExplosionActive = true;
        yield return new WaitForSeconds(duration);
        _buffExplosionActive = false;
    }
}
