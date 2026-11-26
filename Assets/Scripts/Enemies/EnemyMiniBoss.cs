using UnityEngine;

public class EnemyMiniBoss : EnemyBase
{
    [Header("MiniBoss Settings")]
    public float bulletResistance = 0.9f;

    protected override void Awake()
    {
        maxHealth = 140f;      // половина от Boss (280)
        moveSpeed = 0.95f;
        scoreValue = 120;
        coinValue = 25;
        damageOnContact = 2;
        buffDropChance = 0.8f;
        popupHeight = 2.8f;
        alwaysShowHPBar = true;
        base.Awake();
    }

    protected override void Start()
    {
        base.Start();
        UIManager.Instance?.ShowBossBar(this, "МИНИ-БОСС");
    }

    protected override void OnHealthChanged()
    {
        UIManager.Instance?.UpdateBossBar(NormalizedHealth, "МИНИ-БОСС");
    }

    protected override void OnDie()
    {
        base.OnDie();
        UIManager.Instance?.HideBossBar();
    }

    public override void TakeDamage(float damage)
    {
        base.TakeDamage(damage * bulletResistance);
    }

    protected override void MoveTowardsPlayer()
    {
        // Мини-босс слегка стрейфит влево-вправо в пределах дороги
        float strafe = Mathf.Sin(Time.time * 2.5f) * 1.8f * Time.deltaTime;
        Vector3 next = transform.position + new Vector3(strafe, 0f, -moveSpeed * Time.deltaTime);
        next.x = Mathf.Clamp(next.x, -4.6f, 4.6f);
        transform.position = next;

        if (transform.position.z < reachPlayerZ)
            base.MoveTowardsPlayer();
    }
}
