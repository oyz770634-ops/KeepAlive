using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    public abstract class EquipmentConfigSO : BaseItemConfigSO
    {
        [Header("装备通用属性")]
        public float Weight = 1f; // 重量，影响移速

        private void OnValidate() { Type = ItemType.Weapon; }
        // 注意：如果以后有防具，可以单独建 ArmorConfigSO 继承它，并覆盖 OnValidate 里的 Type
    }
}