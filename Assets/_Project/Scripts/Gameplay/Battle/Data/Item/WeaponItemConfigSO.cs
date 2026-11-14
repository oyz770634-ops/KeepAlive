using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    // 近战和远程共有的属性
    public abstract class WeaponItemConfigSO : EquipmentConfigSO
    {
        [Header("武器通用属性")]
        public float BaseDamage = 25f;
        public float AttackRate = 0.5f; // 攻击间隔（秒）
    }
}