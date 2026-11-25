using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Entities;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Event
{
    /// <summary>
    /// 玩家死亡事件，游戏结束，后续联机模式可能需要进行一定修改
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
        /// <summary>当前口渴</summary>
        public float CurrentThirst;
        /// <summary>口渴上限</summary>
        public float MaxThirst;
        /// <summary>当前温度</summary>
        public float Temperature;
        /// <summary>是否出血</summary>
        public bool IsBleeding;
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
    /// 武器换弹状态变化事件（供 HUD 监听）
    /// </summary>
    public struct WeaponReloadStateChangedEvent : IEvent
    {
        public bool IsReloading;
    }

    /// <summary>
    /// 交互提示变化事件（走近/离开可交互物时发出）
    /// </summary>
    public struct InteractPromptChangedEvent : IEvent
    {
        public string Prompt;
    }
    /// <summary>战斗内短暂提示（如背包已满），HUD 订阅显示</summary>
    public struct GameplayToastEvent : IEvent
    {
        public string Message;
    }
    /// <summary>枪声事件（噪音引怪）。发布：ProjectileFireBehavior；订阅：EnemyBrain</summary>
    public struct GunshotEvent : IEvent
    {
        public Vector2 Position;   // 枪声位置
        public float Radius;       // 噪音半径
    }

    /// <summary>地图通关事件（船交付完成）。发布：Boat；订阅：BattleState（当前→结算，未来→切场景）</summary>
    public struct LevelCompletedEvent : IEvent { }
}