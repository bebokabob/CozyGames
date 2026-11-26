using System.Collections.Generic;
using UnityEngine;

public abstract class EnemyBase : MonoBehaviour
{
    [Header("Stats")]
    public float maxHealth = 10f;
    public float moveSpeed = 2f;
    public int scoreValue = 10;
    public int coinValue = 1;
    public int damageOnContact = 1;
    public float reachPlayerZ = -5.4f;
    public float popupHeight = 1.6f;
    public bool alwaysShowHPBar = false;

    [Header("Buff Drop")]
    [Range(0f, 1f)]
    public float buffDropChance = 0.15f;

    [Header("HP Bar (опционально)")]
    public GameObject hpBarPrefab;

    public bool IsDead { get; private set; }
    public float NormalizedHealth => Mathf.Clamp01(CurrentHealth / Mathf.Max(1f, maxHealth));

    protected float CurrentHealth;
    protected Transform Player;
    private EnemyHPBar _hpBar;
    private CharacterAnimator _charAnim;
    private readonly List<Renderer> _meshRenderers = new List<Renderer>();
    private float _hitFlashTimer;
    private static MaterialPropertyBlock _flashMpb;
    private static readonly int HitFlashId = Shader.PropertyToID("_HitFlash");

    protected virtual void Awake()
    {
        CurrentHealth = maxHealth;
        Player = GameObject.FindGameObjectWithTag("Player")?.transform;
        _charAnim = GetComponentInChildren<CharacterAnimator>();
        _hpBar = GetComponentInChildren<EnemyHPBar>(true);

        foreach (var r in GetComponentsInChildren<Renderer>(true))
        {
            if (r is MeshRenderer || r is SkinnedMeshRenderer)
                _meshRenderers.Add(r);
        }
    }

    protected virtual void Start()
    {
        if (_hpBar == null && hpBarPrefab != null)
        {
            var bar = Instantiate(hpBarPrefab, transform.position + Vector3.up * 2.2f, Quaternion.identity, transform);
            _hpBar = bar.GetComponent<EnemyHPBar>();
        }

        if (_hpBar != null)
        {
            _hpBar.showWhenFull = alwaysShowHPBar;
            _hpBar.UpdateBar(1f, CurrentHealth);
        }

        if (_charAnim != null)
        {
            _charAnim.SetRunSpeed(Mathf.Clamp(moveSpeed * 0.55f, 0.55f, 1.25f));
            _charAnim.SetRunning(true);
        }
    }

    protected virtual void Update()
    {
        if (_hitFlashTimer > 0f)
        {
            _hitFlashTimer -= Time.deltaTime;
            ApplyHitFlash(Mathf.Clamp01(_hitFlashTimer / 0.08f));
        }

        if (IsDead) return;
        MoveTowardsPlayer();
    }

    protected virtual void MoveTowardsPlayer()
    {
        transform.Translate(Vector3.back * moveSpeed * Time.deltaTime, Space.World);

        if (transform.position.z < reachPlayerZ)
            ReachPlayer();
    }

    public void TriggerContactKill()
    {
        if (IsDead) return;
        IsDead = true;
        OnReachedPlayer();
        WaveManager.Instance?.OnEnemyDied();
        Destroy(gameObject);
    }

    public void ForceExplodeOnVictory()
    {
        if (IsDead) return;
        IsDead = true;
        WaveManager.Instance?.OnEnemyDied();
        Vector3 center = transform.position + Vector3.up * 0.9f;
        HitEffect.Spawn(center, new Color(1f, 0.55f, 0.14f), 0.45f, 2.2f, 0.28f);
        HitEffect.SpawnSparks(center, Vector3.back, new Color(1f, 0.72f, 0.22f), 8, 8f);
        Destroy(gameObject);
    }

    private void ReachPlayer()
    {
        if (IsDead) return;
        IsDead = true;
        OnReachedPlayer();
        PlayerHealth ph = Player?.GetComponent<PlayerHealth>();
        ph?.TakeDamage(damageOnContact);
        WaveManager.Instance?.OnEnemyDied();
        Destroy(gameObject);
    }

    protected virtual void OnReachedPlayer() { }

    public virtual void TakeDamage(float damage)
    {
        if (IsDead) return;

        CurrentHealth -= damage;
        _hitFlashTimer = 0.08f;
        ApplyHitFlash(1f);

        AudioManager.Instance?.PlayHit();
        DamagePopup.Create(transform.position + Vector3.up * popupHeight, Mathf.Max(1, Mathf.RoundToInt(damage)), damage >= 20f);
        _hpBar?.UpdateBar(NormalizedHealth, CurrentHealth);
        OnHealthChanged();

        if (CurrentHealth <= 0f)
            Die();
    }

    private void ApplyHitFlash(float amount)
    {
        if (_meshRenderers.Count == 0) return;
        if (_flashMpb == null) _flashMpb = new MaterialPropertyBlock();

        for (int i = 0; i < _meshRenderers.Count; i++)
        {
            var r = _meshRenderers[i];
            if (r == null) continue;
            r.GetPropertyBlock(_flashMpb);
            _flashMpb.SetFloat(HitFlashId, amount);
            r.SetPropertyBlock(_flashMpb);
        }
    }

    protected virtual void OnHealthChanged() { }

    protected virtual void Die()
    {
        if (IsDead) return;
        IsDead = true;

        ApplyHitFlash(0f);
        AudioManager.Instance?.PlayEnemyDeath();
        GameManager.Instance?.AddScore(scoreValue);
        GameManager.Instance?.AddCoins(coinValue);
        WaveManager.Instance?.OnEnemyDied();

        if (Random.value < buffDropChance)
            BuffSpawner.Instance?.SpawnRandomBuff(transform.position + Vector3.up * 0.2f);

        OnDie();

        foreach (var col in GetComponentsInChildren<Collider>())
            col.enabled = false;

        if (_hpBar != null)
            _hpBar.gameObject.SetActive(false);

        if (_charAnim != null)
        {
            _charAnim.SetRunning(false);
            _charAnim.TriggerDeath();
            Destroy(gameObject, 1.4f);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    protected virtual void OnDie() { }

    public void ScaleWithWave(int wave)
    {
        float multiplier = 1f + (wave - 1) * 0.12f;
        maxHealth *= multiplier;
        CurrentHealth = maxHealth;
        _hpBar?.UpdateBar(1f, CurrentHealth);
    }
}
