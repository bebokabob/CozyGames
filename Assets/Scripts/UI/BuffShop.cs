using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Магазин бафов (левая панель) — покупка за монеты прямо во время игры.
/// </summary>
public class BuffShop : MonoBehaviour
{
    public static BuffShop Instance { get; private set; }

    [System.Serializable]
    public class ShopItem
    {
        public string label;
        public int cost;
        public string buffType;     // "damage", "speed", "shield", "extra", "magnet", "bomb"
        public Button button;
        public TextMeshProUGUI buttonText;
    }

    public ShopItem[] items;
    public GameObject shopPanel;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Update()
    {
        if (items == null) return;
        int coins = GameManager.Instance?.Coins ?? 0;
        foreach (var item in items)
        {
            if (item.button != null)
                item.button.interactable = coins >= item.cost;
        }
    }

    public void OnBuyBuff(int index)
    {
        if (items == null || index < 0 || index >= items.Length) return;
        var item = items[index];
        var gm = GameManager.Instance;
        if (gm == null || !gm.SpendCoins(item.cost)) return;
        AudioManager.Instance?.PlayShopBuy();

        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        var shooter = player.GetComponent<PlayerShooter>();

        switch (item.buffType)
        {
            case "damage":
                shooter?.ApplyDamageBoost(2f, 12f);
                UIManager.Instance?.ShowBuffNotification("УРОН x2 (12с)", 12f);
                break;
            case "speed":
                shooter?.ApplyFireRateBoost(1.8f, 12f);
                UIManager.Instance?.ShowBuffNotification("СКОРОСТЬ x1.8 (12с)", 12f);
                break;
            case "shield":
                player.GetComponent<PlayerHealth>()?.ActivateShield();
                UIManager.Instance?.ShowBuffNotification("ЩИТ АКТИВИРОВАН!", 0f);
                break;
            case "extra":
                shooter?.ApplyExtraShooter(20f);
                UIManager.Instance?.ShowBuffNotification("+1 СТРЕЛОК (20с)", 20f);
                break;
            case "magnet":
                foreach (var b in FindObjectsByType<BuffBase>(FindObjectsSortMode.None))
                    b.Magnetize();
                UIManager.Instance?.ShowBuffNotification("МАГНИТ!", 0f);
                break;
            case "bomb":
                shooter?.ApplyExplosionBullets(10f);
                UIManager.Instance?.ShowBuffNotification("ВЗРЫВ-ПУЛИ (10с)", 10f);
                break;
        }
    }
}
