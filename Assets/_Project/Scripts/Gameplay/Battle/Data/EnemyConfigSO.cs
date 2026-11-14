using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data
{
    [CreateAssetMenu(fileName = "NewEnemyConfig", menuName = "GameConfig/Battle/Enemy Config")]
    public class EnemyConfigSO : ScriptableObject
    {
        [Header("身份信息")]
        public string EnemyName = "普通僵尸";

        [Header("生存属性")]
        public float MaxHealth = 50f;

        [Header("移动与感知")]
        public float MoveSpeed = 2f;
        public float DetectRange = 10f;

        [Header("战斗属性")]
        public float AttackDamage = 10f;
        public float AttackCooldown = 1.5f;
        public float AttackRange = 1.2f;

        [Header("掉落物品")]
        public LootTableSO LootTable;    // ★ 修改为掉落表
        public LootItem LootItemPrefab;  // 掉落物的通用预制体（保留）
    }
}