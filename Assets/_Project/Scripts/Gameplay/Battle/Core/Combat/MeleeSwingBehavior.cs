using UnityEngine;
using KeepAlive.Gameplay.Battle.Data.Item;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.Core.Combat
{
    public class MeleeSwingBehavior : IWeaponBehavior
    {
        private readonly Collider2D[] _hits = new Collider2D[10];   // 复用数组，避免每刀 GC
        /// <summary>
        /// 近战开火逻辑
        /// </summary>
        /// <param name="context"></param>
        public void Fire(WeaponContext context)
        {
            if (context.Config is not MeleeWeaponConfigSO meleeConfig) return;

            // 核心：在玩家前方进行圆形范围检测 (简化版，实际可做扇形)
            Vector2 attackCenter = (Vector2)context.FirePoint.position + context.AimDirection * (meleeConfig.AttackRange * 0.5f);

            // 复用物理无GC检测
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(LayerMask.GetMask("Enemy")); // 假设怪物在 Enemy 层

            int count = Physics2D.OverlapCircle(attackCenter, meleeConfig.AttackRange * 0.5f, filter, _hits);

            for (int i = 0; i < count; i++)
            {
                if (!_hits[i].TryGetComponent<IDamageable>(out var target)) continue;

                // 1. 先击退（目标还活着，卡肉才有意义）
                if (meleeConfig.KnockbackForce > 0 && _hits[i].TryGetComponent<Rigidbody2D>(out var rb))
                {
                    Vector2 knockbackDir = (_hits[i].transform.position - context.Owner.transform.position).normalized;
                    rb.AddForce(knockbackDir * meleeConfig.KnockbackForce, ForceMode2D.Impulse);
                }

                // 2. 再结算伤害（致死时 HandleDied 会 StopMove，顺手清掉刚施加的冲量）
                target.TakeDamage(meleeConfig.BaseDamage, context.FirePoint.position);
            }
            Logger.Info("MeleeswingBehavior",$"<color=orange>[近战] 挥砍！命中 {count} 个目标</color>");
        }
    }
}