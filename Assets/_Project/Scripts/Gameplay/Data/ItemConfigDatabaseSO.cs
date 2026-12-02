using System.Collections.Generic;
using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

namespace KeepAlive.Gameplay.Data
{
    /// <summary>物品配置库：ItemId → BaseItemConfigSO，存档还原物品用。</summary>
    [CreateAssetMenu(menuName = "KeepAlive/Item Config Database", fileName = "ItemConfigDatabase")]
    public class ItemConfigDatabaseSO : ScriptableObject
    {
        public List<BaseItemConfigSO> AllItems = new List<BaseItemConfigSO>();

        private Dictionary<int, BaseItemConfigSO> _map;

        public BaseItemConfigSO GetById(int itemId)
        {
            
            if (_map == null)
            {
                _map = new Dictionary<int, BaseItemConfigSO>();
                foreach (var item in AllItems)
                {
                    if (item == null) continue;
                    if (_map.ContainsKey(item.ItemId))
                    {
                        Debug.LogError($"[ItemConfigDatabase] ItemId 重复: {item.ItemId}（{item.name} 与 {_map[item.ItemId].name}）");
                        continue;
                    }
                    _map[item.ItemId] = item;
                }
            }
            return _map.TryGetValue(itemId, out var config) ? config : null;
        }
    }
}