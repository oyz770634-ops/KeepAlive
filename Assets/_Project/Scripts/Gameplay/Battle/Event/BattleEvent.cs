using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Entities;

namespace KeepAlive.Gameplay.Battle.Event
{
    /// <summary>
    /// 玩家死亡事件
    /// </summary>
    public struct PlayerDiedEvent : IEvent { }

    /// <summary>
    /// 敌人死亡事件（通知 SpawnSystem 减员）
    /// </summary>
    public struct EnemyDiedEvent : IEvent
    {
        public EnemyEntity Enemy;
    }

    /// <summary>
    /// 玩家状态更新事件（供 HUD 监听）
    /// </summary>
    public struct PlayerStatusChangedEvent : IEvent
    {
        public float CurrentHealth;
        public float MaxHealth;
        public float CurrentHunger;
        public float MaxHunger;
    }

    /// <summary>
    /// 武器弹药变化事件
    /// </summary>
    public struct WeaponAmmoChangedEvent : IEvent
    {
        public int CurrentAmmo;
        public int MaxAmmo;
    }

    /// <summary>
    /// 游戏结束事件（由 BattleManager 发出）
    /// </summary>
    public struct GameOverEvent : IEvent
    {
        public float SurvivalTime; // 存活时间（秒）
    }
}