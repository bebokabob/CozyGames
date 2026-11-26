using UnityEngine;

public class BuffFireRate : BuffBase
{
    public float multiplier = 2f;
    public float duration = 10f;

    protected override void Apply(GameObject player)
    {
        player.GetComponent<PlayerShooter>()?.ApplyFireRateBoost(multiplier, duration);
        UIManager.Instance?.ShowBuffNotification("СКОРОСТЬ СТРЕЛЬБЫ x2!", duration);
    }
}
