using UnityEngine;
using KeepAlive.Gameplay.Battle.Core.Input;
using KeepAlive.Gameplay.Battle.Event;
using EventBus = KeepAlive.Core.EventBus;

namespace KeepAlive.Gameplay.Battle.Entities
{
    public class PlayerCombat : MonoBehaviour
    {
        [Header("武器挂载点")]
        [SerializeField] private Transform _weaponPivot;

        private WeaponController _currentWeapon;
        private IInputProvider _inputProvider;
        private bool _isDead = false;

        public void SetupInput(IInputProvider inputProvider)
        {
            _inputProvider = inputProvider;
        }

        public void SetCurrentWeapon(WeaponController weapon)
        {
            _currentWeapon = weapon;
        }

        private void OnEnable() => EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        private void OnDisable() => EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);

        private void Update()
        {
            if (_isDead || _currentWeapon == null || _inputProvider == null) return;

            HandleAiming();
            HandleShooting();
        }

        private void HandleAiming()
        {
            if (Camera.main == null) return;

            // 将屏幕瞄准坐标转换为世界坐标
            Vector3 mouseScreenPos = _inputProvider.AimScreenPosition;
            mouseScreenPos.z = Mathf.Abs(Camera.main.transform.position.z);
            Vector3 mouseWorldPos = Camera.main.ScreenToWorldPoint(mouseScreenPos);

            Vector2 aimDir = (mouseWorldPos - _weaponPivot.position).normalized;
            float angle = Mathf.Atan2(aimDir.y, aimDir.x) * Mathf.Rad2Deg;

            _weaponPivot.rotation = Quaternion.Euler(0f, 0f, angle);
        }

        private void HandleShooting()
        {
            if (_inputProvider.AttackPressed)
            {
                Vector2 aimDir = _weaponPivot.right;
                _currentWeapon.TryFire(aimDir);
            }
        }

        private void OnPlayerDied(PlayerDiedEvent evt) => _isDead = true;
    }
}