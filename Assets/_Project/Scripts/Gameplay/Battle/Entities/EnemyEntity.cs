using KeepAlive.Core;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Core.AI;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.NetGame.Server;
using System.Collections;
using UnityEngine;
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

        [Header("动画")]
        [SerializeField] private Animator _animator;   // 僵尸 Animator（本物体上的）
        private int _lastDirection;   // 最后朝向：0=Down 1=Up 2=Left 3=Right，静止时保持


        private float _hitStunUntil;

        public bool IsDead => _runtimeData != null && _runtimeData.IsDead;



        // 网络同步用
        public int NetworkId => GetInstanceID();
        public Vector2 NetworkPosition => transform.position;
        public float NetworkHealth => _runtimeData != null ? _runtimeData.CurrentHealth : 0f;
        public float NetworkSpeed => _rb != null ? _rb.linearVelocity.magnitude : 0f;
        public Vector2 NetworkDirection
        {
            get
            {
                Vector3 v = _rb != null ? (Vector3)_rb.linearVelocity : Vector3.zero;
                if (v.sqrMagnitude > 0.0001f) return ((Vector2)v).normalized;

                // 静止：用最后朝向
                return _lastDirection switch
                {
                    1 => Vector2.up,
                    2 => Vector2.left,
                    3 => Vector2.right,
                    _ => Vector2.down,
                };
            }
        }

        /// <summary>攻击计数（每次攻击 +1，供网络同步）。</summary>
        public int AttackCount { get; private set; }

        private void Awake()
        {
            _rb = GetComponent<Rigidbody2D>();

            // 获取大脑组件（需在预制体上挂载 EnemyBrain 脚本）
            _brain = GetComponent<EnemyBrain>();

            _sr = GetComponent<SpriteRenderer>();
            if (_animator == null) _animator = GetComponent<Animator>();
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
            if (_animator != null)
            {
                _animator.SetFloat("Speed", direction.magnitude * _config.MoveSpeed);
                UpdateDirection(direction);
            }
        }

        public void StopMove()
        {
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
            // 这里可以加动画控制，比如 _animator.SetBool("IsWalking", false);
            if (_animator != null) _animator.SetFloat("Speed", 0f);
        }
        /// <summary>4 向方向：按主导轴更新朝向。上游：Move；下游：Animator.SetInteger</summary>
        private void UpdateDirection(Vector2 dir)
        {
            if (dir.sqrMagnitude < 0.0001f) return;

            bool horizontal = Mathf.Abs(dir.x) >= Mathf.Abs(dir.y);
            _animator.SetFloat("MoveX", horizontal ? Mathf.Sign(dir.x) : 0f);
            _animator.SetFloat("MoveY", horizontal ? 0f : Mathf.Sign(dir.y));

            // 记录最后朝向（0=Down 1=Up 2=Left 3=Right），供网络快照用
            _lastDirection = horizontal
                ? (dir.x < 0 ? 2 : 3)   // Left / Right
                : (dir.y < 0 ? 0 : 1);  // Down / Up
        }
        public void TryAttack(Transform target)
        {
            if (target == null) return;
            if (_runtimeData == null || _runtimeData.IsDead) return;
            if (Time.time < _nextAttackTime) return;

            _nextAttackTime = Time.time + _config.AttackCooldown;
            AttackCount++;

            if (_animator != null) _animator.SetTrigger("Attack");

            // 联机：目标是玩家假体 → 走服务器伤害
            if (target.TryGetComponent<ServerPlayerBody>(out var body))
            {
                NetworkController.Instance?.HandleEnemyAttack(body.PlayerId, _config.AttackDamage, _config.BleedChance);
                return;
            }

            // 单机：PlayerStatus 扣血
            if (target.TryGetComponent<PlayerStatus>(out var playerStatus))
            {
                playerStatus.TakeDamage(_config.AttackDamage, transform.position);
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
            if (_animator != null) _animator.SetBool("IsDead", true);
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
            if (_config.LootTable == null) return;

            var drops = _config.LootTable.GenerateLoot();
            if (drops.Count == 0) return;

            // 联机：服务器统一生成 + 广播
            if (NetworkController.Instance != null && NetworkController.Instance.IsMultiplayer)
            {
                foreach (var drop in drops)
                {
                    Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
                    NetworkController.Instance.SpawnLootServer(drop.config, drop.amount, transform.position + offset);
                }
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
            // 池复用：把 Animator 恢复到默认状态（参数归零 + 回到 Idle）
            if (_animator != null)
            {
                _animator.Rebind();
                _animator.Update(0f);
            }
            _lastDirection = 0;
        }
        public void OnDespawn()
        {
            if (_flashCoroutine != null) { StopCoroutine(_flashCoroutine); _flashCoroutine = null; }
            if (_sr != null) _sr.color = Color.white;
            StopMove();
        }





    }
}