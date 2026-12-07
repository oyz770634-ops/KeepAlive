using KeepAlive.Gameplay.Battle.Core.Input;
using KeepAlive.Gameplay.Battle.Data;
using UnityEngine;
using static UnityEngine.CullingGroup;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{    
    /// <summary>
    /// 移动（Idle/Move/Sprint/Crouch/Dead），动画，物理控制
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(SpriteRenderer))]
    [RequireComponent(typeof(PlayerStatus))] // 确保能拿到 Config 和 RuntimeData
    public class PlayerController : MonoBehaviour
    {        
        [SerializeField] private Animator _animator;

        private Rigidbody2D _rb;
        private SpriteRenderer _spriteRenderer;
        private Vector2 _currentVelocity;
        // 核心引用
        private PlayerStatus _playerStatus;
        private PlayerRuntimeData _runtimeData;
        private PlayerConfigSO _config;
        // 依赖抽象，而不是具体的 InputManager
        private IInputProvider _inputProvider;
        private int _lastDirection;   // 最后朝向（0=Down 1=Up 2=Left 3=Right）
        private bool _downed;
        public int LastDirection => _lastDirection;   // 0=Down 1=Up 2=Left 3=Right


        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();
            _spriteRenderer = GetComponent<SpriteRenderer>();
            _playerStatus = GetComponent<PlayerStatus>();
            if (_animator == null) _animator = GetComponentInChildren<Animator>();
          
        }
        private void Start()
        {
            // 从状态组件中获取纯数据，彻底脱离面板配置
            _runtimeData = _playerStatus.Data;
            _config = _playerStatus.Config;
            _runtimeData.OnStateChanged += OnStateChanged;
        }
        // 外部注入输入源
        public void SetupInput(IInputProvider inputProvider)
        {
            _inputProvider = inputProvider;
        }

        private void Update()
        {
            if (_runtimeData == null || _runtimeData.IsDead || _inputProvider == null) return;
            UpdateStateMachine();
            DriveAnimator();
            //HandleSpriteFlip();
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

            // 1. 计算下一个状态。优先级是：蹲伏 > 冲刺 > 移动 > 待机
            PlayerState nextState;
            if (inputDir == Vector2.zero)
                nextState = isCrouching ? PlayerState.Crouch : PlayerState.Idle;
            else
            {
                if (isCrouching) nextState = PlayerState.Crouch;
                else if (isSprinting) nextState = PlayerState.Sprint;
                else nextState = PlayerState.Move;
            }

            // 2. 通知 RuntimeData 更新状态（这会触发 OnStateChanged 事件）
            _runtimeData.SetState(nextState);

            // 3. 根据状态计算速度（读取 SO 数据）
            float targetSpeed = _config.BaseMoveSpeed;
            switch (nextState)
            {
                case PlayerState.Sprint: targetSpeed *= _config.SprintMultiplier; break;
                case PlayerState.Crouch: targetSpeed *= _config.CrouchMultiplier; break;
                case PlayerState.Idle: targetSpeed = 0f; break;
            }
            if (_downed) targetSpeed *= 0.3f;
            _currentVelocity = inputDir.normalized * targetSpeed;
        }

        /// <summary>
        /// Speed 是连续量，需要轮询调用
        /// </summary>
        private void DriveAnimator()
        {
            if (_animator == null) return;

            if (_downed) return;   // 倒地：不再设置 Speed/MoveX → 动画冻结在 Die 最后一帧

            _animator.SetFloat("Speed", _currentVelocity.magnitude);
            UpdateDirection();

        }
        /// <summary>
        /// IsDead/IsCrouching 是离散量,状态改变后才调用而非轮询
        /// </summary>
        /// <param name="state"></param>
        private void OnStateChanged(PlayerState state)
        {
            if (_animator == null) return;

            // 倒地也视为"死亡姿态"（保持 Die 动画）
            _animator.SetBool("IsDead", state == PlayerState.Dead || state == PlayerState.Downed);
            _animator.SetBool("IsCrouching", state == PlayerState.Crouch);
        }

        public void Die()
        {          
            _currentVelocity = Vector2.zero;
            _rb.linearVelocity = Vector2.zero;
            _inputProvider = null;             // 彻底断开输入，连 Update 都不进
            if (_animator != null)
            {
                _animator.SetBool("IsDead", true);

                // 兜底：不依赖 Any State 转换，直接播放对应方向的死亡状态
                string[] dirs = { "Down", "Up", "Left", "Right" };
                string dir = dirs[Mathf.Clamp(_lastDirection, 0, 3)];
                _animator.Play($"Die_{dir}", 0, 0f);

                // 验证用日志：打印实际是否在 Die 状态
                Debug.Log($"[Death] IsDead={_animator.GetBool("IsDead")} state={_animator.GetCurrentAnimatorStateInfo(0).IsName($"Base Layer.Die.Die_{dir}")}");
            }
            // 可以顺便把碰撞体关了，防止尸体挡子弹
            foreach (var col in GetComponents<Collider2D>())
                col.enabled = false;
        }

        /// <summary>设置倒地状态。上游：LocalPlayerSync。</summary>
        public void SetDowned(bool downed)
        {
            _downed = downed;
        }

        /// <summary>4 向方向：移动时按主导轴更新，静止保持最后方向。上游：DriveAnimator；下游：Animator.SetInteger</summary>
        private void UpdateDirection()
        {
            var dir = _currentVelocity;
            if (dir.sqrMagnitude < 0.001f) return;

            bool horizontal = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
            _animator.SetFloat("MoveX", horizontal ? Mathf.Sign(dir.x) : 0f);
            _animator.SetFloat("MoveY", horizontal ? 0f : Mathf.Sign(dir.y));
        }
        private void OnDestroy()
        {
            if (_runtimeData != null)
                _runtimeData.OnStateChanged -= OnStateChanged;
        }
    }
}