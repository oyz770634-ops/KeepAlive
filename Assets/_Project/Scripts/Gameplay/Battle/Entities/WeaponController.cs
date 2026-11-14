using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Core.Combat;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.Entities
{
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private Transform _firePoint;

        private WeaponRuntimeData _runtimeData;
        private PlayerInventory _ownerInventory;
        private IWeaponBehavior _behavior; // ★ 核心：持有具体的策略

        public void Init(ItemInstance weaponInstance, PlayerInventory ownerInventory)
        {
            var config = weaponInstance.Config as WeaponItemConfigSO;
            if (config == null) return;

            // ★ 直接使用实例里携带的 RuntimeData（保留了弹匣里剩余的子弹）
            _runtimeData = weaponInstance.WeaponData;
            _ownerInventory = ownerInventory;

            _behavior = WeaponBehaviorFactory.CreateBehavior(config);
        }
        private void Update()
        {
            if (_runtimeData != null && _runtimeData.IsReloading && Time.time >= _runtimeData.ReloadEndTime)
            {
                HandleFinishReload();
            }
        }

        public void TryFire(Vector2 aimDirection)
        {
            if (_runtimeData == null || _behavior == null) return;

            // 1. 检查冷却与弹药
            if (!_runtimeData.CanFire(Time.time))
            {
                if (_runtimeData.CurrentAmmo <= 0 && !_runtimeData.IsReloading && _runtimeData.Config is RangedWeaponConfigSO)
                {
                    TryReload();
                }
                return;
            }

            // 2. 扣除弹药/进入冷却
            _runtimeData.ConsumeAmmo(Time.time);

            // 3. ★ 构建上下文，将具体操作委托给策略
            var context = new WeaponContext
            {
                Config = _runtimeData.Config,
                RuntimeData = _runtimeData,
                FirePoint = _firePoint != null ? _firePoint : transform,
                AimDirection = aimDirection,
                Owner = _ownerInventory.gameObject
            };

            _behavior.Fire(context);
        }

        public void TryReload()
        {
            if (_runtimeData.Config is not RangedWeaponConfigSO rangedConfig) return;
            if (_runtimeData.IsReloading || _runtimeData.CurrentAmmo == _runtimeData.MaxAmmo) return;
            if (_ownerInventory == null) return;

            if (_ownerInventory.GetAmmoCount(rangedConfig.RequiredAmmoType) > 0)
            {
                _runtimeData.StartReload(Time.time, rangedConfig.ReloadTime);
                Logger.Info("Weapon", "开始换弹...");
            }
        }

        private void HandleFinishReload()
        {
            var rangedConfig = _runtimeData.Config as RangedWeaponConfigSO;
            int needAmmo = _runtimeData.MaxAmmo - _runtimeData.CurrentAmmo;

            // 调用新背包的扣除方法
            int actualGet = _ownerInventory.ConsumeAmmo(rangedConfig.RequiredAmmoType, needAmmo);

            _runtimeData.FinishReload(actualGet);
            Logger.Info("Weapon", $"换弹完成，装填了 {actualGet} 发 {rangedConfig.RequiredAmmoType}");
        }
    }
}