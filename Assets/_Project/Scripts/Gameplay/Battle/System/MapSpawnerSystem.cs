using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.Map;
using KeepAlive.Gameplay.Controllers;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.System
{
    /// <summary>
    /// 地图放置器：按区域点位生成箱子与物资（场景加载时一次）。
    /// </summary>
    public class MapSpawnerSystem : MonoBehaviour
    {
        [Header("预制体")]
        [SerializeField] private Searchable _chestPrefab;        // 箱子预制体
        [SerializeField] private LootItem _lootItemPrefab;       // 通用掉落物预制体（自动换图）

        [Header("默认掉落表")]
        [SerializeField] private LootTableSO _defaultLootTable;  // 区域无 LootTable 时使用

        private void Start()
        {
            // 联机：掉落物只服务器生成（客户端不生成）
            bool isServer = NetworkController.Instance == null
                || !NetworkController.Instance.IsMultiplayer
                || NetworkController.Instance.IsHost;

            var zones = FindObjectsByType<ZoneMarker>(FindObjectsSortMode.None);
            foreach (var zone in zones)
            {
                if (zone.Zone == null) continue;

                SpawnChests(zone);              // 箱子：两边都生成（位置一致）
                if (isServer) SpawnItems(zone); // 掉落物：只服务器
            }
        }

        /// <summary>按区域 ChestPoint 生成箱子。上游：Start；下游：Instantiate</summary>
        private void SpawnChests(ZoneMarker zone)
        {
            if (_chestPrefab == null) return;

            var points = zone.GetSpawnPoints(SpawnPointType.Chest);
            foreach (var p in points)
                Instantiate(_chestPrefab, p.position, Quaternion.identity);
        }

        /// <summary>按区域 ItemPoint 生成物资（区域 LootTable 或默认表）。上游：Start；下游：SpawnLoot</summary>
        private void SpawnItems(ZoneMarker zone)
        {
            var table = zone.Zone.LootTable != null ? zone.Zone.LootTable : _defaultLootTable;
            if (table == null) return;

            var points = zone.GetSpawnPoints(SpawnPointType.Item);
            foreach (var p in points)
            {
                var drops = table.GenerateLoot();
                foreach (var (config, amount) in drops)
                    SpawnLoot(config, amount, p.position);
            }
        }

        private void SpawnLoot(BaseItemConfigSO config, int amount, Vector3 pos)
        {
            // 联机：服务器统一生成 + 广播（客户端不生成）
            if (NetworkController.Instance != null && NetworkController.Instance.IsMultiplayer)
            {
                NetworkController.Instance.SpawnLootServer(config, amount, pos);
                return;
            }

            // 单机：本地生成
            if (PoolManager.Instance == null || _lootItemPrefab == null) return;

            var loot = PoolManager.Instance.Spawn(_lootItemPrefab, 10);
            if (loot == null) return;

            loot.transform.position = pos;
            loot.Setup(config, _lootItemPrefab, amount);
        }
    }
}