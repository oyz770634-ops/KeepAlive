using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    [CreateAssetMenu(fileName = "NewRangedWeapon", menuName = "GameConfig/Battle/Item/Weapon/Ranged Weapon")]
    public class RangedWeaponConfigSO : WeaponItemConfigSO
    {
        [Header("枪械专属属性")]
        public AmmoType RequiredAmmoType; // 这把枪吃什么口径的子弹
        public int MaxAmmo = 30;          // 弹匣容量
        public float ReloadTime = 2f;     // 换弹时间
        public float Spread = 0f;         // 散布角度


        [Header("弹道参数")]
        public float BulletSpeed = 15f;   // 这把枪打出的子弹初速度


        public GameObject WeaponPrefab;   // 枪械模型预制体
        public GameObject BulletPrefab;   // 发射的子弹预制体（供对象池使用）

        private void OnValidate() { Type = ItemType.Weapon; }
    }
}