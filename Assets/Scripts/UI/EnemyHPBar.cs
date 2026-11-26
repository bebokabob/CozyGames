using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Мировой HP-бар над головой врага.
/// </summary>
public class EnemyHPBar : MonoBehaviour
{
    public Slider slider;
    public TextMeshProUGUI hpText;
    public bool showWhenFull = false;

    private Camera _cam;
    private Canvas _canvas;

    private void Awake()
    {
        _cam = Camera.main;
        _canvas = GetComponent<Canvas>();
        if (slider) slider.value = 1f;
        if (_canvas) _canvas.enabled = showWhenFull;
    }

    private void LateUpdate()
    {
        if (_cam != null && _canvas != null && _canvas.enabled)
            transform.rotation = _cam.transform.rotation;
    }

    public void UpdateBar(float normalizedValue, float currentHP = 0f)
    {
        bool show = (showWhenFull && normalizedValue > 0f) || (normalizedValue < 0.995f && normalizedValue > 0f);
        if (_canvas) _canvas.enabled = show;
        if (slider) slider.value = Mathf.Clamp01(normalizedValue);
        if (hpText != null)
            hpText.text = currentHP > 0f ? Mathf.CeilToInt(currentHP).ToString() : "";
    }
}
