using UnityEngine;

[System.Serializable]
public class BiomeData
{
    public string biomeName;
    public GameObject environmentRoot;
    public Color skyColor = new Color(0.62f, 0.84f, 0.98f);
    public Color skyTopColor = new Color(0.32f, 0.64f, 0.94f);
    public Color horizonColor = new Color(0.86f, 0.93f, 0.99f);
    public Color fogColor = new Color(0.74f, 0.88f, 0.98f);
    public Color ambientSky = new Color(0.80f, 0.90f, 1.0f);
    public Color ambientGround = new Color(0.42f, 0.39f, 0.36f);
    public Color lightColor = new Color(1.0f, 0.94f, 0.82f);
    public float lightIntensity = 1.38f;
    public Color fillColor = new Color(0.88f, 0.93f, 1.0f);
    public float fillIntensity = 0.44f;
}

/// <summary>
/// Переключает 5 локаций каждые 10 волн (1-10 Город, 11-20 Лес, 21-30 Трасса, 31-40 Побережье, 41-50 Вулкан)
/// и управляет тёплым атмосферным светом и небесным куполом.
/// </summary>
public class BiomeManager : MonoBehaviour
{
    public static BiomeManager Instance { get; private set; }

    public BiomeData[] biomes;
    public Light mainLight;
    public Light fillLight;
    public Material skyDomeMaterial;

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
        RenderSettings.ambientEquatorColor = Color.Lerp(b.ambientSky, b.horizonColor, 0.55f);
        RenderSettings.ambientGroundColor = b.ambientGround;

        if (mainLight != null)
        {
            mainLight.color = b.lightColor;
            mainLight.intensity = b.lightIntensity;
        }

        if (fillLight != null)
        {
            fillLight.color = b.fillColor;
            fillLight.intensity = b.fillIntensity;
        }

        if (skyDomeMaterial != null)
        {
            if (skyDomeMaterial.HasProperty("_SkyTopColor")) skyDomeMaterial.SetColor("_SkyTopColor", b.skyTopColor);
            if (skyDomeMaterial.HasProperty("_HorizonColor")) skyDomeMaterial.SetColor("_HorizonColor", b.horizonColor);
            if (skyDomeMaterial.HasProperty("_SunColor")) skyDomeMaterial.SetColor("_SunColor", Color.Lerp(b.lightColor, Color.white, 0.35f));
        }

        if (showBanner)
            UIManager.Instance?.ShowWaveBanner($"НОВАЯ ЛОКАЦИЯ: {b.biomeName}!");
    }

    public void ForceApplyBiome(int index)
    {
        if (biomes == null || index < 0 || index >= biomes.Length) return;
        _manualBiomeLocked = false;
        _currentBiomeIndex = -1;
        int fakeWave = index * 10 + 1;
        ApplyBiomeForWave(fakeWave, true);
        _manualBiomeLocked = true;
    }
}
