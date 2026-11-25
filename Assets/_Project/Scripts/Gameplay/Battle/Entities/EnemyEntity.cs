using UnityEngine;
using KeepAlive.Core;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Battle.Core.AI;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Core;
using System.Collections;
using Logger = KeepAlive.Core.Logger; // 引用 Brain

namespace KeepAlive.Gameplay.Battle.Entities
{
    public class EnemyEntity : MonoBehaviour, IDamageable, IPoolable
    {
        [SerializeField] private EnemyConfigSO _config;

        private EnemyRuntimeData _runtimeData;
        private Rigidbody2D _rb;
        private EnemyBrain _brain; // 引用大脑

        private float _nextAttackTime; // 攻击冷却只跟身体有关

        [Header("受击反馈")]
        [SerializeField] private float _knockbackStun = 0.15f;
        [SerializeField] private Color _hitFlashColor = new Color(1f, 0.35f, 0.35f, 1f);
        [SerializeField] private Color _deadColor = new Color(0.45f, 0.45f, 0.45f, 1f);

        private SpriteRenderer _sr;
        private Coroutine _flashCoroutine;//启动StartCoroutine(FlashRoutine());后拿到的句柄
        private float _hitStunUntil;

        public bool IsDead => _runtimeData != null && _runtimeData.IsDead;


        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            // 获取大脑组件（需在预制体上挂载 EnemyBrain 脚本）
            _brain = GetComponent<EnemyBrain>();

            _sr = GetComponent<SpriteRenderer>();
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
            if (Time.time < _hitStunUntil) return;    // ← 硬直中不覆盖击退速度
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
            if (target == null) return;
            if (_runtimeData == null || _runtimeData.IsDead) return;
            if (Time.time < _nextAttackTime) return;

            _nextAttackTime = Time.time + _config.AttackCooldown;

            if (target.TryGetComponent<PlayerStatus>(out var playerStatus))
            {
                playerStatus.TakeDamage(_config.AttackDamage, transform.position);
                // 概率造成出血
                if (_config.BleedChance > 0f && Random.value < _config.BleedChance)
                    playerStatus.Data?.StartBleeding();
            }
        }

        // ── IDamageable 接口实现 ──
        /// <summary>
        /// 由武器碰撞体触发其伤害逻辑，内部调用RuntimeData的TakeDamage逻辑进行数据修改
        /// </summary>
        /// <param name="damage"></param>
        /// <param name="hitPoint"></param>
        public void TakeDamage(float damage, Vector2 hitPoint)
        {
            if (_runtimeData == null || _runtimeData.IsDead) return;
            _hitStunUntil = Time.time + _knockbackStun;
            PlayHitFlash();
            _runtimeData.TakeDamage(damage);
        }
        private void PlayHitFlash()
        {
            if (_sr == null) return;
            if (_flashCoroutine != null) StopCoroutine(_flashCoroutine);
            _flashCoroutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            _sr.color = _hitFlashColor;
            yield return new WaitForSeconds(0.08f);
            if (_sr != null) _sr.color = Color.white;
            _flashCoroutine = null;
        }

        /// <summary>
        /// 由EnmityRuntime死亡时触发，这里实现生成掉落物逻辑
        /// 内部将物品池化后生成，存在叠加
        /// 最后继续向外发布EnmeyDiedEvent事件，监听者为EnemySpawnSystem
        /// </summary>
        private void HandleDied()
        {
            StopMove();   // ← 死亡立即停住物理，避免尸体滑行
            // 视觉：停止闪红并变灰，尸体可辨识
            if (_flashCoroutine != null) { StopCoroutine(_flashCoroutine); _flashCoroutine = null; }
            if (_sr != null) _sr.color = _deadColor;

            // 生成掉落物
            SpawnLoot();

            // 发出死亡事件让 SpawnSystem 清理自己
            EventBus.Publish(new EnemyDiedEvent { Enemy = this });
        }
        /// <summary>
        ///  生成掉落物
        /// </summary>
        private void SpawnLoot()
        {
            if (_config.LootTable == null)
            {
                Logger.Warning("Loot", $"{_config.EnemyName} 未配置 LootTable，跳过掉落");
                return;
            }
            if (_config.LootItemPrefab == null)
            {
                Logger.Warning("Loot", $"{_config.EnemyName} 未配置 LootItemPrefab，跳过掉落");
                return;
            }

            var drops = _config.LootTable.GenerateLoot();
            if (drops.Count == 0)
            {
                Logger.Info("Loot", $"{_config.EnemyName} 本次未掉落（概率未命中）");
                return;
            }

            foreach (var drop in drops)
            {
                if (drop.amount <= 0) continue;

                LootItem loot = PoolManager.Instance.Spawn(_config.LootItemPrefab, 5);
                if (loot == null)
                {
                    Logger.Error("Loot", $"LootItem 从对象池取出失败: {_config.LootItemPrefab.name}");
                    continue;
                }

                Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
                loot.transform.position = transform.position + offset;
                loot.Setup(drop.config, _config.LootItemPrefab, drop.amount);
            }

            Logger.Info("Loot", $"{_config.EnemyName} 掉落 {drops.Count} 件");
        }

        // ── IPoolable ──
        public void OnCreate() { }
        public void OnSpawn()
        {
            _nextAttackTime = 0f;
            _hitStunUntil = 0f;                   
            if (_sr != null) _sr.color = Color.white;   // 池复用恢复颜色
        }
        public void OnDespawn()
        {
            if (_flashCoroutine != null) { StopCoroutine(_flashCoroutine); _flashCoroutine = null; }
            if (_sr != null) _sr.color = Color.white;
            StopMove();
        }
    }
}