using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerShooter))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 10f;
    public float xMin = -4.5f;
    public float xMax = 4.5f;

    private float _targetX;
    private Camera _cam;
    private CharacterAnimator[] _charAnims;
    private Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);

    private void Awake()
    {
        _cam = Camera.main;
        _charAnims = GetComponentsInChildren<CharacterAnimator>(true);
        _targetX = transform.position.x;
    }

    private void Update()
    {
        if (GameManager.Instance != null && GameManager.Instance.CurrentState != GameManager.GameState.Playing)
            return;

        HandleInput();
        MovePlayer();
    }

    private void HandleInput()
    {
        // Не перехватываем клики по UI (магазин, пауза, оружие, дебаг)
        bool overUI = UnityEngine.EventSystems.EventSystem.current != null
                      && UnityEngine.EventSystems.EventSystem.current.IsPointerOverGameObject();

        // --- Мышь / Тач (New Input System) ---
        if (!overUI && Pointer.current != null && Pointer.current.press.isPressed)
        {
            Vector2 screenPos = Pointer.current.position.ReadValue();
            if (_cam != null)
            {
                Ray ray = _cam.ScreenPointToRay(screenPos);
                if (_groundPlane.Raycast(ray, out float enter))
                {
                    Vector3 hitPoint = ray.GetPoint(enter);
                    _targetX = hitPoint.x;
                }
            }
        }

        // --- Клавиатура (A/D, Стрелки) ---
        if (Keyboard.current != null)
        {
            float h = 0f;
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed) h -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed) h += 1f;

            if (Mathf.Abs(h) > 0.01f)
                _targetX = transform.position.x + h * moveSpeed * Time.deltaTime;
        }

        _targetX = Mathf.Clamp(_targetX, xMin, xMax);
    }

    private void MovePlayer()
    {
        float newX = Mathf.MoveTowards(transform.position.x, _targetX, moveSpeed * Time.deltaTime);
        bool isMoving = Mathf.Abs(newX - transform.position.x) > 0.005f;
        transform.position = new Vector3(newX, transform.position.y, transform.position.z);

        if (_charAnims != null)
        {
            foreach (var anim in _charAnims)
            {
                if (anim != null && anim.gameObject.activeInHierarchy)
                {
                    anim.SetRunSpeed(1.1f);
                    anim.SetRunning(isMoving);
                }
            }
        }
    }
}
