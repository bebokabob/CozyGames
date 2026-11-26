using UnityEngine;

/// <summary>
/// Лёгкая тряска камеры при ударе или взрыве (корректно затухает и при паузе/смерти).
/// </summary>
public class CameraShake : MonoBehaviour
{
    public static CameraShake Instance { get; private set; }

    private Vector3 _baseLocalPos;
    private float _trauma;
    private float _intensity = 0.35f;

    private void Awake()
    {
        Instance = this;
        _baseLocalPos = transform.localPosition;
    }

    public void Shake(float amount = 0.4f)
    {
        if (Time.timeScale <= 0f) return;
        _trauma = Mathf.Clamp01(_trauma + amount);
    }

    public void StopShake()
    {
        _trauma = 0f;
        transform.localPosition = _baseLocalPos;
    }

    private void LateUpdate()
    {
        if (Time.timeScale <= 0f)
        {
            _trauma = 0f;
            transform.localPosition = _baseLocalPos;
            return;
        }

        if (_trauma > 0.001f)
        {
            float shake = _trauma * _trauma * _intensity;
            transform.localPosition = _baseLocalPos + new Vector3(
                Random.Range(-shake, shake),
                Random.Range(-shake, shake),
                0f
            );
            _trauma = Mathf.Max(0f, _trauma - Time.unscaledDeltaTime * 3.0f);
        }
        else
        {
            transform.localPosition = _baseLocalPos;
        }
    }
}
