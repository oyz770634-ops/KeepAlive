using KeepAlive.Gameplay.Battle.Core.Input;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Event;
using UnityEngine;
using EventBus = KeepAlive.Core.EventBus;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 瞄准 + 开火触发
    /// </summary>
    public class PlayerCombat : MonoBehaviour
    {
        [Header("武器挂载点")]
        [SerializeField] private Transform _weaponPivot;
        private Camera _mainCamera;
        private WeaponController _currentWeapon;
        private IInputProvider _inputProvider;
        private PlayerRuntimeData _runtimeData;   // 替代 _isDead
        private Animator _animator;   // 玩家动画（攻击触发用）
        private void Awake()
        {
            _mainCamera = Camera.main;
            _animator = GetComponentInChildren<Animator>();
        }
        private void Start()
        {
            // 默认：自己从同 GameObject 上拿
            if (_runtimeData == null)
            {
                var status = GetComponent<PlayerStatus>();
                if (status != null) _runtimeData = status.Data;
            }
        }

        public void SetupInput(IInputProvider inputProvider)
        {
            _inputProvider = inputProvider;
        }

        public void SetCurrentWeapon(WeaponController weapon)
        {
            _currentWeapon = weapon;
        }


        private void Update()
        {
            // 死亡/倒地都不处理攻击
            if (_runtimeData == null || _runtimeData.IsDead || _runtimeData.IsDowned) return;
            // 读权威值，不再读 _isDead
            if (_runtimeData == null || _runtimeData.IsDead) return;
            if (_currentWeapon == null || _inputProvider == null) return;
            // 相机可能在场景切换时重建，重新拿一次
            if (_mainCamera == null) _mainCamera = Camera.main;

            // 换弹不受蹲/冲刺状态限制
            if (_inputProvider.ReloadPressed)
                _currentWeapon.TryReload();

            if (CanAim())
                HandleAiming();

            if (CanFire())
                HandleShooting();
        }
        /// <summary>
        /// 武器瞄准控制器
        /// </summary>
        private void HandleAiming()
        {
            if (_mainCamera == null) return;

            Vector3 mouseScreenPos = _inputProvider.AimScreenPosition;
            mouseScreenPos.z = Mathf.Abs(_mainCamera.transform.position.z);
            Vector3 mouseWorldPos = _mainCamera.ScreenToWorldPoint(mouseScreenPos);

            Vector2 aimDir = (mouseWorldPos - _weaponPivot.position).normalized;
            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;
            _weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);

            // 朝左时翻转 Y，防止武器倒挂
            var scale = _weaponPivot.localScale;
            float absY = Mathf.Abs(scale.y);
            scale.y = aimDir.x < 0 ? -absY : absY;
            _weaponPivot.localScale = scale;
        }
        /// <summary>
        /// 武器开火控制器
        /// </summary>
        private void HandleShooting()
        {
            if (_inputProvider.AttackPressed)
            {
                Vector2 aimDir = _weaponPivot.right;
                if(_currentWeapon.TryFire(aimDir))
                    PlayAttackAnim(aimDir);   //  传入瞄准方向 开火成功才播动画（空枪/冷却不播）
            }
        }
        /// <summary>
        /// 现在所有状态都能瞄准；未来 Roll/Hurt 时在这里加
        /// </summary>
        /// <returns></returns>
        private bool CanAim()
        {
           
            return true;
        }
        private bool CanFire()
        {
            return _runtimeData.CurrentState switch
            {
                PlayerState.Dead => false,
                PlayerState.Crouch => true,
                PlayerState.Sprint => true,   // 未来可改为"精度下降"而不是禁止
                _ => true,
            };
        }


        /// <summary>开火时按瞄准方向设置 Blender 参数，保证动画朝向与弹道一致。上游：HandleShooting；下游：Animator.SetFloat/SetTrigger</summary>
        private void PlayAttackAnim(Vector2 aimDir)
        {
            if (_animator == null) return;

            bool horizontal = Mathf.Abs(aimDir.x) >= Mathf.Abs(aimDir.y);
            _animator.SetFloat("AttackX", horizontal ? Mathf.Sign(aimDir.x) : 0f);
            _animator.SetFloat("AttackY", horizontal ? 0f : Mathf.Sign(aimDir.y));

            _animator.SetTrigger(_currentWeapon.Config is RangedWeaponConfigSO
                ? "AttackPistol" : "AttackMelee");
        }
    }
}