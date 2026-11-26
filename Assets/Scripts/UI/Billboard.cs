using UnityEngine;

/// <summary>
/// Поворачивает мировой объект (текст бафа) лицом к камере.
/// </summary>
public class Billboard : MonoBehaviour
{
    private Camera _cam;

    private void Awake() => _cam = Camera.main;

    private void LateUpdate()
    {
        if (_cam != null)
            transform.rotation = _cam.transform.rotation;
    }
}
