using UnityEngine;

public class EnemyOrc : EnemyBase
{
    protected override void Awake()
    {
        maxHealth = 25f;
        moveSpeed = 1.4f;
        scoreValue = 20;
        coinValue = 3;
        buffDropChance = 0.22f;
        base.Awake();
    }
}
