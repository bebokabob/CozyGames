using System.Collections;
using UnityEngine;

public class WaveManager : MonoBehaviour
{
    public static WaveManager Instance { get; private set; }

    [Header("Settings")]
    public float timeBetweenWaves = 2.5f;
    public int bossWaveInterval = 10;
    public int campaignMaxWaves = 50;

    [Header("Spawn Bounds (XZ plane)")]
    public float spawnXMin = -4.5f;
    public float spawnXMax = 4.5f;
    public float spawnZ = 28f;

    [Header("Enemy Prefabs")]
    public GameObject goblinPrefab;
    public GameObject orcPrefab;
    public GameObject golemPrefab;
    public GameObject bossPrefab;
    public GameObject miniBossPrefab;

    [Header("Buff Spawn")]
    public BuffSpawner buffSpawner;

    public int CurrentWave { get; private set; } = 0;
    public int AliveEnemies { get; private set; } = 0;
    public bool EndlessMode { get; private set; } = false;

    private bool _abortWaveSpawning;
    private bool _bossKilledOnFinal;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        StartCoroutine(StartNextWave());
    }

    private IEnumerator StartNextWave()
    {
        yield return new WaitForSeconds(0.8f);

        while (true)
        {
            CurrentWave++;
            _abortWaveSpawning = false;
            _bossKilledOnFinal = false;
            UIManager.Instance?.UpdateWave(CurrentWave, EndlessMode);

            // Переключаем биом каждые 10 волн (1, 11, 21, 31, 41)
            bool isNewBiome = CurrentWave > 1 && ((CurrentWave - 1) % 10 == 0);
            BiomeManager.Instance?.ApplyBiomeForWave(CurrentWave, isNewBiome);

            bool isBossWave = CurrentWave % bossWaveInterval == 0;
            bool isMiniBossWave = !isBossWave && CurrentWave > 1 && CurrentWave % 5 == 0;
            if (CurrentWave == campaignMaxWaves && !EndlessMode)
                UIManager.Instance?.ShowWaveBanner("ФИНАЛ: ВОЛНА 50 - МЕГА БОСС!");
            else if (isBossWave)
                UIManager.Instance?.ShowWaveBanner($"ВОЛНА {CurrentWave} - БОСС!");
            else if (isMiniBossWave)
                UIManager.Instance?.ShowWaveBanner($"ВОЛНА {CurrentWave} - МИНИ-БОСС!");
            else if (!isNewBiome)
                UIManager.Instance?.ShowWaveBanner($"ВОЛНА {CurrentWave}");

            yield return new WaitForSeconds(isNewBiome ? 1.5f : 0.8f);
            yield return StartCoroutine(SpawnWave(CurrentWave, isBossWave, isMiniBossWave));

            while (HasLivingEnemies())
                yield return new WaitForSeconds(0.15f);

            if (CurrentWave >= campaignMaxWaves && !EndlessMode)
            {
                GameManager.Instance?.Victory();
                yield return new WaitUntil(() => EndlessMode);
            }
            else
            {
                UIManager.Instance?.ShowWaveClear(CurrentWave);
            }

            yield return new WaitForSeconds(timeBetweenWaves);
        }
    }

    private bool HasLivingEnemies()
    {
        if (_bossKilledOnFinal) return true; // ждём окончания финального взрыва миньонов

        int live = 0;
        var all = FindObjectsByType<EnemyBase>(FindObjectsSortMode.None);
        for (int i = 0; i < all.Length; i++)
        {
            if (all[i] != null && !all[i].IsDead)
                live++;
        }
        AliveEnemies = live;
        return live > 0;
    }

    private IEnumerator SpawnWave(int waveIndex, bool isBossWave, bool isMiniBossWave)
    {
        int baseCount = Mathf.Min(42, 5 + waveIndex * 2);
        float spawnInterval = Mathf.Max(0.35f, 1.1f - waveIndex * 0.02f);

        if (isBossWave)
        {
            int minionCount = Mathf.Clamp(baseCount / 4, 4, 8);
            SpawnEnemy(bossPrefab, 0f);
            yield return StartCoroutine(SpawnEnemyGroup(orcPrefab, minionCount, spawnInterval));
        }
        else if (isMiniBossWave)
        {
            SpawnEnemy(miniBossPrefab, 0f);
            int minionCount = Mathf.Clamp(baseCount / 3, 3, 7);
            yield return StartCoroutine(SpawnEnemyGroup(goblinPrefab, minionCount, spawnInterval));
        }
        else
        {
            if (waveIndex <= 2)
            {
                yield return StartCoroutine(SpawnEnemyGroup(goblinPrefab, baseCount, spawnInterval));
            }
            else if (waveIndex <= 5)
            {
                int goblins = baseCount / 2;
                int orcs = baseCount / 2;
                yield return StartCoroutine(SpawnEnemyGroup(goblinPrefab, goblins, spawnInterval));
                yield return StartCoroutine(SpawnEnemyGroup(orcPrefab, orcs, spawnInterval));
            }
            else
            {
                int goblins = baseCount / 3;
                int orcs = baseCount / 3;
                int golems = Mathf.Clamp(baseCount / 6, 1, 5);
                yield return StartCoroutine(SpawnEnemyGroup(goblinPrefab, goblins, spawnInterval));
                yield return StartCoroutine(SpawnEnemyGroup(orcPrefab, orcs, spawnInterval));
                yield return StartCoroutine(SpawnEnemyGroup(golemPrefab, golems, spawnInterval * 1.8f));
            }
        }
    }

    private IEnumerator SpawnEnemyGroup(GameObject prefab, int count, float interval)
    {
        int spawned = 0;
        while (spawned < count && !_abortWaveSpawning)
        {
            int cluster = Mathf.Min(count - spawned, CurrentWave >= 3 ? Random.Range(1, 4) : Random.Range(1, 3));
            for (int c = 0; c < cluster && !_abortWaveSpawning; c++)
            {
                float laneX = Random.Range(spawnXMin, spawnXMax);
                SpawnEnemy(prefab, laneX);
                spawned++;
            }

            if (Random.value < 0.25f)
                buffSpawner?.SpawnRandomBuff();

            yield return new WaitForSeconds(interval);
        }
    }

    private void SpawnEnemy(GameObject prefab, float? fixedX = null)
    {
        if (prefab == null) return;
        float x = fixedX ?? Random.Range(spawnXMin, spawnXMax);
        Vector3 pos = new Vector3(x, 0f, spawnZ + Random.Range(-0.8f, 0.8f));
        GameObject enemy = Instantiate(prefab, pos, Quaternion.Euler(0f, 180f, 0f));
        AliveEnemies++;

        EnemyBase eb = enemy.GetComponent<EnemyBase>();
        if (eb != null)
        {
            eb.ScaleWithWave(CurrentWave);
            if (CurrentWave == campaignMaxWaves && eb is BossEnemy)
                eb.ScaleWithWave(CurrentWave + 15);
        }
    }

    public void OnEnemyDied()
    {
        AliveEnemies = Mathf.Max(0, AliveEnemies - 1);
    }

    public void NotifyBossKilled()
    {
        if (CurrentWave >= campaignMaxWaves && !EndlessMode && !_bossKilledOnFinal)
        {
            _bossKilledOnFinal = true;
            _abortWaveSpawning = true;
            StartCoroutine(FinishCampaignBossSequence());
        }
    }

    private IEnumerator FinishCampaignBossSequence()
    {
        yield return new WaitForSeconds(0.35f);
        foreach (var e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            if (e != null && !e.IsDead)
                e.ForceExplodeOnVictory();
        }
        AliveEnemies = 0;
        yield return new WaitForSeconds(0.55f);
        _bossKilledOnFinal = false;
    }

    public void ActivateEndlessMode()
    {
        EndlessMode = true;
        _bossKilledOnFinal = false;
        _abortWaveSpawning = false;
        UIManager.Instance?.UpdateWave(CurrentWave, true);
        UIManager.Instance?.ShowWaveBanner("БЕСКОНЕЧНЫЙ РЕЖИМ!");
    }

    public void SkipToWave(int targetWave, bool preserveBiome = false)
    {
        StopAllCoroutines();
        _abortWaveSpawning = false;
        _bossKilledOnFinal = false;
        foreach (var e in FindObjectsByType<EnemyBase>(FindObjectsSortMode.None))
        {
            if (e != null) Destroy(e.gameObject);
        }
        foreach (var b in FindObjectsByType<BuffBase>(FindObjectsSortMode.None))
        {
            if (b != null) Destroy(b.gameObject);
        }
        AliveEnemies = 0;
        if (targetWave <= campaignMaxWaves)
            EndlessMode = false;
        UIManager.Instance?.HideBossBar();
        CurrentWave = Mathf.Max(0, targetWave - 1);
        if (!preserveBiome && targetWave > 0)
            BiomeManager.Instance?.ApplyBiomeForWave(targetWave, false);
        StartCoroutine(StartNextWave());
    }
}
