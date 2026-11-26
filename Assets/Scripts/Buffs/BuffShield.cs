using UnityEngine;

public class BuffShield : BuffBase
{
    protected override void Apply(GameObject player)
    {
        player.GetComponent<PlayerHealth>()?.ActivateShield();
        UIManager.Instance?.ShowBuffNotification("ЩИТ АКТИВИРОВАН!", 0f);
    }
}
