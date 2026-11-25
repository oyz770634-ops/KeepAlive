using KeepAlive.Core;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.Event;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Core.Combat
{
    public class ProjectileFireBehavior : IWeaponBehavior
    {
        /// <summary>
        /// 枪支开火逻辑
        /// </summary>
        /// <param name="context"></param>
        public void Fire(WeaponContext context)
        {
            if (context.Config is not RangedWeaponConfigSO rangedConfig) return;
            if (rangedConfig.BulletPrefab == null) return;

            Bullet bulletPrefabCache = rangedConfig.BulletPrefab.GetComponent<Bullet>();
            if (bulletPrefabCache == null) return;

            // 发布枪声：范围内敌人会进入追击
            if (rangedConfig.NoiseRadius > 0f)
            {
                EventBus.Publish(new GunshotEvent
                {
                    Position = context.FirePoint.position,
                    Radius = rangedConfig.NoiseRadius
                });
            }          
            // 从弹匣拿弹药类型
            AmmoConfigSO ammo = context.RuntimeData.LoadedAmmoConfig;

            // 合成 BulletData：武器 + 弹药
            float weaponDamage = rangedConfig.BaseDamage;
            float ammoDamage = ammo != null ? ammo.BaseDamage : 0f;
            int pierce = ammo != null ? ammo.PierceCount : 0;

            var bulletData = new BulletData
            {
                Speed = rangedConfig.BulletSpeed,
                Damage = weaponDamage + ammoDamage,        // 武器基础 + 弹药加成
                LifeTime = rangedConfig.BulletLifeTime,     // 来自武器配置
                PierceCount = pierce,                        // 来自弹药
                HitSoundKey = rangedConfig.HitSound,
                BulletSprite = ammo != null ? ammo.BulletSprite : null   // ← 新增
            };

            // 计算散布
            float spreadAngle = Random.Range(-rangedConfig.Spread, rangedConfig.Spread);
            Vector2 finalDir = Quaternion.Euler(0, 0, spreadAngle) * context.AimDirection;

            // 从对象池拿子弹
            Bullet bullet = PoolManager.Instance.Spawn(bulletPrefabCache, 20, 100);
            if (bullet != null)
            {
                bullet.transform.position = context.FirePoint.position;
                bullet.Setup(finalDir, bulletPrefabCache, bulletData);
            }
        }
    }
}