using System;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data
{
    /// <summary>
    /// 玩家运行时状态数据（高频变化，只存状态不发逻辑）
    /// 具备网络同步和存档的潜质
    /// </summary>
    public class PlayerRuntimeData
    {
        // ── 唯一标识 ──
        public int PlayerId { get; private set; } // 联机时由服务器分配

        // ── 生存状态（私有 Set，保证安全性）──
        public float CurrentHealth { get; private set; }
        public float MaxHealth { get; private set; }

        public float CurrentHunger { get; private set; }
        public float MaxHunger { get; private set; }

        public bool IsDead => CurrentHealth <= 0f;

        // ── 空间与装备状态 ──
        public Vector2 Position { get; set; } // 存档同步用
        public int CurrentWeaponId { get; set; } // 当前手持武器ID

        // ── 事件驱动（解耦）──
        /// <summary>
        /// 当血量发生变化时触发 (当前血量, 最大血量)
        /// </summary>
        public event Action<float, float> OnHealthChanged;

        /// <summary>
        /// 当饥饿度发生变化时触发 (当前饥饿, 最大饥饿)
        /// </summary>
        public event Action<float, float> OnHungerChanged;

        /// <summary>
        /// 当玩家死亡时触发
        /// </summary>
        public event Action OnDied;

        public PlayerRuntimeData(PlayerConfigSO config, int playerId = -1)
        {
            PlayerId = playerId;
            MaxHealth = config.MaxHealth;
            CurrentHealth = MaxHealth;

            MaxHunger = config.MaxHunger;
            CurrentHunger = MaxHunger;

            Position = Vector2.zero;
        }

        // ── 核心安全修改接口 ──

        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (CurrentHealth <= 0)
            {
                OnDied?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }

        public void ConsumeHunger(float amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHunger = Mathf.Max(0, CurrentHunger - amount);
            OnHungerChanged?.Invoke(CurrentHunger, MaxHunger);
        }

        public void AddHunger(float amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHunger = Mathf.Min(MaxHunger, CurrentHunger + amount);
            OnHungerChanged?.Invoke(CurrentHunger, MaxHunger);
        }

        /// <summary>
        /// 用于读档恢复状态
        /// </summary>
        public void LoadState(float health, float hunger, Vector2 pos)
        {
            CurrentHealth = Mathf.Clamp(health, 0, MaxHealth);
            CurrentHunger = Mathf.Clamp(hunger, 0, MaxHunger);
            Position = pos;

            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            OnHungerChanged?.Invoke(CurrentHunger, MaxHunger);
        }
    }
}