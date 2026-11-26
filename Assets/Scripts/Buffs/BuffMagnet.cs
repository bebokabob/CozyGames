using UnityEngine;

public class BuffMagnet : BuffBase
{
    protected override void Apply(GameObject player)
    {
        // Притягиваем все бафы на экране к игроку
        BuffBase[] allBuffs = FindObjectsOfType<BuffBase>();
        foreach (var buff in allBuffs)
        {
            if (buff != this) buff.Magnetize();
        }
        UIManager.Instance?.ShowBuffNotification("МАГНИТ!", 0f);
    }
}
