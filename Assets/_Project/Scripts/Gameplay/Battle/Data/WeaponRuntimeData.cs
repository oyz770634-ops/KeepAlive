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
        public int CurrentAmmo { get; private set; }
        public int MaxAmmo { get; private set; }
        public bool IsReloading { get; private set; }
        public float ReloadEndTime { get; private set; }

        // ── 通用冷却数据 ──
        public float NextFireTime { get; private set; }

        // 事件
        public event Action<int, int> OnAmmoChanged;
        public event Action<bool> OnReloadStateChanged;

        public WeaponRuntimeData(WeaponItemConfigSO config)
        {
            Config = config;

            // 如果是枪械，初始化弹匣
            if (config is RangedWeaponConfigSO rangedConfig)
            {
                MaxAmmo = rangedConfig.MaxAmmo;
                CurrentAmmo = MaxAmmo; // 默认满弹匣（可根据需求改为空）
            }
        }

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

        public void ConsumeAmmo(float currentTime)
        {
            NextFireTime = currentTime + Config.AttackRate;

            if (Config is RangedWeaponConfigSO)
            {
                CurrentAmmo--;
                OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
            }
        }

        public void StartReload(float currentTime, float reloadTime)
        {
            if (Config is not RangedWeaponConfigSO) return;
            if (IsReloading || CurrentAmmo == MaxAmmo) return;

            IsReloading = true;
            ReloadEndTime = currentTime + reloadTime;
            OnReloadStateChanged?.Invoke(true);
        }

        // 换弹完成，传入实际装填的数量
        public void FinishReload(int loadedAmount)
        {
            if (!IsReloading) return;

            IsReloading = false;
            CurrentAmmo = Mathf.Min(CurrentAmmo + loadedAmount, MaxAmmo);

            OnAmmoChanged?.Invoke(CurrentAmmo, MaxAmmo);
            OnReloadStateChanged?.Invoke(false);
        }
    }
}