using UnityEngine;

public class BuffExplosion : BuffBase
{
    public float duration = 15f;

    protected override void Apply(GameObject player)
    {
        player.GetComponent<PlayerShooter>()?.ApplyExplosionBullets(duration);
        UIManager.Instance?.ShowBuffNotification("ПУЛИ ВЗРЫВАЮТСЯ!", duration);
    }
}
