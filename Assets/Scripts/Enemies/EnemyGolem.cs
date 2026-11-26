using UnityEngine;

public class EnemyGolem : EnemyBase
{
    [Header("Golem Settings")]
    public float bulletResistance = 0.8f;

    protected override void Awake()
    {
        maxHealth = 42f;
        moveSpeed = 0.85f;
        scoreValue = 40;
        coinValue = 8;
        buffDropChance = 0.35f;
        popupHeight = 2.6f;
        alwaysShowHPBar = true;
        base.Awake();
    }

    public override void TakeDamage(float damage)
    {
        base.TakeDamage(damage * bulletResistance);
    }
}
