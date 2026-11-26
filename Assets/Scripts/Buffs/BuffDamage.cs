using UnityEngine;

public class BuffDamage : BuffBase
{
    public float multiplier = 2f;
    public float duration = 15f;

    protected override void Apply(GameObject player)
    {
        player.GetComponent<PlayerShooter>()?.ApplyDamageBoost(multiplier, duration);
        UIManager.Instance?.ShowBuffNotification("УРОН x2!", duration);
    }
}
