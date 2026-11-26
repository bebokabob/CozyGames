using UnityEngine;

/// <summary>
/// Управляет анимациями персонажа (игрок с BlendTree-стрейфом или враг).
/// </summary>
[RequireComponent(typeof(Animator))]
public class CharacterAnimator : MonoBehaviour
{
    private Animator _anim;
    private float _runSpeed = 1f;
    private bool _hasMoveX;
    private bool _hasMoveSpeed;

    private static readonly int IsRunning = Animator.StringToHash("IsRunning");
    private static readonly int IsDead    = Animator.StringToHash("IsDead");
    private static readonly int Attack    = Animator.StringToHash("Attack");
    private static readonly int MoveX     = Animator.StringToHash("MoveX");
    private static readonly int MoveSpeed = Animator.StringToHash("MoveSpeed");

    private void Awake()
    {
        _anim = GetComponent<Animator>();
        _anim.applyRootMotion = false;
        CacheParameters();
    }

    private void CacheParameters()
    {
        if (_anim == null) return;
        foreach (var p in _anim.parameters)
        {
            if (p.nameHash == MoveX) _hasMoveX = true;
            else if (p.nameHash == MoveSpeed) _hasMoveSpeed = true;
        }
    }

    public void SetRunSpeed(float speed)
    {
        _runSpeed = Mathf.Max(0.25f, speed);
        if (_anim != null && _anim.GetBool(IsRunning))
            _anim.speed = _runSpeed;
    }

    public void SetRunning(bool running)
    {
        if (_anim == null) return;
        _anim.SetBool(IsRunning, running);
        _anim.speed = running ? _runSpeed : 1f;
    }

    public void SetMoveInput(float moveX, float moveSpeed)
    {
        if (_anim == null) return;
        if (_hasMoveX) _anim.SetFloat(MoveX, moveX);
        if (_hasMoveSpeed) _anim.SetFloat(MoveSpeed, moveSpeed);
        bool moving = moveSpeed > 0.08f;
        _anim.SetBool(IsRunning, moving);
        _anim.speed = moving ? Mathf.Lerp(0.95f, 1.35f, Mathf.Clamp01(moveSpeed)) : 1f;
    }

    public void TriggerDeath()
    {
        if (_anim == null) return;
        _anim.speed = 1f;
        _anim.SetBool(IsDead, true);
    }

    public void ResetDeath()
    {
        if (_anim == null) return;
        _anim.SetBool(IsDead, false);
    }

    public void TriggerAttack()
    {
        if (_anim != null)
            _anim.SetTrigger(Attack);
    }
}
