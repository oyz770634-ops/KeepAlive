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
    public class WeaponController : MonoBehaviour
    {
        [SerializeField] private Transform _firePoint;

       
        private WeaponRuntimeData _runtimeData;
        private PlayerInventory _ownerInventory;
        private PlayerRuntimeData _ownerData;   // 持有者状态;
        private IWeaponBehavior _behavior; // 核心：持有具体的策略

        public void Init(ItemInstance weaponInstance, PlayerInventory ownerInventory, PlayerRuntimeData ownerData)
        {
            var config = weaponInstance.Config as WeaponItemConfigSO;
            if (config == null) return;

            // 直接使用实例里携带的 RuntimeData（保留了弹匣里剩余的子弹）
            _runtimeData = weaponInstance.WeaponData;
            _ownerInventory = ownerInventory;
            _ownerData = ownerData;
            _behavior = WeaponBehaviorFactory.CreateBehavior(config);//什么类型的武器就返回什么类型的开火检测逻辑

            // 桥接武器状态 → 全局事件（HUD 等订阅）
            _runtimeData.OnAmmoChanged += HandleAmmoChanged;
            _runtimeData.OnReloadStateChanged += HandleReloadStateChanged;

            // 装备瞬间广播一次，HUD 才能显示初始弹药
            HandleAmmoChanged(_runtimeData.CurrentAmmo, _runtimeData.MaxAmmo);
        }
        private void Update()
        {
            if (_runtimeData == null || _ownerData == null) return;

            // ← 死亡时：取消换弹（只调一次），然后彻底停更
            if (_ownerData.IsDead)
            {
                if (_runtimeData.IsReloading)
                    _runtimeData.CancelReload();
                return;
            }
            //通过查询运行数据轮询判断是否进入换弹逻辑
            if (_runtimeData.IsReloading && Time.time >= _runtimeData.ReloadEndTime)
            {
                HandleFinishReload();
            }
        }
        /// <summary>
        /// 尝试开火
        /// </summary>
        /// <param name="aimDirection"></param>
        public void TryFire(Vector2 aimDirection)
        {
            if (_runtimeData == null || _behavior == null) return;

            // 1. 检查冷却与弹药
            if (!_runtimeData.CanFire(Time.time))
            {
                if (_runtimeData.CurrentAmmo <= 0 && !_runtimeData.IsReloading && _runtimeData.Config is RangedWeaponConfigSO emptyConfig)
                {
                    PlaySfx(emptyConfig.EmptySound);   //  空枪音
                    TryReload();
                }
                return;
            }

            // 2. 扣除弹药/进入冷却
            _runtimeData.ConsumeAmmo(Time.time);

            // 3.构建上下文，将具体操作委托给策略
            var context = new WeaponContext
            {               
                RuntimeData = _runtimeData,
                FirePoint = _firePoint != null ? _firePoint : transform,
                AimDirection = aimDirection,
                Owner = _ownerInventory.gameObject
            };
            // 4. 开火音
            PlaySfx(context.Config != null ? context.Config.FireSound : null);
            _behavior.Fire(context);
        }
        /// <summary>
        /// 尝试换弹
        /// </summary>
        public void TryReload()
        {
            if (_runtimeData.Config is not RangedWeaponConfigSO rangedConfig) return;
            if (_runtimeData.IsReloading || _runtimeData.CurrentAmmo == _runtimeData.MaxAmmo) return;
            if (_ownerInventory == null) return;
            //如果背包数据中指定类型弹药数量不为0
            if (_ownerInventory.GetAmmoCount(rangedConfig.RequiredAmmoType) > 0)
            {
                _runtimeData.StartReload(Time.time, rangedConfig.ReloadTime);
                PlaySfx(rangedConfig.ReloadSound);//换弹音效
                Logger.Info("Weapon", "开始换弹...");
            }
        }
        /// <summary>
        /// 换弹结束
        /// </summary>
        private void HandleFinishReload()
        {
            // 双保险：万一 Update 的检查被绕过（比如未来有人直接调 HandleFinishReload）
            if (_ownerData == null || _ownerData.IsDead) return;
            var rangedConfig = _runtimeData.Config as RangedWeaponConfigSO;
            int needAmmo = _runtimeData.MaxAmmo - _runtimeData.CurrentAmmo;

            // 返回结构体，含"消耗的弹药类型"
            var consumeResult = _ownerInventory.ConsumeAmmo(rangedConfig.RequiredAmmoType, needAmmo);

            // 传给 RuntimeData，记录弹匣里装了什么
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
            if (_runtimeData == null) return;
            _runtimeData.OnAmmoChanged -= HandleAmmoChanged;
            _runtimeData.OnReloadStateChanged -= HandleReloadStateChanged;
        }
    }
}