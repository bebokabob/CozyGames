using UnityEngine;

public class EnemyGoblin : EnemyBase
{
    protected override void Awake()
    {
        maxHealth = 10f;
        moveSpeed = 2.0f;
        scoreValue = 10;
        coinValue = 1;
        buffDropChance = 0.14f;
        base.Awake();
    }
}
