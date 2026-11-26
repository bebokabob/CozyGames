using UnityEngine;

public class BuffExtraShooter : BuffBase
{
    public float duration = 20f;

    protected override void Apply(GameObject player)
    {
        player.GetComponent<PlayerShooter>()?.ApplyExtraShooter(duration);
        UIManager.Instance?.ShowBuffNotification("+1 СТРЕЛОК В ОТРЯД!", duration);
    }
}
