using UnityEngine;

public class PlayerHealth : MonoBehaviour
{
    [Header("Health")]
    public int maxHealth = 3;
    public int CurrentHealth { get; private set; }

    [Header("Visuals")]
    public GameObject shieldDome;

    public bool HasShield { get; private set; }

    private void Awake()
    {
        CurrentHealth = maxHealth;
    }

    private void Start()
    {
        UIManager.Instance?.UpdateHP(CurrentHealth, maxHealth);
        UpdateShieldVisual();
    }

    private void Update()
    {
        if (HasShield && shieldDome != null && shieldDome.activeSelf)
            shieldDome.transform.Rotate(0f, 38f * Time.deltaTime, 0f, Space.Self);
    }

    private void UpdateShieldVisual()
    {
        if (shieldDome != null)
            shieldDome.SetActive(HasShield);
    }

    public void TakeDamage(int amount)
    {
        if (HasShield)
        {
            HasShield = false;
            UpdateShieldVisual();
            AudioManager.Instance?.PlayShieldHit();
            CameraShake.Instance?.Shake(0.25f);
            HitEffect.SpawnRing(transform.position + Vector3.up * 0.9f, new Color(0.2f, 0.95f, 1f), 0.9f, 2.5f, 0.22f);
            UIManager.Instance?.ShowShieldBroken();
            return;
        }

        CurrentHealth -= amount;
        CurrentHealth = Mathf.Max(0, CurrentHealth);
        AudioManager.Instance?.PlayPlayerDamage();
        CameraShake.Instance?.Shake(0.55f);
        UIManager.Instance?.UpdateHP(CurrentHealth, maxHealth);

        if (CurrentHealth <= 0)
        {
            foreach (var rig in GetComponentsInChildren<HeroRigController>(true))
                rig.SetDead(true);
            foreach (var anim in GetComponentsInChildren<CharacterAnimator>(true))
                anim.TriggerDeath();
            GameManager.Instance?.GameOver();
        }
    }

    public void ActivateShield()
    {
        HasShield = true;
        UpdateShieldVisual();
        UIManager.Instance?.ShowShieldActive();
    }

    public void Revive()
    {
        CurrentHealth = 1;
        foreach (var rig in GetComponentsInChildren<HeroRigController>(true))
            rig.SetDead(false);
        foreach (var anim in GetComponentsInChildren<CharacterAnimator>(true))
            anim.ResetDeath();
        ActivateShield();
        UIManager.Instance?.UpdateHP(CurrentHealth, maxHealth);
    }

    public void Heal(int amount)
    {
        CurrentHealth = Mathf.Min(maxHealth, CurrentHealth + amount);
        UIManager.Instance?.UpdateHP(CurrentHealth, maxHealth);
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!other.CompareTag("Enemy")) return;
        EnemyBase enemy = other.GetComponentInParent<EnemyBase>();
        if (enemy != null)
        {
            if (enemy.IsDead) return;
            int dmg = enemy.damageOnContact;
            enemy.TriggerContactKill();
            TakeDamage(dmg);
            return;
        }

        TakeDamage(1);
        WaveManager.Instance?.OnEnemyDied();
        Destroy(other.gameObject);
    }
}
