using KeepAlive.Core;
using KeepAlive.Framework.Audio;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Core.Combat;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.Entities
{
    /// <summary>
    /// 武器逻辑组件（常驻玩家身上）：绑定当前武器实例，执行开火/换弹。
    /// 不负责外观——武器外观由角色帧动画承担。
    /// </summary>
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private Transform _firePoint;   // 枪口/发射点（玩家身上的 WeaponPoint）

        private WeaponRuntimeData _runtimeData;
        private PlayerInventory _ownerInventory;
        private PlayerRuntimeData _ownerData;
        private IWeaponBehavior _behavior;

        public bool IsEquipped => _runtimeData != null;
        public WeaponItemConfigSO Config => _runtimeData != null ? _runtimeData.Config : null;

        /// <summary>装备武器：绑定实例数据并创建开火策略。上游：PlayerEquipment；下游：WeaponBehaviorFactory</summary>
        public void Equip(ItemInstance weaponInstance, PlayerInventory ownerInventory, PlayerRuntimeData ownerData)
        {
            if (weaponInstance?.Config is not WeaponItemConfigSO config) return;

            Unequip();   // 先解绑旧武器（含事件退订）

            _runtimeData = weaponInstance.WeaponData;
            _ownerInventory = ownerInventory;
            _ownerData = ownerData;
            _behavior = WeaponBehaviorFactory.CreateBehavior(config);

            _runtimeData.OnAmmoChanged += HandleAmmoChanged;
            _runtimeData.OnReloadStateChanged += HandleReloadStateChanged;

            HandleAmmoChanged(_runtimeData.CurrentAmmo, _runtimeData.MaxAmmo);
        }

        /// <summary>卸下武器：清空绑定并退订事件。上游：PlayerEquipment / Equip；下游：无</summary>
        public void Unequip()
        {
            if (_runtimeData == null) return;

            _runtimeData.OnAmmoChanged -= HandleAmmoChanged;
            _runtimeData.OnReloadStateChanged -= HandleReloadStateChanged;

            _runtimeData = null;
            _behavior = null;
            _ownerInventory = null;
            _ownerData = null;
        }

        private void Update()
        {
            if (_runtimeData == null || _ownerData == null) return;

            if (_ownerData.IsDead)
            {
                if (_runtimeData.IsReloading)
                    _runtimeData.CancelReload();
                return;
            }

            if (_runtimeData.IsReloading && Time.time >= _runtimeData.ReloadEndTime)
            {
                HandleFinishReload();
            }
        }

        /// <summary>尝试开火，成功返回 true。上游：PlayerCombat；下游：WeaponBehavior.Fire</summary>
        public bool TryFire(Vector2 aimDirection)
        {
            if (_runtimeData == null || _behavior == null) return false;

            if (!_runtimeData.CanFire(Time.time))
            {
                if (_runtimeData.CurrentAmmo <= 0 && !_runtimeData.IsReloading &&
                    _runtimeData.Config is RangedWeaponConfigSO emptyConfig)
                {
                    PlaySfx(emptyConfig.EmptySound);
                    TryReload();
                }
                return false;
            }

            _runtimeData.ConsumeAmmo(Time.time);

            var context = new WeaponContext
            {
                RuntimeData = _runtimeData,
                FirePoint = _firePoint != null ? _firePoint : transform,
                AimDirection = aimDirection,
                Owner = _ownerInventory.gameObject
            };

            PlaySfx(context.Config != null ? context.Config.FireSound : null);
            _behavior.Fire(context);
            return true;
        }

        /// <summary>尝试换弹。上游：PlayerCombat / 空枪自动；下游：PlayerInventory.GetAmmoCount</summary>
        public void TryReload()
        {
            if (_runtimeData == null) return;
            if (_runtimeData.Config is not RangedWeaponConfigSO rangedConfig) return;
            if (_runtimeData.IsReloading || _runtimeData.CurrentAmmo == _runtimeData.MaxAmmo) return;
            if (_ownerInventory == null) return;

            if (_ownerInventory.GetAmmoCount(rangedConfig.RequiredAmmoType) > 0)
            {
                _runtimeData.StartReload(Time.time, rangedConfig.ReloadTime);
                PlaySfx(rangedConfig.ReloadSound);
                Logger.Info("Weapon", "开始换弹...");
            }
        }

        private void HandleFinishReload()
        {
            if (_ownerData == null || _ownerData.IsDead) return;
            var rangedConfig = _runtimeData.Config as RangedWeaponConfigSO;
            int needAmmo = _runtimeData.MaxAmmo - _runtimeData.CurrentAmmo;

            var consumeResult = _ownerInventory.ConsumeAmmo(rangedConfig.RequiredAmmoType, needAmmo);

            _runtimeData.FinishReload(consumeResult.ActualConsumed, consumeResult.ConsumedConfig);
            Logger.Info("Weapon", $"换弹完成，装填了 {consumeResult.ActualConsumed} 发 " +
                $"{rangedConfig.RequiredAmmoType}，弹药类型: {consumeResult.ConsumedConfig?.ItemName ?? "无"}");
        }

        private void PlaySfx(string key)
        {
            if (string.IsNullOrEmpty(key)) return;
            if (AudioManager.Instance == null) return;

            Vector3 pos = _firePoint != null ? _firePoint.position : transform.position;
            AudioManager.Instance.Play3DSFX(key, pos);
        }

        private void HandleAmmoChanged(int current, int max)
        {
            EventBus.Publish(new WeaponAmmoChangedEvent { CurrentAmmo = current, MaxAmmo = max });
        }

        private void HandleReloadStateChanged(bool reloading)
        {
            EventBus.Publish(new WeaponReloadStateChangedEvent { IsReloading = reloading });
        }

        private void OnDestroy()
        {
            Unequip();
        }
    }
}