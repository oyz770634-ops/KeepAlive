using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    /// <summary>衣服：可配置 ContainerWidth/Height 提供口袋，0 = 无容器</summary>
    [CreateAssetMenu(fileName = "NewClothes", menuName = "GameConfig/Battle/Item/Equipment/Clothes")]
    public class ClothesConfigSO : EquipmentConfigSO
    {
        private void OnValidate() { Type = ItemType.Material; }
    }
}