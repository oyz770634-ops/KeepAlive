using KeepAlive.Gameplay.Battle.Data.Item;
using System;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data
{
    public class WeaponRuntimeData
    {
        // 引用的静态配置（可能是近战，也可能是远程）
        public WeaponItemConfigSO Config { get; private set; }

        // ── 远程武器专属数据 ──
        /// <summary>
        /// 当前武器弹药
        /// </summary>
        public int CurrentAmmo { get; private set; }
        /// <summary>
        /// 武器最大弹药上限
        /// </summary>
        public int MaxAmmo { get; private set; }

        /// <summary>
        /// 换子弹的状态标志
        /// </summary>
        public bool IsReloading { get; private set; }
       
        public float ReloadEndTime { get; private set; }


        /// <summary>
        /// 当前弹匣里装的弹药类型。换弹时记录，开火时用它的 BaseDamage / PierceCount。
        /// null 表示弹匣空或未装填。
        /// </summary>
        public AmmoConfigSO LoadedAmmoConfig { get; private set; }

        // ── 通用冷却数据 ──
        public float NextFireTime { get; private set; }

        // 事件
        /// <summary>
        /// 换子弹方法结束后触发
        /// </summary>
        public event Action<int, int> OnAmmoChanged;
        /// <summary>
        /// 换子弹状态变化时触发
        /// </summary>
        public event Action<bool> OnReloadStateChanged;

        public WeaponRuntimeData(WeaponItemConfigSO config)
        {
            Config = config;

            // 如果是枪械，初始化弹匣
            if (config is RangedWeaponConfigSO rangedConfig)
            {
                MaxAmmo = rangedConfig.MaxAmmo;
                CurrentAmmo = 0;   // 改成 0：初始弹匣空，必须换弹才能开火
            }
        }
        /// <summary>
        /// 检查冷却判断是否能开火
        /// </summary>
        /// <param name="currentTime"></param>
        /// <returns></returns>
        public bool CanFire(float currentTime)
        {
            if (currentTime < NextFireTime) return false;

            // 近战随时可以挥，远程看弹匣
            if (Config is RangedWeaponConfigSO)
            {
                return !IsReloading && CurrentAmmo > 0;
            }
            return true;
        }
        /// <summary>
        /// 扣除弹药/进入冷却
        /// </summary>
        /// <param name="currentTime"></param>
        public void ConsumeAmmo(float currentTime)
        {
            NextFireTime = currentTime + Config.AttackRate;

            if (Config is RangedWeaponConfigSO)
            {
                CurrentAmmo--;
                OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
            }
        }
        /// <summary>
        /// 开始换弹
        /// </summary>
        public void StartReload(float currentTime, float reloadTime)
        {
            if (Config is not RangedWeaponConfigSO) return;
            if (IsReloading || CurrentAmmo == MaxAmmo) return;

            IsReloading = true;
            ReloadEndTime = currentTime + reloadTime;
            OnReloadStateChanged?.Invoke(true);
        }

        /// <summary>
        /// 换弹完成，传入实际装填的数量，同时记录弹药类型。
        /// </summary>
        /// <param name="loadedAmount"></param>
        public void FinishReload(int loadedAmount, AmmoConfigSO ammoConfig)
        {
            if (!IsReloading) return;

            IsReloading = false;
            CurrentAmmo = Mathf.Min(CurrentAmmo + loadedAmount, MaxAmmo);
            if (loadedAmount > 0 && ammoConfig != null)
                LoadedAmmoConfig = ammoConfig;
            OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
            OnReloadStateChanged?.Invoke(false);
        }

        /// <summary>
        /// 取消换弹（不装填弹药）。用于死亡、切枪、被打断等场景。
        /// </summary>
        public void CancelReload()
        {
            if (!IsReloading) return;

            IsReloading = false;
            ReloadEndTime = 0f;

            // 通知订阅者（HUD 若订阅了换弹状态，会更新）
            OnReloadStateChanged?.Invoke(false);
        }
    }
}