using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Core.Combat
{
    public class ProjectileFireBehavior : IWeaponBehavior
    {
        public void Fire(WeaponContext context)
        {
            if (context.Config is not RangedWeaponConfigSO rangedConfig) return;
            if (rangedConfig.BulletPrefab == null) return;

            Bullet bulletPrefabCache = rangedConfig.BulletPrefab.GetComponent<Bullet>();
            if (bulletPrefabCache == null) return;

            // 计算散布
            float spreadAngle = Random.Range(-rangedConfig.Spread, rangedConfig.Spread);
            Vector2 finalDir = Quaternion.Euler(0, 0, spreadAngle) * context.AimDirection;

            // 从对象池拿子弹
            Bullet bullet = PoolManager.Instance.Spawn(bulletPrefabCache, 20, 100);
            if (bullet != null)
            {
                bullet.transform.position = context.FirePoint.position;

                var bulletData = new BulletData
                {
                    Speed = rangedConfig.BulletSpeed, // 从武器或子弹SO读
                    Damage = rangedConfig.BaseDamage,
                    LifeTime = 2f,
                    PierceCount = 0
                };
                bullet.Setup(finalDir, bulletPrefabCache, bulletData);
            }
        }
    }
}