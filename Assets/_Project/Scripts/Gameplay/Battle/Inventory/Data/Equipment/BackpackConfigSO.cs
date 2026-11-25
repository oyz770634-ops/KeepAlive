using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    [CreateAssetMenu(fileName = "NewBackpack", menuName = "GameConfig/Battle/Item/Equipment/Backpack")]
    public class BackpackConfigSO : EquipmentConfigSO
    {
        private void OnValidate()
        {
            // 背包不是武器，临时归入 Material；后续给 ItemType 加 Equipment 后改掉
            Type = ItemType.Material;
        }
    }
}