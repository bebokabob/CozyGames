using UnityEngine;

/// <summary>
/// Мгновенный длинный лазерный луч в стиле Fallout: внешнее HDR-гало + раскалённая белая сердцевина.
/// </summary>
public class LaserBeamVFX : MonoBehaviour
{
    private LineRenderer _outerLine;
    private LineRenderer _innerLine;
    private Material _outerMat;
    private Material _innerMat;
    private Color _glowColor;
    private Color _coreColor;
    private Vector3 _start;
    private Vector3 _end;
    private float _elapsed;
    private float _duration;
    private float _outerWidth;
    private float _innerWidth;

    private static Material _cachedBeamMat;

    private static Material GetBeamMaterial()
    {
        if (_cachedBeamMat == null)
            _cachedBeamMat = Resources.Load<Material>("Mat_LaserBeam");
        if (_cachedBeamMat == null)
            _cachedBeamMat = Resources.Load<Material>("Mat_VFX");
        return _cachedBeamMat;
    }

    public static void Spawn(Vector3 startPos, Vector3 endPos, Color coreColor, Color glowColor, float duration = 0.22f, float width = 0.34f)
    {
        var root = new GameObject("FalloutLaserBeam");
        var beam = root.AddComponent<LaserBeamVFX>();
        beam._start = startPos;
        beam._end = endPos;
        beam._coreColor = coreColor;
        beam._glowColor = glowColor;
        beam._duration = Mathf.Max(0.08f, duration);
        beam._outerWidth = width;
        beam._innerWidth = width * 0.34f;
        beam.BuildLines();
    }

    private void BuildLines()
    {
        Material baseMat = GetBeamMaterial();

        var outerGo = new GameObject("OuterGlow");
        outerGo.transform.SetParent(transform, false);
        _outerLine = outerGo.AddComponent<LineRenderer>();
        _outerMat = baseMat != null ? new Material(baseMat) : null;
        ConfigureLine(_outerLine, _outerMat, _outerWidth, _glowColor, 2.2f);

        var innerGo = new GameObject("InnerCore");
        innerGo.transform.SetParent(transform, false);
        _innerLine = innerGo.AddComponent<LineRenderer>();
        _innerMat = baseMat != null ? new Material(baseMat) : null;
        ConfigureLine(_innerLine, _innerMat, _innerWidth, _coreColor, 3.2f);

        UpdatePositions(0f);
    }

    private static void ConfigureLine(LineRenderer lr, Material mat, float width, Color col, float emissionMult)
    {
        const int segs = 14;
        lr.positionCount = segs;
        lr.useWorldSpace = true;
        lr.startWidth = width;
        lr.endWidth = width * 0.85f;
        lr.numCapVertices = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        lr.startColor = col;
        lr.endColor = col;

        if (mat != null)
        {
            mat.color = col;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", col);
            if (mat.HasProperty("_EmissionColor")) mat.SetColor("_EmissionColor", col * emissionMult);
            lr.sharedMaterial = mat;
        }
    }

    private void UpdatePositions(float jitterAmp)
    {
        const int segs = 14;
        for (int i = 0; i < segs; i++)
        {
            float s = i / (float)(segs - 1);
            Vector3 p = Vector3.Lerp(_start, _end, s);
            if (i > 0 && i < segs - 1 && jitterAmp > 0.0001f)
            {
                p.x += Mathf.Sin(s * 24f + _elapsed * 95f) * jitterAmp;
                p.y += Mathf.Cos(s * 19f + _elapsed * 80f) * (jitterAmp * 0.6f);
            }
            _outerLine.SetPosition(i, p);
            _innerLine.SetPosition(i, p);
        }
    }

    private void Update()
    {
        _elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(_elapsed / _duration);
        float curve = Mathf.Pow(1f - t, 1.35f);

        UpdatePositions(t < 0.35f ? 0.035f * (1f - t * 2.5f) : 0f);

        if (_outerLine != null)
        {
            float w = _outerWidth * curve;
            _outerLine.startWidth = w;
            _outerLine.endWidth = w * 0.82f;
            Color c = Color.Lerp(_glowColor, Color.black, t * 0.78f);
            c.a = curve;
            _outerLine.startColor = c;
            _outerLine.endColor = c;
            if (_outerMat != null)
            {
                _outerMat.color = c;
                if (_outerMat.HasProperty("_BaseColor")) _outerMat.SetColor("_BaseColor", c);
                if (_outerMat.HasProperty("_EmissionColor")) _outerMat.SetColor("_EmissionColor", _glowColor * (2.2f * curve));
            }
        }

        if (_innerLine != null)
        {
            float w = _innerWidth * (1f - t * 0.92f);
            _innerLine.startWidth = w;
            _innerLine.endWidth = w * 0.85f;
            Color c = Color.Lerp(_coreColor, _glowColor, t * 0.6f);
            c.a = curve;
            _innerLine.startColor = c;
            _innerLine.endColor = c;
            if (_innerMat != null)
            {
                _innerMat.color = c;
                if (_innerMat.HasProperty("_BaseColor")) _innerMat.SetColor("_BaseColor", c);
                if (_innerMat.HasProperty("_EmissionColor")) _innerMat.SetColor("_EmissionColor", _coreColor * (3.2f * curve));
            }
        }

        if (_elapsed >= _duration)
        {
            if (_outerMat != null) Destroy(_outerMat);
            if (_innerMat != null) Destroy(_innerMat);
            Destroy(gameObject);
        }
    }
}
