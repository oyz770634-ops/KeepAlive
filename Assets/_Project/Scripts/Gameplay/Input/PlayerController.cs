using UnityEngine;

namespace KeepAlive.Gameplay.Controllers
{
    public class PlayerController : MonoBehaviour
    {
        [Header("移动参数")]
        [SerializeField] private float normalSpeed = 5f;
        [SerializeField] private float sprintMultiplier = 1.5f;
        [SerializeField] private float crouchMultiplier = 0.5f;

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;
        private Animator _animator; // 如果你有动画，可以加上

        private Vector2 _currentVelocity;
        private bool _isSprinting;
        private bool _isCrouching;

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _animator = GetComponent<Animator>();
        }

        private void Update()
        {
            // 1. 读取输入
            Vector2 moveInput = InputManager.Instance.MoveInput;

            // 2. 状态判定
            _isSprinting = InputManager.Instance.SprintHeld && moveInput != Vector2.zero;
            _isCrouching = InputManager.Instance.CrouchHeld;

            // 3. 计算速度
            float currentSpeed = normalSpeed;
            if (_isSprinting) currentSpeed *= sprintMultiplier;
            else if (_isCrouching) currentSpeed *= crouchMultiplier;

            _currentVelocity = moveInput.normalized * currentSpeed;

            // 4. 表现层：翻转角色
            HandleSpriteFlip(moveInput);

            // 5. 表现层：更新动画参数（假设你的 Animator 有 Speed 和 IsCrouching 参数）
            if (_animator != null)
            {
                _animator.SetFloat("Speed", _currentVelocity.magnitude);
                _animator.SetBool("IsCrouching", _isCrouching);
            }

            // 6. 操作触发：开火与交互
            if (InputManager.Instance.AttackPressed)
            {
                HandleAttack();
            }

            if (InputManager.Instance.InteractPressed)
            {
                HandleInteract();
            }
        }

        private void FixedUpdate()
        {
            // ★ 物理移动必须在 FixedUpdate 中执行
            _rb.linearVelocity = _currentVelocity;
        }

        private void HandleSpriteFlip(Vector2 moveInput)
        {
            if (moveInput.x > 0.1f) _spriteRenderer.flipX = false;
            else if (moveInput.x < -0.1f) _spriteRenderer.flipX = true;
        }

        private void HandleAttack()
        {
            // TODO: 播放开火动画、生成子弹
            Debug.Log("玩家开火！");
        }

        private void HandleInteract()
        {
            // TODO: 检测周围是否有可交互物品（如箱子、物资）
            Debug.Log("玩家交互！");
        }
    }
}