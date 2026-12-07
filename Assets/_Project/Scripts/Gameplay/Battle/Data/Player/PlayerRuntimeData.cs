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

        /// <summary>当前口渴值。修改：ConsumeThirst/AddThirst；读取：SurvivalSystem/HUD</summary>
        public float CurrentThirst { get; private set; }
        /// <summary>口渴上限。来源：PlayerConfigSO.MaxThirst</summary>
        public float MaxThirst { get; private set; }

        /// <summary>当前温度（0~Max）。修改：ModifyTemperature；读取：SurvivalSystem</summary>
        public float Temperature { get; private set; }
        /// <summary>温度上限。来源：PlayerConfigSO.MaxTemperature</summary>
        public float MaxTemperature { get; private set; }

        /// <summary>是否处于出血状态。修改：StartBleeding/StopBleeding；读取：SurvivalSystem/HUD</summary>
        public bool IsBleeding { get; private set; }

        public bool IsDead => CurrentState == PlayerState.Dead;

        /// <summary>是否倒地。</summary>
        public bool IsDowned => CurrentState == PlayerState.Downed;

        // ── 空间与装备状态 ──
        public Vector2 Position { get; set; } // 存档同步用
        public int CurrentWeaponId { get; set; } // 当前手持武器ID

        // 当前玩家状态
        public PlayerState CurrentState { get; private set; } = PlayerState.Idle;

        public PlayerRuntimeData(PlayerConfigSO config, int playerId = -1)
        {
            PlayerId = playerId;
            MaxHealth = config.MaxHealth;
            CurrentHealth = MaxHealth;

            MaxHunger = config.MaxHunger;
            CurrentHunger = MaxHunger;

            MaxThirst = config.MaxThirst;
            CurrentThirst = MaxThirst;

            MaxTemperature = config.MaxTemperature;
            Temperature = config.InitialTemperature;

            Position = Vector2.zero;
        }

        // ── 事件驱动（解耦）──

        /// <summary>
        /// 新增：状态改变事件（通知动画、UI、甚至后续的网络层）
        /// </summary>
        public event Action<PlayerState> OnStateChanged;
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

        /// <summary>口渴变化事件(当前, 上限)。发布：本类；订阅：PlayerStatus → BroadcastStatus</summary>
        public event Action<float, float> OnThirstChanged;

        /// <summary>温度变化事件(当前值)。发布：本类；订阅：PlayerStatus → BroadcastStatus</summary>
        public event Action<float> OnTemperatureChanged;

        /// <summary>出血状态变化事件。发布：本类；订阅：PlayerStatus → BroadcastStatus</summary>
        public event Action<bool> OnBleedingChanged;

        // ── 核心安全修改接口 ──

        /// <summary>
        /// 安全的状态切换接口
        /// </summary>
        /// <param name="newState"></param>
        public void SetState(PlayerState newState)
        {
            if (IsDead) return;
            if (CurrentState == PlayerState.Downed && newState != PlayerState.Dead) return;   // ← 新增：倒地时只允许 Dead
            if (CurrentState == newState) return;

            CurrentState = newState;
            OnStateChanged?.Invoke(CurrentState);
        }

        /// <summary>造成伤害。上游：单机 IDamageable / 联机服务器 ApplyDamage；下游：OnHealthChanged/OnDied</summary>
        public void TakeDamage(float amount)
        {
            if (IsDead || IsDowned || amount <= 0) return;   // 死亡/倒地不再扣血

            CurrentHealth = Mathf.Max(0, CurrentHealth - amount);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);

            if (CurrentHealth <= 0)
                OnDied?.Invoke();   // 不设 State（单机 HandleDied 设 Dead / 联机 HandleDeathState 设 Downed）
        }
        /// <summary>
        /// 治疗，增加生命值
        /// </summary>
        /// <param name="amount"></param>
        public void Heal(float amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHealth = Mathf.Min(MaxHealth, CurrentHealth + amount);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }
        /// <summary>
        /// 消耗饥饿值，减少饥饿值
        /// </summary>
        /// <param name="amount"></param>
        public void ConsumeHunger(float amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHunger = Mathf.Max(0, CurrentHunger - amount);
            OnHungerChanged?.Invoke(CurrentHunger, MaxHunger);
        }
        /// <summary>
        /// 增加饥饿值，比如进食恢复
        /// </summary>
        /// <param name="amount"></param>
        public void AddHunger(float amount)
        {
            if (IsDead || amount <= 0) return;

            CurrentHunger = Mathf.Min(MaxHunger, CurrentHunger + amount);
            OnHungerChanged?.Invoke(CurrentHunger, MaxHunger);
        }

        /// <summary>
        /// 用于读档恢复状态
        /// </summary>
        /// <summary>用于读档恢复状态</summary>
        public void LoadState(float health, float hunger, float thirst, float temperature, bool bleeding, Vector2 pos)
        {
            CurrentHealth = Mathf.Clamp(health, 0, MaxHealth);
            CurrentHunger = Mathf.Clamp(hunger, 0, MaxHunger);
            CurrentThirst = Mathf.Clamp(thirst, 0, MaxThirst);
            Temperature = Mathf.Clamp(temperature, 0, MaxTemperature);
            IsBleeding = bleeding;
            Position = pos;

            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
            OnHungerChanged?.Invoke(CurrentHunger, MaxHunger);
            OnThirstChanged?.Invoke(CurrentThirst, MaxThirst);
            OnTemperatureChanged?.Invoke(Temperature);
            OnBleedingChanged?.Invoke(IsBleeding);
        }

        /// <summary>扣除口渴。上游：SurvivalSystem.ApplyDecays；下游：OnThirstChanged 事件</summary>
        public void ConsumeThirst(float amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentThirst = Mathf.Max(0, CurrentThirst - amount);
            OnThirstChanged?.Invoke(CurrentThirst, MaxThirst);
        }

        /// <summary>恢复口渴。上游：PlayerItemUser（喝水）；下游：OnThirstChanged 事件</summary>
        public void AddThirst(float amount)
        {
            if (IsDead || amount <= 0) return;
            CurrentThirst = Mathf.Min(MaxThirst, CurrentThirst + amount);
            OnThirstChanged?.Invoke(CurrentThirst, MaxThirst);
        }

        /// <summary>调整温度（正加负减，夹在 0~Max）。上游：SurvivalSystem.ApplyDecays；下游：OnTemperatureChanged 事件</summary>
        public void ModifyTemperature(float delta)
        {
            if (IsDead || delta == 0f) return;
            float next = Mathf.Clamp(Temperature + delta, 0f, MaxTemperature);
            if (Mathf.Approximately(next, Temperature)) return;
            Temperature = next;
            OnTemperatureChanged?.Invoke(Temperature);
        }

        /// <summary>进入出血。上游：EnemyEntity.TryAttack（命中判定）；下游：OnBleedingChanged 事件</summary>
        public void StartBleeding()
        {
            if (IsDead || IsBleeding) return;
            IsBleeding = true;
            OnBleedingChanged?.Invoke(true);
        }

        /// <summary>停止出血。上游：PlayerItemUser（绷带）；下游：OnBleedingChanged 事件</summary>
        public void StopBleeding()
        {
            if (!IsBleeding) return;
            IsBleeding = false;
            OnBleedingChanged?.Invoke(false);
        }


        //--------------------  联机相关  ---------------------//


        /// <summary>同步血量（只更新值 + 发事件，不触发死亡判定）。上游：PlayerStatus.SyncHealth。</summary>
        public void SetHealthForSync(float health)
        {
            CurrentHealth = Mathf.Clamp(health, 0f, MaxHealth);
            OnHealthChanged?.Invoke(CurrentHealth, MaxHealth);
        }

        /// <summary>同步状态（不触发死亡判定）。上游：客户端镜像同步。</summary>
        public void SetStateForSync(PlayerState state)
        {
            CurrentState = state;
            OnStateChanged?.Invoke(CurrentState);
        }

        /// <summary>同步位置（只更新值，不移动 transform）。上游：客户端镜像同步。</summary>
        public void SetPositionForSync(Vector2 pos)
        {
            Position = pos;
        }

        /// <summary>同步生存属性（只改值 + 发事件，不触发死亡）。上游：PlayerStatus.SyncSurvival。</summary>
        public void SetSurvivalForSync(float hunger, float thirst, float temperature, bool bleeding)
        {
            CurrentHunger = Mathf.Clamp(hunger, 0f, MaxHunger);
            CurrentThirst = Mathf.Clamp(thirst, 0f, MaxThirst);
            Temperature = Mathf.Clamp(temperature, 0f, MaxTemperature);
            IsBleeding = bleeding;

            OnHungerChanged?.Invoke(CurrentHunger, MaxHunger);
            OnThirstChanged?.Invoke(CurrentThirst, MaxThirst);
            OnTemperatureChanged?.Invoke(Temperature);
            OnBleedingChanged?.Invoke(IsBleeding);
        }
    }
}