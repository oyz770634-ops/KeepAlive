using System;
using System.Collections.Generic;
using System.Linq; // 方便查找
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Entities
{
    public class PlayerInventory : MonoBehaviour
    {
        private readonly List<ItemInstance> _items = new List<ItemInstance>();
        public IReadOnlyList<ItemInstance> Items => _items;
        public event Action OnInventoryChanged;

        public bool AddItem(BaseItemConfigSO config, int amount = 1)
        {
            if (config == null || amount <= 0) return false;

            // 1. 尝试寻找已有的同类型物品堆叠
            if (config.MaxStack > 1)
            {
                var existing = _items.FirstOrDefault(i => i.Config == config && i.StackCount < config.MaxStack);
                if (existing != null)
                {
                    existing.AddStack(amount);
                    OnInventoryChanged?.Invoke();
                    return true;
                }
            }

            // 2. 新建一个物品实例放入背包
            _items.Add(new ItemInstance(config, amount));
            OnInventoryChanged?.Invoke();
            return true;
        }

        public bool RemoveItem(ItemInstance item)
        {
            if (_items.Contains(item))
            {
                _items.Remove(item);
                OnInventoryChanged?.Invoke();
                return true;
            }
            return false;
        }

        // ★ 新增：提供给武器调用的辅助方法
        public int GetAmmoCount(AmmoType type)
        {
            int count = 0;
            foreach (var item in _items)
            {
                if (item.Config is AmmoConfigSO ammoConfig && ammoConfig.AmmoType == type)
                {
                    count += item.StackCount;
                }
            }
            return count;
        }

        // ★ 新增：从背包消耗指定口径的子弹，返回实际消耗的数量
        public int ConsumeAmmo(AmmoType type, int amount)
        {
            int need = amount;
            for (int i = _items.Count - 1; i >= 0; i--) // 倒序遍历方便删除
            {
                var item = _items[i];
                if (item.Config is AmmoConfigSO ammoConfig && ammoConfig.AmmoType == type)
                {
                    int consumeFromThis = Mathf.Min(item.StackCount, need);
                    item.RemoveStack(consumeFromThis);
                    need -= consumeFromThis;

                    if (item.StackCount <= 0)
                    {
                        _items.RemoveAt(i);
                    }

                    if (need <= 0) break; // 已经扣够了
                }
            }
            OnInventoryChanged?.Invoke();
            return amount - need; // 返回实际扣除的数量
        }

        // ★ 新增：方便查找，解决 LootItem 的 Find 报错
        public ItemInstance GetItemByConfig(BaseItemConfigSO config)
        {
            return _items.FirstOrDefault(i => i.Config == config);
        }
    }
}