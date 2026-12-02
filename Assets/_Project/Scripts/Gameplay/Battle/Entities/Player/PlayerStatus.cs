using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Battle.System;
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
        /// <summary>
        /// 玩家死亡后触发，由PlayerRuntimeData的OnDied委托触发此方法
        /// 自己维护IsDead?似乎可以通过桥接得到Runtime的，会更优雅？
        /// 死亡后先禁用组件随后发布PlayerDiedEvent事件，将消息传递出去
        /// 此时直接由Battlestate触发并走后续逻辑
        /// </summary>
        private void HandleDied()
        {
            _isDead = true;
            Logger.Info("[PlayerStatus]", " 玩家死亡！");

            // 禁用移动和战斗组件
            GetComponent<PlayerController>()?.Die();
            GetComponent<PlayerCombat>().enabled = false;

            // 发送全局死亡事件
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
    }
}