using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Дебаг-панель разработчика. Переключается кнопкой [DEV] в правом нижнем углу.
/// </summary>
public class DebugPanel : MonoBehaviour
{
    public static DebugPanel Instance { get; private set; }

    public GameObject panel;
    public Button toggleButton;

    // Кнопки действий
    public Button addCoinsBtn;
    public Button giveBuffDmgBtn;
    public Button giveBuffSpeedBtn;
    public Button giveBuffShieldBtn;
    public Button giveBuffExtraBtn;
    public Button giveBuffMagnetBtn;
    public Button giveBuffBombBtn;
    public Button nextWaveBtn;
    public Button switchWeaponBtn;

    // Кнопки выбора биома
    public Button biome0Btn, biome1Btn, biome2Btn, biome3Btn, biome4Btn;

    private bool _visible;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        if (panel) panel.SetActive(false);
        _visible = false;
    }

    public void TogglePanel()
    {
        _visible = !_visible;
        if (panel) panel.SetActive(_visible);
    }

    public void HidePanel()
    {
        _visible = false;
        if (panel) panel.SetActive(false);
    }

    public void OnAddCoins()
    {
        GameManager.Instance?.AddCoins(500);
    }

    public void OnGiveBuff(string buffType)
    {
        var player = GameObject.FindGameObjectWithTag("Player");
        if (player == null) return;
        var shooter = player.GetComponent<PlayerShooter>();
        if (shooter == null) return;

        switch (buffType)
        {
            case "damage": shooter.ApplyDamageBoost(2f, 15f); break;
            case "speed": shooter.ApplyFireRateBoost(2f, 15f); break;
            case "shield":
                var ph = player.GetComponent<PlayerHealth>();
                ph?.ActivateShield();
                break;
            case "extra": shooter.ApplyExtraShooter(30f); break;
            case "magnet":
                foreach (var b in FindObjectsByType<BuffBase>(FindObjectsSortMode.None))
                    b.Magnetize();
                break;
            case "bomb": shooter.ApplyExplosionBullets(15f); break;
        }
    }

    public void OnNextWave()
    {
        var wm = WaveManager.Instance;
        if (wm != null)
            wm.SkipToWave(wm.CurrentWave + 1);
    }

    public void OnSkipToWave(int wave)
    {
        WaveManager.Instance?.SkipToWave(wave, true);
    }

    public void OnSwitchWeapon()
    {
        WeaponManager.Instance?.NextWeapon();
    }

    public void OnSelectWeapon(int index)
    {
        WeaponManager.Instance?.SwitchWeapon(index);
    }

    public void OnTriggerVictory()
    {
        GameManager.Instance?.Victory();
    }

    public void OnSwitchBiome(int index)
    {
        var bm = BiomeManager.Instance;
        if (bm == null || bm.biomes == null || index < 0 || index >= bm.biomes.Length) return;
        // Force-apply biome ignoring wave check
        bm.ForceApplyBiome(index);
    }
}
