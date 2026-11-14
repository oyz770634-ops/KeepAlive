using System;
using UnityEngine;
using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Event;

namespace KeepAlive.Gameplay.Battle.Entities
{
    [RequireComponent(typeof(PlayerController))] // 确保有控制脚本
    public class PlayerStatus : MonoBehaviour, IDamageable
    {
        [Header("配置")]
        [SerializeField] private PlayerConfigSO _config; // 拖入你创建的玩家配置资产

        private PlayerRuntimeData _runtimeData;
        private float _hungerTickTimer = 0f;
        private bool _isDead = false;

        public PlayerRuntimeData Data => _runtimeData;

        private void Awake()
        {
            if (_config == null)
            {
                Debug.LogError("[PlayerStatus] 未配置 PlayerConfigSO！");
                return;
            }

            // 实例化运行时数据
            _runtimeData = new PlayerRuntimeData(_config, playerId: 1);

            // 监听数据内部的事件
            _runtimeData.OnHealthChanged += HandleHealthChanged;
            _runtimeData.OnHungerChanged += HandleHungerChanged;
            _runtimeData.OnDied += HandleDied;
        }

        private void Start()
        {
            // 首次通知 UI 刷新
            BroadcastStatus();
        }

        private void Update()
        {
            if (_isDead || _runtimeData == null) return;

            // 饥饿值衰减逻辑 (每 1 秒扣一次，节省性能)
            _hungerTickTimer += Time.deltaTime;
            if (_hungerTickTimer >= 1.0f)
            {
                _hungerTickTimer -= 1.0f;
                _runtimeData.ConsumeHunger(_config.HungerDecayRate);

                // 饥饿值为 0，扣血
                if (_runtimeData.CurrentHunger <= 0)
                {
                    _runtimeData.TakeDamage(_config.StarvationDamageRate);
                }
            }
        }

        // ── IDamageable 接口实现（被怪物咬） ──
        public void TakeDamage(float damage, Vector2 hitPoint)
        {
            if (_isDead) return;
            _runtimeData.TakeDamage(damage);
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
                MaxHunger = _runtimeData.MaxHunger
            });
        }

        private void HandleDied()
        {
            _isDead = true;
            Debug.Log("[PlayerStatus] 玩家死亡！");

            // 禁用移动和战斗组件
            GetComponent<PlayerController>()?.Die();
            GetComponent<PlayerCombat>().enabled = false;

            // 发送全局死亡事件
            EventBus.Publish(new PlayerDiedEvent());
        }

        private void OnDestroy()
        {
            if (_runtimeData != null)
            {
                _runtimeData.OnHealthChanged -= HandleHealthChanged;
                _runtimeData.OnHungerChanged -= HandleHungerChanged;
                _runtimeData.OnDied -= HandleDied;
            }
        }
    }
}