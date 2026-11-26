using System.Collections;
using UnityEngine;

public class BossEnemy : EnemyBase
{
    [Header("Boss Settings")]
    public float chargeCooldown = 5f;
    public float chargeSpeed = 6.5f;
    public float chargeDuration = 0.5f;

    private bool _isCharging;

    protected override void Awake()
    {
        maxHealth = 280f;
        moveSpeed = 0.7f;
        scoreValue = 250;
        coinValue = 50;
        damageOnContact = 3;
        buffDropChance = 1f;
        popupHeight = 3.3f;
        alwaysShowHPBar = true;
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        UIManager.Instance?.ShowBossBar(this);
        StartCoroutine(ChargeRoutine());
    }

    protected override void OnHealthChanged()
    {
        UIManager.Instance?.UpdateBossBar(NormalizedHealth);
    }

    protected override void MoveTowardsPlayer()
    {
        if (_isCharging) return;

        if (Player != null)
        {
            Vector3 dir = Player.position - transform.position;
            dir.y = 0f;
            dir.z = -1f;
            transform.Translate(dir.normalized * moveSpeed * Time.deltaTime, Space.World);
        }
        else
        {
            transform.Translate(Vector3.back * moveSpeed * Time.deltaTime, Space.World);
        }

        if (transform.position.z < reachPlayerZ)
            base.MoveTowardsPlayer();
    }

    private IEnumerator ChargeRoutine()
    {
        while (!IsDead)
        {
            yield return new WaitForSeconds(chargeCooldown);
            if (IsDead || Player == null) yield break;
            yield return StartCoroutine(PerformCharge());
        }
    }

    private IEnumerator PerformCharge()
    {
        _isCharging = true;
        Vector3 dir = Player.position - transform.position;
        dir.y = 0f;
        dir.Normalize();

        float elapsed = 0f;
        while (elapsed < chargeDuration && !IsDead)
        {
            transform.Translate(dir * chargeSpeed * Time.deltaTime, Space.World);
            elapsed += Time.deltaTime;
            yield return null;
        }

        _isCharging = false;
    }

    protected override void OnReachedPlayer()
    {
        UIManager.Instance?.HideBossBar();
    }

    protected override void OnDie()
    {
        UIManager.Instance?.HideBossBar();
        CameraShake.Instance?.Shake(0.6f);
        HitEffect.Spawn(transform.position + Vector3.up, new Color(1f, 0.35f, 0.1f), 0.8f, 3.8f, 0.38f);
        HitEffect.SpawnSparks(transform.position + Vector3.up * 1.1f, Vector3.back, new Color(1f, 0.55f, 0.12f), 14, 10f);

        for (int i = 0; i < 3; i++)
        {
            Vector3 offset = new Vector3(Random.Range(-1.5f, 1.5f), 0.3f, Random.Range(-0.5f, 0.5f));
            BuffSpawner.Instance?.SpawnRandomBuff(transform.position + offset);
        }

        WaveManager.Instance?.NotifyBossKilled();
    }
}
