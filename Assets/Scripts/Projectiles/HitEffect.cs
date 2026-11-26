using UnityEngine;

/// <summary>
/// Процедурные эффекты выстрелов, искр, гильз, дульного пламени и взрывов (WebGL-safe).
/// </summary>
public class HitEffect : MonoBehaviour
{
    private enum FxMode { ScaleFade, Spark, ShellCasing }

    private FxMode _mode;
    private float _elapsed;
    private float _duration;
    private Vector3 _startScale;
    private Vector3 _endScale;
    private Vector3 _velocity;
    private Vector3 _rotSpeed;
    private float _gravity;
    private Material _mat;
    private Color _color;

    private static Material _cachedAdditiveMat;
    private static Material _cachedLitMat;

    private static Material GetVFXMaterial()
    {
        if (_cachedAdditiveMat == null)
            _cachedAdditiveMat = Resources.Load<Material>("Mat_LaserBeam");
        if (_cachedAdditiveMat == null)
            _cachedAdditiveMat = Resources.Load<Material>("Mat_VFX");
        return _cachedAdditiveMat;
    }

    private static Material GetLitVFXMaterial()
    {
        if (_cachedLitMat == null)
            _cachedLitMat = Resources.Load<Material>("Mat_VFX");
        return _cachedLitMat;
    }

    public static void Spawn(Vector3 position, Color color, float startScale, float endScale, float duration)
    {
        SpawnScaled(position, color, Vector3.one * startScale, Vector3.one * endScale, duration, PrimitiveType.Sphere);
    }

    public static void SpawnRing(Vector3 position, Color color, float startRadius, float endRadius, float duration)
    {
        SpawnScaled(
            position, color,
            new Vector3(startRadius, 0.03f, startRadius),
            new Vector3(endRadius, 0.015f, endRadius),
            duration, PrimitiveType.Cylinder
        );
    }

    public static void SpawnBeamFlash(Vector3 position, Color color, float width, float length, float duration)
    {
        SpawnScaled(
            position, color,
            new Vector3(width, width, length),
            new Vector3(width * 0.25f, width * 0.25f, length * 1.15f),
            duration, PrimitiveType.Cube
        );
    }

    public static void SpawnMuzzleStar(Vector3 position, Quaternion rot, Color color, float size = 0.36f, float duration = 0.065f)
    {
        SpawnScaledOriented(position, rot, Color.Lerp(color, Color.white, 0.55f),
            Vector3.one * (size * 0.45f), Vector3.one * (size * 0.08f), duration, PrimitiveType.Sphere);
        SpawnScaledOriented(position, rot * Quaternion.Euler(0f, 0f, 45f), color,
            new Vector3(size * 1.55f, size * 0.16f, size * 0.28f), new Vector3(size * 0.3f, 0.02f, 0.05f), duration, PrimitiveType.Cube);
        SpawnScaledOriented(position, rot * Quaternion.Euler(0f, 0f, -45f), color,
            new Vector3(size * 1.55f, size * 0.16f, size * 0.28f), new Vector3(size * 0.3f, 0.02f, 0.05f), duration, PrimitiveType.Cube);
    }

    public static void SpawnSparks(Vector3 position, Vector3 mainDir, Color color, int count = 6, float speed = 7.5f)
    {
        Vector3 backDir = mainDir.sqrMagnitude > 0.001f ? -mainDir.normalized : Vector3.back;
        for (int i = 0; i < count; i++)
        {
            Vector3 spread = new Vector3(Random.Range(-0.9f, 0.9f), Random.Range(0.25f, 1.1f), Random.Range(-0.8f, 0.8f));
            Vector3 vel = (backDir * 0.65f + spread).normalized * Random.Range(speed * 0.6f, speed * 1.35f);

            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "VFX_Spark";
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.055f, 0.055f, 0.24f);
            go.transform.rotation = Quaternion.LookRotation(vel.normalized, Vector3.up);
            Destroy(go.GetComponent<Collider>());

            Material matInst = SetupMeshMaterial(go.GetComponent<MeshRenderer>(), GetVFXMaterial(), Color.Lerp(color, Color.white, 0.3f), 2.4f);

            var fx = go.AddComponent<HitEffect>();
            fx._mode = FxMode.Spark;
            fx._velocity = vel;
            fx._gravity = 16f;
            fx._mat = matInst;
            fx._color = color;
            fx._startScale = go.transform.localScale;
            fx._endScale = new Vector3(0.015f, 0.015f, 0.06f);
            fx._duration = Random.Range(0.14f, 0.24f);
        }
    }

    public static void SpawnShellCasing(Vector3 position, Vector3 ejectRight)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = "VFX_Shell";
        go.transform.position = position;
        go.transform.localScale = new Vector3(0.045f, 0.08f, 0.045f);
        Destroy(go.GetComponent<Collider>());

        Color brass = new Color(0.95f, 0.74f, 0.22f);
        Material matInst = SetupMeshMaterial(go.GetComponent<MeshRenderer>(), GetLitVFXMaterial(), brass, 0.4f);

        Vector3 vel = ejectRight.normalized * Random.Range(2.4f, 3.8f)
                    + Vector3.up * Random.Range(2.8f, 4.2f)
                    + Vector3.back * Random.Range(0.4f, 1.3f);

        var fx = go.AddComponent<HitEffect>();
        fx._mode = FxMode.ShellCasing;
        fx._velocity = vel;
        fx._rotSpeed = new Vector3(Random.Range(-720f, 720f), Random.Range(-520f, 520f), Random.Range(-720f, 720f));
        fx._gravity = 19f;
        fx._mat = matInst;
        fx._color = brass;
        fx._duration = 0.42f;
    }

    public static void SpawnScaled(Vector3 position, Color color, Vector3 startScale, Vector3 endScale, float duration, PrimitiveType shape)
    {
        SpawnScaledOriented(position, Quaternion.identity, color, startScale, endScale, duration, shape);
    }

    public static void SpawnScaledOriented(Vector3 position, Quaternion rotation, Color color, Vector3 startScale, Vector3 endScale, float duration, PrimitiveType shape)
    {
        var go = GameObject.CreatePrimitive(shape);
        go.name = "VFX_Burst";
        go.transform.position = position;
        go.transform.rotation = rotation;
        go.transform.localScale = startScale;

        var col = go.GetComponent<Collider>();
        if (col != null) Destroy(col);

        Material matInst = SetupMeshMaterial(go.GetComponent<MeshRenderer>(), GetVFXMaterial(), color, 2.0f);

        var fx = go.AddComponent<HitEffect>();
        fx._mode = FxMode.ScaleFade;
        fx._mat = matInst;
        fx._color = color;
        fx._startScale = startScale;
        fx._endScale = endScale;
        fx._duration = Mathf.Max(0.02f, duration);
    }

    private static Material SetupMeshMaterial(MeshRenderer mr, Material baseMat, Color color, float emissionMult)
    {
        if (mr == null) return null;
        Material matInstance = null;
        if (baseMat != null)
            matInstance = new Material(baseMat);
        else if (mr.sharedMaterial != null)
            matInstance = mr.material;

        if (matInstance != null)
        {
            mr.sharedMaterial = matInstance;
            ApplyColor(matInstance, color, emissionMult);
        }
        return matInstance;
    }

    private static void ApplyColor(Material mat, Color color, float emissionMult = 1.9f)
    {
        mat.color = color;
        if (mat.HasProperty("_BaseColor"))
            mat.SetColor("_BaseColor", color);
        if (mat.HasProperty("_EmissionColor"))
            mat.SetColor("_EmissionColor", color * emissionMult);
    }

    private void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _duration);

        if (_mode == FxMode.ScaleFade)
        {
            transform.localScale = Vector3.Lerp(_startScale, _endScale, t);
            if (_mat != null)
                ApplyColor(_mat, Color.Lerp(_color, Color.black, t * 0.72f), Mathf.Lerp(2.0f, 0.2f, t));
        }
        else if (_mode == FxMode.Spark)
        {
            _velocity.y -= _gravity * Time.deltaTime;
            transform.position += _velocity * Time.deltaTime;
            if (_velocity.sqrMagnitude > 0.01f)
                transform.rotation = Quaternion.LookRotation(_velocity.normalized, Vector3.up);
            transform.localScale = Vector3.Lerp(_startScale, _endScale, t);
            if (_mat != null)
                ApplyColor(_mat, Color.Lerp(_color, Color.black, t * 0.8f), Mathf.Lerp(2.4f, 0.3f, t));
        }
        else if (_mode == FxMode.ShellCasing)
        {
            _velocity.y -= _gravity * Time.deltaTime;
            transform.position += _velocity * Time.deltaTime;
            transform.Rotate(_rotSpeed * Time.deltaTime, Space.Self);
            if (t > 0.75f)
                transform.localScale *= (1f - Time.deltaTime * 4f);
        }

        if (_elapsed >= _duration)
        {
            if (_mat != null) Destroy(_mat);
            Destroy(gameObject);
        }
    }
}
