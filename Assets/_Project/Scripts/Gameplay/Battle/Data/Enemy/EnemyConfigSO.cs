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
        public float DetectRange = 5f;      // 进入追击的感知距离（视觉/听觉触发）
        public float ChaseExitRange = 15f;  // 追击脱离距离（必须 > DetectRange，防止临界抖动）

        [Header("战斗属性")]
        public float AttackDamage = 10f;
        public float AttackCooldown = 1.5f;
        public float AttackRange = 1.2f;

        [Header("掉落物品")]
        public LootTableSO LootTable;    // 修改为掉落表
        public LootItem LootItemPrefab;  // 掉落物的通用预制体（保留）

        [Header("预制体")]
        public EnemyEntity EnemyPrefab;   // 出生系统与死亡回池都用它

        /// <summary>攻击命中造成出血的概率（0~1）。读取：EnemyEntity.TryAttack</summary>
        [Range(0f, 1f)] public float BleedChance = 0.3f;
    }
}