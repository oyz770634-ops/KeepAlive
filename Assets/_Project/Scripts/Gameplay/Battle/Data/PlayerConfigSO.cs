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
    }
}