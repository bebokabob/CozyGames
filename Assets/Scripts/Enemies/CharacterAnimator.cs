using UnityEngine;

/// <summary>
/// Управляет анимациями персонажа (игрок или враг).
/// </summary>
[RequireComponent(typeof(Animator))]
public class CharacterAnimator : MonoBehaviour
{
    private Animator _anim;
    private float _runSpeed = 1f;

    private static readonly int IsRunning = Animator.StringToHash("IsRunning");
    private static readonly int IsDead    = Animator.StringToHash("IsDead");
    private static readonly int Attack    = Animator.StringToHash("Attack");

    private void Awake()
    {
        _anim = GetComponent<Animator>();
        _anim.applyRootMotion = false;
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

    public void TriggerDeath()
    {
        if (_anim == null) return;
        _anim.speed = 1f;
        _anim.SetBool(IsDead, true);
    }

    public void TriggerAttack()
    {
        if (_anim != null)
            _anim.SetTrigger(Attack);
    }
}
