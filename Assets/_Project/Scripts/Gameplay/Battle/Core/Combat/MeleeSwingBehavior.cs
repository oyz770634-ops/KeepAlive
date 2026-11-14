using UnityEngine;
using KeepAlive.Gameplay.Battle.Data.Item;

namespace KeepAlive.Gameplay.Battle.Core.Combat
{
    public class MeleeSwingBehavior : IWeaponBehavior
    {
        public void Fire(WeaponContext context)
        {
            if (context.Config is not MeleeWeaponConfigSO meleeConfig) return;

            // 核心：在玩家前方进行圆形范围检测 (简化版，实际可做扇形)
            Vector2 attackCenter = (Vector2)context.FirePoint.position + context.AimDirection * (meleeConfig.AttackRange * 0.5f);

            // 复用物理无GC检测
            Collider2D[] hits = new Collider2D[10]; // 实际开发应放到成员变量避免GC
            ContactFilter2D filter = new ContactFilter2D();
            filter.SetLayerMask(LayerMask.GetMask("Enemy")); // 假设怪物在 Enemy 层

            int count = Physics2D.OverlapCircle(attackCenter, meleeConfig.AttackRange * 0.5f, filter, hits);

            for (int i = 0; i < count; i++)
            {
                if (hits[i].TryGetComponent<IDamageable>(out var target))
                {
                    // 刀刀到肉，直接扣血
                    target.TakeDamage(meleeConfig.BaseDamage, context.FirePoint.position);

                    // 击退
                    if (meleeConfig.KnockbackForce > 0 && hits[i].TryGetComponent<Rigidbody2D>(out var rb))
                    {
                        Vector2 knockbackDir = (hits[i].transform.position - context.Owner.transform.position).normalized;
                        rb.AddForce(knockbackDir * meleeConfig.KnockbackForce, ForceMode2D.Impulse);
                    }
                }
            }
            Debug.Log($"<color=orange>[近战] 挥砍！命中 {count} 个目标</color>");
        }
    }
}