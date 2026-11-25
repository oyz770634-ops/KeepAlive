using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    /// <summary>
    /// 所有装备的基类
    /// </summary>
    public abstract class EquipmentConfigSO : BaseItemConfigSO
    {
        [Header("装备通用属性")]
        public float Weight = 1f; // 重量，影响移速

        [Header("容器（0 = 非容器）")]
        public int ContainerWidth = 0;    // 该装备自带的格子列数
        public int ContainerHeight = 0;   // 该装备自带的格子行数


        /// <summary>保暖减免比例（0~1），越大降温越慢。读取：PlayerStatus 汇总后写入 SurvivalSystem</summary>
        [Range(0f, 1f)] public float TemperatureResistance = 0f;
        private void OnValidate() { Type = ItemType.Weapon; }
        // 注意：如果以后有防具，可以单独建 ArmorConfigSO 继承它，并覆盖 OnValidate 里的 Type
    }
}