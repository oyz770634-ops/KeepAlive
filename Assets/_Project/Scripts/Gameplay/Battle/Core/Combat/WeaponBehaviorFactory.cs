using KeepAlive.Gameplay.Battle.Data.Item;

namespace KeepAlive.Gameplay.Battle.Core.Combat
{
    /// <summary>
    /// 工厂模式分发开火逻辑最终存储在WeaponController中被调用，上层提供config这里通过config判断具体武器类型
    /// </summary>
    public static class WeaponBehaviorFactory
    {
        public static IWeaponBehavior CreateBehavior(Data.Item.WeaponItemConfigSO config)
        {
            // 根据 SO 的具体类型分发（这里还能加上未来的 Hitscan 或 喷火器）
            return config switch
            {
                MeleeWeaponConfigSO => new MeleeSwingBehavior(),
                RangedWeaponConfigSO => new ProjectileFireBehavior(),
                // 如果以后 RangedWeaponConfigSO 里加了武器子类型枚举：
                // RangedWeaponConfigSO { FireMode: Hitscan } => new HitscanBehavior(),
                _ => null
            };
        }
    }
}