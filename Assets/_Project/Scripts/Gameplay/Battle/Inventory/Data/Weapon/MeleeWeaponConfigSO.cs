using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    [CreateAssetMenu(fileName = "NewMeleeWeapon", menuName = "GameConfig/Battle/Item/Weapon/Melee Weapon")]
    public class MeleeWeaponConfigSO : WeaponItemConfigSO
    {
        [Header("近战专属属性")]
        public float AttackRange = 1.5f; // 攻击半径
        public float KnockbackForce = 2f; // 击退力度
        public GameObject WeaponPrefab; // 近战武器的模型预制体

        private void OnValidate() { Type = ItemType.Weapon; }
    }
}