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
