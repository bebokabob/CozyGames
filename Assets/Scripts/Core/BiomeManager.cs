using UnityEngine;

[System.Serializable]
public class BiomeData
{
    public string biomeName;
    public GameObject environmentRoot;
    public Color skyColor = new Color(0.55f, 0.80f, 0.96f);
    public Color fogColor = new Color(0.55f, 0.80f, 0.96f);
    public Color ambientSky = new Color(0.75f, 0.88f, 1.0f);
    public Color ambientGround = new Color(0.32f, 0.36f, 0.42f);
    public Color lightColor = new Color(1.0f, 0.96f, 0.88f);
    public float lightIntensity = 1.35f;
}

/// <summary>
/// Переключает 5 локаций каждые 10 волн (1-10 Город, 11-20 Лес, 21-30 Трасса, 31-40 Побережье, 41-50 Вулкан).
/// </summary>
public class BiomeManager : MonoBehaviour
{
    public static BiomeManager Instance { get; private set; }

    public BiomeData[] biomes;
    public Light mainLight;

    private int _currentBiomeIndex = -1;
    private bool _manualBiomeLocked;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (mainLight == null)
            mainLight = FindFirstObjectByType<Light>();
    }

    private void Start()
    {
        ApplyBiomeForWave(1, false);
    }

    public void ApplyBiomeForWave(int wave, bool showBanner = true)
    {
        if (biomes == null || biomes.Length == 0) return;
        if (_manualBiomeLocked && !showBanner) return;
        if (showBanner) _manualBiomeLocked = false;

        int index = ((wave - 1) / 10) % biomes.Length;
        if (index == _currentBiomeIndex) return;

        _currentBiomeIndex = index;

        for (int i = 0; i < biomes.Length; i++)
        {
            if (biomes[i]?.environmentRoot != null)
                biomes[i].environmentRoot.SetActive(i == index);
        }

        var b = biomes[index];
        var cam = Camera.main;
        if (cam != null)
            cam.backgroundColor = b.skyColor;

        RenderSettings.fog = true;
        RenderSettings.fogColor = b.fogColor;
        RenderSettings.ambientSkyColor = b.ambientSky;
        RenderSettings.ambientGroundColor = b.ambientGround;

        if (mainLight != null)
        {
            mainLight.color = b.lightColor;
            mainLight.intensity = b.lightIntensity;
        }

        if (showBanner)
            UIManager.Instance?.ShowWaveBanner($"НОВАЯ ЛОКАЦИЯ: {b.biomeName}!");
    }

    public void ForceApplyBiome(int index)
    {
        if (biomes == null || index < 0 || index >= biomes.Length) return;
        _manualBiomeLocked = false;
        _currentBiomeIndex = -1; // сброс чтобы ApplyBiome сработал
        int fakeWave = index * 10 + 1;
        ApplyBiomeForWave(fakeWave, true);
        _manualBiomeLocked = true;
    }
}
