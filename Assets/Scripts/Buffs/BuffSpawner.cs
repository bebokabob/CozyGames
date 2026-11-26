using UnityEngine;

public class BuffSpawner : MonoBehaviour
{
    public static BuffSpawner Instance { get; private set; }

    [Header("Buff Prefabs")]
    public GameObject buffDamagePrefab;
    public GameObject buffFireRatePrefab;
    public GameObject buffExtraShooterPrefab;
    public GameObject buffShieldPrefab;
    public GameObject buffMagnetPrefab;
    public GameObject buffExplosionPrefab;

    [Header("Spawn Settings")]
    public float spawnXMin = -4.5f;
    public float spawnXMax = 4.5f;
    public float spawnZ = 26f;

    private GameObject[] _buffPool;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void Start()
    {
        _buffPool = new GameObject[]
        {
            buffDamagePrefab,
            buffFireRatePrefab,
            buffExtraShooterPrefab,
            buffShieldPrefab,
            buffMagnetPrefab,
            buffExplosionPrefab
        };
    }

    public void SpawnRandomBuff()
    {
        float x = Random.Range(spawnXMin, spawnXMax);
        SpawnRandomBuff(new Vector3(x, 0.6f, spawnZ));
    }

    public void SpawnRandomBuff(Vector3 position)
    {
        if (_buffPool == null || _buffPool.Length == 0) return;

        var validBuffs = System.Array.FindAll(_buffPool, p => p != null);
        if (validBuffs.Length == 0) return;

        int index = Random.Range(0, validBuffs.Length);
        Instantiate(validBuffs[index], position, Quaternion.identity);
    }
}
