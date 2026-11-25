using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data
{
    /// <summary>
    /// 玩家的静态配置数据（策划填表用，运行时只读）
    /// </summary>
    [CreateAssetMenu(fileName = "NewPlayerConfig", menuName = "GameConfig/Battle/Player Config")]
    public class PlayerConfigSO : ScriptableObject
    {
        [Header("生存状态")]
        [Tooltip("最大生命值")]
        public float MaxHealth = 100f;

        [Tooltip("最大饥饿值")]
        public float MaxHunger = 100f;

        [Tooltip("每秒饥饿值下降速度")]
        public float HungerDecayRate = 0.5f;

        [Tooltip("饥饿值归零后，每秒扣除的生命值")]
        public float StarvationDamageRate = 2f;

        [Header("移动参数")]
        [Tooltip("正常移动速度")]
        public float BaseMoveSpeed = 5f;

        [Tooltip("冲刺倍率 (按下Shift)")]
        public float SprintMultiplier = 1.5f;

        [Tooltip("潜行倍率 (按下C)")]
        public float CrouchMultiplier = 0.5f;


        [Header("口渴")]
        public float MaxThirst = 100f;        // 口渴上限
        public float ThirstDecayRate = 0.6f;  // 每秒口渴衰减
        public float ThirstDamageRate = 2f;   // 口渴归零后每秒扣血

        [Header("温度")]
        public float InitialTemperature = 100f;   // 出生初始温度
        public float MaxTemperature = 100f;       // 温度上限
        public float TemperatureDecayRate = 0.8f; // 每秒降温（受装备保暖减免）
        public float HypothermiaDamageRate = 3f;  // 失温（温度归零）每秒扣血

        [Header("出血")]
        public float BleedDamageRate = 1.5f;  // 出血时每秒扣血
    }
}