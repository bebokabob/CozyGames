using UnityEngine;
using TMPro;

/// <summary>
/// Всплывающие цифры урона (как на референсе).
/// </summary>
public class DamagePopup : MonoBehaviour
{
    private TextMeshPro _tmp;
    private float _elapsed;
    private float _duration = 0.55f;
    private Color _startColor;
    private Camera _cam;

    public static void Create(Vector3 position, int damage, bool isCrit = false)
    {
        var go = new GameObject("DamagePopup");
        // Принимаем Y от вызывающего (у Голема и Босса выше)
        float yOffset = position.y < 0.2f ? 1.4f : 0f;
        go.transform.position = position + new Vector3(Random.Range(-0.25f, 0.25f), yOffset, 0f);

        var popup = go.AddComponent<DamagePopup>();
        popup._cam = Camera.main;

        var tmp = go.AddComponent<TextMeshPro>();
        tmp.text = damage.ToString();
        tmp.fontSize = isCrit ? 6.5f : 4.8f;
        tmp.fontStyle = FontStyles.Bold;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = isCrit ? new Color(1f, 0.78f, 0.1f) : Color.white;
        tmp.outlineWidth = 0.25f;
        tmp.outlineColor = Color.black;

        popup._tmp = tmp;
        popup._startColor = tmp.color;
    }

    private void Update()
    {
        _elapsed += Time.deltaTime;
        transform.Translate(Vector3.up * 2.2f * Time.deltaTime, Space.World);

        if (_cam != null)
            transform.rotation = _cam.transform.rotation;

        if (_tmp != null)
        {
            float alpha = 1f - Mathf.Clamp01(_elapsed / _duration);
            _tmp.color = new Color(_startColor.r, _startColor.g, _startColor.b, alpha);
        }

        if (_elapsed >= _duration)
            Destroy(gameObject);
    }
}
