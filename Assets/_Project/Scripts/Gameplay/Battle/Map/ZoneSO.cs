using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Map
{
    /// <summary>区域类型：决定刷怪规则</summary>
    public enum ZoneType
    {
        Safe,    // 安全区（不刷怪或极少）
        Danger,  // 危险区
    }

    /// <summary>环境类型：决定音效/光照/氛围</summary>
    public enum EnvironmentType
    {
        Village, // 村庄
        Forest,  // 森林
        Town,    // 城镇
        Indoor,  // 室内
    }

    /// <summary>
    /// 区域配置：一块地图区块的玩法数据。
    /// 资产存放：Assets/_Project/Data/Zones/Zone_XXX.asset
    /// </summary>
    [CreateAssetMenu(menuName = "KeepAlive/Zone Config", fileName = "Zone_")]
    public class ZoneSO : ScriptableObject
    {
        [Header("标识")]
        public string ZoneId;      // village
        public string ZoneName;    // 村庄

        [Header("类型")]
        public ZoneType ZoneType;
        public EnvironmentType Environment;

        [Header("威胁")]
        [Range(0, 3)] public int DangerLevel;      // 危险度 0~3
        public int EnemySpawnCount;                // 该区域同时存在的敌人数上限
        public float EnemySpawnInterval = 20f;     // 刷新间隔（秒）

        [Header("刷怪权重")]
        [Range(0f, 1f)] public float FixedSpawnWeight = 0.7f;    // 定点刷权重
        [Range(0f, 1f)] public float DynamicSpawnWeight = 0.3f;  // 周围动态刷权重
        public float DynamicMinDist = 8f;                        // 动态刷距玩家最小距离
        public float DynamicMaxDist = 16f;                       // 动态刷距玩家最大距离

        [Header("物资")]
        public LootTableSO LootTable;              // 区域专属掉落表（空 = 用默认）
    }
}