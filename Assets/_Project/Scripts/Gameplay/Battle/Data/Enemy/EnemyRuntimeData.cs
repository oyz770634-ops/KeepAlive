using System;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data
{
    public class EnemyRuntimeData
    {
        public float CurrentHealth { get; private set; }
        public float MaxHealth { get; private set; }
        public Transform CurrentTarget { get; set; }
        public bool IsDead => CurrentHealth <= 0f;

        // 事件：血量变化、死亡
        public event Action<float, float> OnHealthChanged;
        public event Action OnDied;

        public EnemyRuntimeData(float maxHealth)
        {
            MaxHealth = maxHealth;
            CurrentHealth = maxHealth;
        }
        /// <summary>
        /// 由武器的碰撞体逻辑触发后经过EnemyEntity的TakeDamage最终调用，用于实现扣血和死亡逻辑
        /// 类似与player的死亡，此时调用的是OnDied的Invoke委托方法，后续触发EnemeEntyty的HandleDied，怪物死亡时调用
        /// </summary>
        /// <param name="amount"></param>
        public void TakeDamage(float amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHealth = Math.Max(0, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (CurrentHealth <= 0)
            {
                OnDied?.Invoke();
            }
        }

        // 用于对象池复用时的重置
        public void ResetHealth()
        {
            CurrentHealth = MaxHealth;
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }
    }
}
