using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Shared
{
  

    /// <summary>服务器广播的一个玩家状态（纯数据）。</summary>
    public struct PlayerSnapshot
    {
        public int PlayerId;
        public Vector2 Position;
        public Vector2 MoveDirection;   // 移动方向（归一化）
        public float Speed;             // 移动速度（0 = Idle）
        public float Health;
        public PlayerState State;
        public float Hunger;           
        public float Thirst;           
        public float Temperature;      
        public bool IsBleeding;         
    }

    public struct EnemySnapshot
    {
        public int EnemyId;
        public Vector2 Position;
        public Vector2 Direction;
        public float Speed;
        public float Health;
        public bool IsDead;
        public int AttackCount;
    }

    public static class NetConstants
    {
        public const float TickInterval = 1f / 30f;
        public const float MoveSpeed = 2f;
        public const float DownedSpeedMultiplier = 0.3f;   // 倒地爬行速度倍率
        public const float ReviveDistance = 1f;            // 救援距离
        public const float ReviveHealthRatio = 0.3f;       // 复活血量比例
    }
}