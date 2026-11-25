using System.Collections.Generic;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.System
{
    /// <summary>
    /// 地图随机放置器：开局从放置点中随机选点，生成箱子与木板。
    /// 场景加载完成时执行（玩家生成前）；切场景时生成的箱子随场景销毁，木板回池。
    /// </summary>
    public class MapSpawner : MonoBehaviour
    {
        [Header("配置")]
        [SerializeField] private MapConfigSO _config;      // 本图放置数量

        [Header("放置点")]
        [SerializeField] private Transform _chestPointsRoot;   // 箱子放置点父物体
        [SerializeField] private Transform _itemPointsRoot;    // 物资放置点父物体

        [Header("预制体")]
        [SerializeField] private Searchable _chestPrefab;      // 箱子预制体（Searchable 自带配置）
        [SerializeField] private LootItem _plankPrefab;        // 木板掉落物预制体（LootItem.prefab）
        [SerializeField] private MaterialConfigSO _plankConfig; // 木板物品配置（Plank 资产）

        private void Start()
        {
            SpawnChests();
            SpawnPlanks();
        }

        /// <summary>随机选点生成箱子。上游：Start；下游：Instantiate(Searchable)</summary>
        private void SpawnChests()
        {
            var points = CollectPoints(_chestPointsRoot);
            Shuffle(points);

            int count = Mathf.Min(_config.ChestCount, points.Count);
            for (int i = 0; i < count; i++)
            {
                Instantiate(_chestPrefab, points[i].position, Quaternion.identity);
            }
        }

        /// <summary>随机选点生成木板 LootItem。上游：Start；下游：PoolManager.Spawn / LootItem.Setup</summary>
        private void SpawnPlanks()
        {
            var points = CollectPoints(_itemPointsRoot);
            Shuffle(points);

            int count = Mathf.Min(_config.PlankCount, points.Count);
            for (int i = 0; i < count; i++)
            {
                var loot = PoolManager.Instance.Spawn(_plankPrefab, 5);
                if (loot == null) continue;

                loot.transform.position = points[i].position;
                loot.Setup(_plankConfig, _plankPrefab, 1);
            }
        }

        /// <summary>收集放置点父物体下的所有子物体。上游：SpawnChests/SpawnPlanks；下游：无</summary>
        private List<Transform> CollectPoints(Transform root)
        {
            var list = new List<Transform>();
            if (root == null) return list;

            foreach (var t in root.GetComponentsInChildren<Transform>())
                if (t != root) list.Add(t);
            return list;
        }

        /// <summary>Fisher-Yates 原地洗牌。上游：SpawnChests/SpawnPlanks；下游：无</summary>
        private void Shuffle(List<Transform> list)
        {
            for (int i = 0; i < list.Count; i++)
            {
                int j = Random.Range(i, list.Count);
                (list[i], list[j]) = (list[j], list[i]);
            }
        }
    }
}