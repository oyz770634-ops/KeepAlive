using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    /// <summary>可搜刮容器配置：掉落表 + 刷新间隔</summary>
    [CreateAssetMenu(fileName = "NewLootContainer", menuName = "GameConfig/Battle/Item/Loot Container")]
    public class LootContainerConfigSO : ScriptableObject
    {
        public LootTableSO LootTable;           // 搜索时按此表生成物品
        public float RefreshInterval = 60f;     // 搜索后多久重新有货（秒）；0 = 只搜一次
    }
}