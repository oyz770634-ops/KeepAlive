using UnityEngine;
using KeepAlive.Core;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Battle.Core.AI; // ★ 引用 Brain

namespace KeepAlive.Gameplay.Battle.Entities
{
    public class EnemyEntity : MonoBehaviour, IDamageable, IPoolable
    {
        [SerializeField] private EnemyConfigSO _config;

        private EnemyRuntimeData _runtimeData;
        private Rigidbody2D _rb;
        private EnemyBrain _brain; // ★ 引用大脑

        private float _nextAttackTime; // 攻击冷却只跟身体有关

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            // 获取大脑组件（需在预制体上挂载 EnemyBrain 脚本）
            _brain = GetComponent<EnemyBrain>();
        }

        private void OnEnable() // 改用 OnEnable，配合对象池
        {
            if (_config == null) return;

            if (_runtimeData == null)
            {
                _runtimeData = new EnemyRuntimeData(_config.MaxHealth);
                _runtimeData.OnDied += HandleDied;
            }
            else
            {
                _runtimeData.ResetHealth();
            }

            // 初始化大脑
            if (_brain != null)
            {
                _brain.Init(this, _config);
            }
        }

        private void OnDisable()
        {
            StopMove();
        }

        private void OnDestroy()
        {
            if (_runtimeData != null)
                _runtimeData.OnDied -= HandleDied;
        }

        // ── 提供给大脑调用的身体接口 ──

        public void Move(Vector2 direction)
        {
            if (_runtimeData == null || _runtimeData.IsDead) return;
            _rb.linearVelocity = direction * _config.MoveSpeed;
            // 这里可以加动画控制，比如 _animator.SetBool("IsWalking", true);
        }

        public void StopMove()
        {
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            // 这里可以加动画控制，比如 _animator.SetBool("IsWalking", false);
        }

        public void TryAttack(Transform target)
        {
            if (_runtimeData == null || _runtimeData.IsDead) return;
            if (Time.time < _nextAttackTime) return;

            _nextAttackTime = Time.time + _config.AttackCooldown;

            if (target.TryGetComponent<PlayerStatus>(out var playerStatus))
            {
                playerStatus.TakeDamage(_config.AttackDamage, transform.position);
            }
        }

        // ── IDamageable 接口实现 ──
        public void TakeDamage(float damage, Vector2 hitPoint)
        {
            if (_runtimeData == null || _runtimeData.IsDead) return;
            _runtimeData.TakeDamage(damage);
        }

        private void HandleDied()
        {
            // 1. 生成掉落物 (第一步的代码)
            if (_config.LootTable != null && _config.LootItemPrefab != null)
            {
                var drops = _config.LootTable.GenerateLoot();
                foreach (var drop in drops)
                {
                    LootItem loot = PoolManager.Instance.Spawn(_config.LootItemPrefab, 5);
                    if (loot != null)
                    {
                        Vector3 randomOffset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
                        loot.transform.position = transform.position + randomOffset;
                        loot.Setup(drop.config, _config.LootItemPrefab, drop.amount);
                    }
                }
            }

            // 2. 发出死亡事件让 SpawnSystem 清理自己
            EventBus.Publish(new EnemyDiedEvent { Enemy = this });
        }

        // ── IPoolable ──
        public void OnCreate() { }
        public void OnSpawn()
        {
            _nextAttackTime = 0f;
        }
        public void OnDespawn()
        {
            StopMove();
        }
    }
}