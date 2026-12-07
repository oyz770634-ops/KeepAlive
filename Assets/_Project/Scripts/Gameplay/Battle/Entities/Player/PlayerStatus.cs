using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Battle.System;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Save;
using System;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 持有 RuntimeData，管生命/饥饿/死亡
    /// </summary>
    [RequireComponent(typeof(PlayerController))] // 确保有控制脚本
    public class PlayerStatus : MonoBehaviour, IDamageable, ISaveable
    {
        [Header("配置")]
        [SerializeField] private PlayerConfigSO _config; // 拖入你创建的玩家配置资产
        private PlayerInventory _inventory;        // 背包引用（读装备保暖值）
        public PlayerConfigSO Config => _config; // 暴露给 Controller 使用
        private PlayerRuntimeData _runtimeData;
        private bool _isDead = false;

        public PlayerRuntimeData Data => _runtimeData;

        private SurvivalSystem _survivalSystem;   // 生存规则系统（衰减/出血由它执行）
        private float _temperatureResistance;      // 缓存的总保暖减免（0~1）

        private void Awake()
        {
            if (_config == null)
            {
                Logger.Error("PlayerStatus", "[PlayerStatus] 未配置 PlayerConfigSO！");
                return;
            }

            
            // 实例化运行时数据
            _runtimeData = new PlayerRuntimeData(_config, playerId: 1);
            _survivalSystem = new SurvivalSystem(_runtimeData, _config);
            _inventory = GetComponent<PlayerInventory>();
           

            // 监听数据内部的事件
            _runtimeData.OnThirstChanged += HandleThirstChanged;
            _runtimeData.OnTemperatureChanged += HandleTemperatureChanged;
            _runtimeData.OnBleedingChanged += HandleBleedingChanged;
            _runtimeData.OnHealthChanged += HandleHealthChanged;
            _runtimeData.OnHungerChanged += HandleHungerChanged;
            _runtimeData.OnDied += HandleDied;
            if (_inventory != null)
            {
                _inventory.OnSlotChanged += HandleSlotChanged;
                RefreshTemperatureResistance();
            }
        }

        private void Start()
        {
            // 首次通知 UI 刷新
            BroadcastStatus();
        }

        private void Update()
        {
            if (_isDead || _runtimeData == null) return;

            _runtimeData.Position = transform.position;

            // 联机：服务器跑生存系统（客户端不跑，避免覆盖服务器值）
            if (NetworkController.Instance != null && NetworkController.Instance.IsMultiplayer)
                return;

            if (_survivalSystem != null)
            {
                _survivalSystem.TemperatureResistance = _temperatureResistance;
                _survivalSystem.Tick(Time.deltaTime);
            }
        }


        // ── IDamageable 接口实现（受到伤害） ──
        public void TakeDamage(float damage, Vector2 hitPoint)
        {
            if (_isDead) return;
            _runtimeData.TakeDamage(damage);
        }

        // ── ISaveable  接口实现（存储） ──
        public string SaveKey => "PlayerStatus";
        public void Capture(SaveData data)
        {
            if (Data == null) return;

            data.Player = new PlayerSaveData
            {
                PosX = transform.position.x,
                PosY = transform.position.y,
                Health = Data.CurrentHealth,
                Hunger = Data.CurrentHunger,
                Thirst = Data.CurrentThirst,
                Temperature = Data.Temperature,
                IsBleeding = Data.IsBleeding,
            };
        }
        public void Restore(SaveData data)
        {
            if (data?.Player == null || Data == null) return;

            Data.LoadState(
                data.Player.Health,
                data.Player.Hunger,
                data.Player.Thirst,
                data.Player.Temperature,
                data.Player.IsBleeding,
                new Vector2(data.Player.PosX, data.Player.PosY));

            transform.position = new Vector3(data.Player.PosX, data.Player.PosY, transform.position.z);
        }
        // ── 内部状态同步 ──
        private void HandleHealthChanged(float current, float max) => BroadcastStatus();
        private void HandleHungerChanged(float current, float max) => BroadcastStatus();

        private void BroadcastStatus()
        {
            EventBus.Publish(new PlayerStatusChangedEvent
            {
                CurrentHealth = _runtimeData.CurrentHealth,
                MaxHealth = _runtimeData.MaxHealth,
                CurrentHunger = _runtimeData.CurrentHunger,
                MaxHunger = _runtimeData.MaxHunger,
                CurrentThirst = _runtimeData.CurrentThirst,
                MaxThirst = _runtimeData.MaxThirst,
                Temperature = _runtimeData.Temperature,
                IsBleeding = _runtimeData.IsBleeding
            });
        }
        /// <summary>玩家死亡后触发。上游：PlayerRuntimeData.OnDied；下游：PlayerController.Die + PlayerDiedEvent</summary>
        private void HandleDied()
        {
            _isDead = true;
            Logger.Info("[PlayerStatus]", " 玩家死亡！");

            _runtimeData.SetStateForSync(PlayerState.Dead);   // 单机设 Dead（IsDead 依赖）

            GetComponent<PlayerController>()?.Die();
            GetComponent<PlayerCombat>().enabled = false;

            EventBus.Publish(new PlayerDiedEvent());
        }

        /// <summary>装备槽变化时刷新保暖值。上游：PlayerInventory.OnSlotChanged；下游：RefreshTemperatureResistance</summary>
        private void HandleSlotChanged(EquipmentSlotType type, ItemInstance item)
        {
            RefreshTemperatureResistance();
        }

        /// <summary>汇总衣服/裤子/护甲保暖减免（取最大值）。上游：HandleSlotChanged/Awake；下游：无</summary>
        private void RefreshTemperatureResistance()
        {
            float max = 0f;
            if (_inventory != null)
            {
                foreach (var type in new[]
                {
                    EquipmentSlotType.Clothes,
                    EquipmentSlotType.Pants,
                    EquipmentSlotType.Armor
                })
                {
                    var item = _inventory.GetSlotItem(type);
                    if (item?.Config is EquipmentConfigSO equip)
                        max = Mathf.Max(max, equip.TemperatureResistance);
                }
            }
            _temperatureResistance = max;
        }

        /// <summary>口渴变化 → 广播 HUD。上游：PlayerRuntimeData.OnThirstChanged；下游：BroadcastStatus</summary>
        private void HandleThirstChanged(float current, float max) => BroadcastStatus();

        /// <summary>温度变化 → 广播 HUD。上游：PlayerRuntimeData.OnTemperatureChanged；下游：BroadcastStatus</summary>
        private void HandleTemperatureChanged(float temp) => BroadcastStatus();

        /// <summary>出血变化 → 广播 HUD。上游：PlayerRuntimeData.OnBleedingChanged；下游：BroadcastStatus</summary>
        private void HandleBleedingChanged(bool bleeding) => BroadcastStatus();

        private void OnDestroy()
        {
            if (_runtimeData != null)
            {
                _runtimeData.OnThirstChanged -= HandleThirstChanged;
                _runtimeData.OnTemperatureChanged -= HandleTemperatureChanged;
                _runtimeData.OnBleedingChanged -= HandleBleedingChanged;
                _runtimeData.OnHealthChanged -= HandleHealthChanged;
                _runtimeData.OnHungerChanged -= HandleHungerChanged;
                _runtimeData.OnDied -= HandleDied;
                if (_inventory != null) _inventory.OnSlotChanged -= HandleSlotChanged;
            }

        }

        //--------------------  联机相关  ---------------------//

        /// <summary>同步服务器血量到本地显示（不触发死亡判定）。上游：NetworkController.OnSnapshot。</summary>
        public void SyncHealth(float health)
        {
            if (_runtimeData == null) return;
            _runtimeData.SetHealthForSync(health);
        }

        /// <summary>同步服务器状态（倒地/复活/死亡）。上游：NetworkController.OnSnapshot。</summary>
        public void SyncState(PlayerState state)
        {
            if (_runtimeData == null) return;

            // 倒地：血量保持 0，状态 Downed
            // 复活：状态 Alive
            // 死亡：状态 Dead
            _runtimeData.SetStateForSync(state);
        }

        /// <summary>同步服务器生存属性到本地显示。上游：NetworkController.OnSnapshot。</summary>
        public void SyncSurvival(float hunger, float thirst, float temperature, bool bleeding)
        {
            if (_runtimeData == null) return;
            _runtimeData.SetSurvivalForSync(hunger, thirst, temperature, bleeding);
        }

    }
}