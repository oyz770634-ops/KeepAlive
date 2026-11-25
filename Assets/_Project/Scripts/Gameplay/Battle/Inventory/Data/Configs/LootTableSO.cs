using System;
using System.Collections.Generic;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data.Item
{
    [Serializable]
    public struct LootEntry
    {
        public BaseItemConfigSO ItemConfig; // 掉落的物品配置
        [Range(0f, 1f)]
        public float DropChance;            // 掉落概率 (0~1)
        public int MinAmount;               // 最少数量
        public int MaxAmount;               // 最多数量
    }
    /// <summary>
    /// 掉落表（概率配置）
    /// </summary>
    [CreateAssetMenu(fileName = "NewLootTable", menuName = "GameConfig/Battle/Loot Table")]
    public class LootTableSO : ScriptableObject
    {
        public List<LootEntry> Entries = new List<LootEntry>();

        /// <summary>
        /// 掷骰子，返回本次掉了哪些物品以及数量
        /// </summary>
        public List<(BaseItemConfigSO config, int amount)> GenerateLoot()
        {
            var results = new List<(BaseItemConfigSO, int)>();
            if (Entries == null || Entries.Count == 0) return results;


            foreach (var entry in Entries)
            {
                if (entry.ItemConfig == null) continue;
                if (entry.DropChance <= 0f) continue;// 概率为 0 直接跳过

                // 扔个随机数，小于概率就掉落
                if (UnityEngine.Random.value <= entry.DropChance)
                {
                    // 随机数量 (包含 Max)
                    int min = Mathf.Max(1, entry.MinAmount);
                    int max = Mathf.Max(min, entry.MaxAmount);
                    int amount = UnityEngine.Random.Range(min, max + 1);
                    results.Add((entry.ItemConfig, amount));
                }
            }

            return results;
        }
    }
}