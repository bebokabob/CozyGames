using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerShooter))]
[RequireComponent(typeof(PlayerHealth))]
public class PlayerController : MonoBehaviour
{
    [Header("Movement")]
    public float moveSpeed = 11.5f;
    public float smoothTime = 0.055f;
    public float xMin = -4.5f;
    public float xMax = 4.5f;

    private float _targetX;
    private float _velocityX;
    private Camera _cam;
    private CharacterAnimator[] _charAnims;
    private HeroRigController[] _heroRigs;
    private PlayerShooter _shooter;
    private Plane _groundPlane = new Plane(Vector3.up, Vector3.zero);

    // Индивидуальные базовые X-позиции бойцов отряда для живого смещения в строю
    private Vector3[] _squadBaseLocalPos;

    private void Awake()
    {
        _cam = Camera.main;
        _charAnims = GetComponentsInChildren<CharacterAnimator>(true);
        _heroRigs = GetComponentsInChildren<HeroRigController>(true);
        _shooter = GetComponent<PlayerShooter>();
        _targetX = transform.position.x;

        if (_shooter != null && _shooter.squadMembers != null)
        {
            _squadBaseLocalPos = new Vector3[_shooter.squadMembers.Length];
            for (int i = 0; i < _shooter.squadMembers.Length; i++)
            {
                if (_shooter.squadMembers[i] != null)
                    _squadBaseLocalPos[i] = _shooter.squadMembers[i].transform.localPosition;
            }
        }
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
                _targetX = transform.position.x + h * moveSpeed * Time.deltaTime * 2.2f;
        }

        _targetX = Mathf.Clamp(_targetX, xMin, xMax);
    }

    private void MovePlayer()
    {
        float prevX = transform.position.x;
        float newX = Mathf.SmoothDamp(prevX, _targetX, ref _velocityX, smoothTime, moveSpeed);
        transform.position = new Vector3(newX, transform.position.y, transform.position.z);

        float normVel = Mathf.Clamp(_velocityX / Mathf.Max(0.1f, moveSpeed * 0.65f), -1f, 1f);
        float speedRatio = Mathf.Abs(normVel);
        if (speedRatio < 0.04f)
        {
            normVel = 0f;
            speedRatio = 0f;
        }

        // Живое отставание-след у бойцов отряда при резком стрейфе командира
        if (_shooter != null && _shooter.squadMembers != null && _squadBaseLocalPos != null)
        {
            for (int i = 0; i < _shooter.squadMembers.Length; i++)
            {
                var m = _shooter.squadMembers[i];
                if (m == null || !m.activeSelf) continue;
                Vector3 desiredLocal = _squadBaseLocalPos[i] + new Vector3(-normVel * (0.14f + i * 0.03f), 0f, -speedRatio * 0.08f);
                m.transform.localPosition = Vector3.Lerp(m.transform.localPosition, desiredLocal, Time.deltaTime * 10f);
            }
        }

        if (_charAnims != null)
        {
            foreach (var anim in _charAnims)
            {
                if (anim != null && anim.gameObject.activeInHierarchy)
                    anim.SetMoveInput(normVel, speedRatio);
            }
        }

        Transform lookTarget = _shooter != null ? _shooter.NearestTarget : null;
        bool spinning = _shooter != null && _shooter.IsActivelyFiring;
        if (_heroRigs != null)
        {
            foreach (var rig in _heroRigs)
            {
                if (rig != null && rig.gameObject.activeInHierarchy)
                    rig.SetMoveState(normVel, lookTarget, spinning);
            }
        }
    }
}
