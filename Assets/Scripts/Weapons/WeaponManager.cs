using UnityEngine;
using UnityEngine.UI;

public enum WeaponType { AssaultRifle, LaserRifle, MachineGun, RocketLauncher }

[System.Serializable]
public class WeaponData
{
    public WeaponType type;
    public string displayName;
    public float damage;
    public float fireRate;
    public float bulletSpeed;
    public int pierce;
    public bool explodes;
    public float explosionRadius;
    public Color bulletColor;
    public Color trailColor;
    public float bulletScale;
}

/// <summary>
/// Управляет переключением оружия (Автомат, Лазер, Пулемёт, Ракетница).
/// </summary>
public class WeaponManager : MonoBehaviour
{
    public static WeaponManager Instance { get; private set; }

    public WeaponData[] weapons;
    public int currentWeaponIndex;
    public Image[] weaponButtonImages;

    public WeaponData Current => weapons != null && weapons.Length > 0 ? weapons[currentWeaponIndex] : null;

    private static readonly Color ActiveBtnColor = new Color(0.18f, 0.78f, 0.42f);
    private static readonly Color InactiveBtnColor = new Color(0.14f, 0.22f, 0.36f);

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        if (weapons == null || weapons.Length == 0)
        {
            weapons = new[]
            {
                new WeaponData
                {
                    type = WeaponType.AssaultRifle, displayName = "АВТОМАТ",
                    damage = 10f, fireRate = 2.4f, bulletSpeed = 34f,
                    pierce = 1, explodes = false, explosionRadius = 0f,
                    bulletColor = new Color(1f, 0.85f, 0.26f), trailColor = new Color(1f, 0.68f, 0.16f, 0.92f),
                    bulletScale = 1f
                },
                new WeaponData
                {
                    type = WeaponType.LaserRifle, displayName = "ЛАЗЕР",
                    damage = 38f, fireRate = 0.90f, bulletSpeed = 40f,
                    pierce = 3, explodes = false, explosionRadius = 0f,
                    bulletColor = new Color(1f, 0.16f, 0.08f), trailColor = new Color(1f, 0.35f, 0.12f, 0.95f),
                    bulletScale = 1.45f
                },
                new WeaponData
                {
                    type = WeaponType.MachineGun, displayName = "ПУЛЕМЁТ",
                    damage = 5f, fireRate = 7.2f, bulletSpeed = 40f,
                    pierce = 1, explodes = false, explosionRadius = 0f,
                    bulletColor = new Color(1f, 0.88f, 0.30f), trailColor = new Color(1f, 0.72f, 0.15f, 0.88f),
                    bulletScale = 0.75f
                },
                new WeaponData
                {
                    type = WeaponType.RocketLauncher, displayName = "РАКЕТА",
                    damage = 60f, fireRate = 0.60f, bulletSpeed = 17f,
                    pierce = 1, explodes = true, explosionRadius = 3.8f,
                    bulletColor = new Color(1f, 0.42f, 0.08f), trailColor = new Color(1f, 0.55f, 0.14f, 0.95f),
                    bulletScale = 1.65f
                }
            };
        }
    }

    private void Start()
    {
        RefreshButtonHighlight();
        var ps = FindAnyObjectByType<PlayerShooter>();
        if (ps != null && Current != null)
            ps.ApplyWeapon(Current);
    }

    public void SwitchWeapon(int index)
    {
        if (weapons == null || index < 0 || index >= weapons.Length) return;
        currentWeaponIndex = index;
        AudioManager.Instance?.PlayWeaponSwitch();
        var ps = FindAnyObjectByType<PlayerShooter>();
        if (ps != null)
            ps.ApplyWeapon(Current);
        RefreshButtonHighlight();
        UIManager.Instance?.ShowBuffNotification($"ОРУЖИЕ: {Current.displayName}", 0f);
    }

    public void NextWeapon() => SwitchWeapon((currentWeaponIndex + 1) % weapons.Length);

    private void RefreshButtonHighlight()
    {
        if (weaponButtonImages == null) return;
        for (int i = 0; i < weaponButtonImages.Length; i++)
        {
            if (weaponButtonImages[i] != null)
                weaponButtonImages[i].color = (i == currentWeaponIndex) ? ActiveBtnColor : InactiveBtnColor;
        }
    }
}
