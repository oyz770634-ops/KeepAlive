using UnityEngine;
using KeepAlive.Gameplay.Battle.Core.Input;

namespace KeepAlive.Gameplay.Battle.Entities
{
    public enum PlayerState { Idle, Move, Sprint, Crouch, Dead }

    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    public class PlayerController : MonoBehaviour
    {
        [SerializeField] private float _normalSpeed = 5f;
        [SerializeField] private float _sprintMultiplier = 1.5f;
        [SerializeField] private float _crouchMultiplier = 0.5f;
        [SerializeField] private Animator _animator;

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;
        private Vector2 _currentVelocity;
        private PlayerState _currentState = PlayerState.Idle;

        // 依赖抽象，而不是具体的 InputManager
        private IInputProvider _inputProvider;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
        }

        // 外部注入输入源
        public void SetupInput(IInputProvider inputProvider)
        {
            _inputProvider = inputProvider;
        }

        private void Update()
        {
            if (_currentState == PlayerState.Dead || _inputProvider == null) return;

            UpdateStateMachine();
            DriveAnimator();
            HandleSpriteFlip();
        }

        private void FixedUpdate()
        {
            _rb.linearVelocity = _currentVelocity;
        }

        private void UpdateStateMachine()
        {
            Vector2 inputDir = _inputProvider.MoveInput;
            bool isSprinting = _inputProvider.SprintHeld;
            bool isCrouching = _inputProvider.CrouchHeld;

            if (inputDir == Vector2.zero)
                _currentState = isCrouching ? PlayerState.Crouch : PlayerState.Idle;
            else
            {
                if (isCrouching) _currentState = PlayerState.Crouch;
                else if (isSprinting) _currentState = PlayerState.Sprint;
                else _currentState = PlayerState.Move;
            }

            float targetSpeed = _normalSpeed;
            switch (_currentState)
            {
                case PlayerState.Sprint: targetSpeed *= _sprintMultiplier; break;
                case PlayerState.Crouch: targetSpeed *= _crouchMultiplier; break;
                case PlayerState.Idle: targetSpeed = 0f; break;
            }

            _currentVelocity = inputDir.normalized * targetSpeed;
        }

        private void DriveAnimator()
        {
            if (_animator == null) return;
            float animSpeed = (_currentState == PlayerState.Idle) ? 0f : _currentVelocity.magnitude;
            _animator.SetFloat("Speed", animSpeed);
            _animator.SetBool("IsCrouching", _currentState == PlayerState.Crouch);
        }

        private void HandleSpriteFlip()
        {
            Vector2 inputDir = _inputProvider.MoveInput;

            if (inputDir == Vector2.zero)
            {
                // 静止时，根据鼠标屏幕位置计算世界坐标（简化处理，实际联机时要同步翻转状态）
                if (_inputProvider.AimScreenPosition.x > Screen.width / 2f) _spriteRenderer.flipX = false;
                else _spriteRenderer.flipX = true;
            }
            else
            {
                if (inputDir.x > 0.1f) _spriteRenderer.flipX = false;
                else if (inputDir.x < -0.1f) _spriteRenderer.flipX = true;
            }
        }

        public void Die()
        {
            _currentState = PlayerState.Dead;
            _currentVelocity = Vector2.zero;
            _rb.linearVelocity = Vector2.zero;
            if (_animator != null) _animator.SetBool("IsDead", true);
            enabled = false; // 禁用控制
        }
    }
}