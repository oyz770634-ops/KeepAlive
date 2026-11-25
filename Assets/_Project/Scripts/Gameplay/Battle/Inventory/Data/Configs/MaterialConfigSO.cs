using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    /// <summary>材料物品（木板等）：与消耗品/武器同级的普通物品类型</summary>
    [CreateAssetMenu(fileName = "NewMaterial", menuName = "GameConfig/Battle/Item/Material")]
    public class MaterialConfigSO : BaseItemConfigSO
    {
        private void OnValidate() { Type = ItemType.Material; }
    }
}