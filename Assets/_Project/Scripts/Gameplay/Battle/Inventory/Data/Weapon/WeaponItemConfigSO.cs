using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    /// <summary>
    /// 近战和远程共有的属性
    /// </summary>
    public abstract class WeaponItemConfigSO : EquipmentConfigSO
    {
        [Header("武器通用属性")]
        public float BaseDamage = 25f;
        public float AttackRate = 0.5f; // 攻击间隔（秒）

        [Header("音效（Addressables key，留空则跳过）")]
        public string FireSound;        // 开火 / 挥砍
    }
}