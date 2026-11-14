using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    // 定义弹药口径枚举（后续策划加新口径只需在这里加）
    public enum AmmoType
    {
        None = 0,
        Pistol_9mm = 1,   // 手枪弹
        Rifle_556 = 2,    // 步枪弹
        Shotgun_Shell = 3,// 霰弹
        Arrow = 4         // 弓箭
    }

    [CreateAssetMenu(fileName = "NewAmmoConfig", menuName = "GameConfig/Battle/Item/Ammo")]
    public class AmmoConfigSO : BaseItemConfigSO
    {
        [Header("弹药属性")]
        public AmmoType AmmoType;
        public float BaseDamage = 10f;
        public int PierceCount = 0; // 穿透次数

        private void OnValidate() { Type = ItemType.Ammo; }
    }
}