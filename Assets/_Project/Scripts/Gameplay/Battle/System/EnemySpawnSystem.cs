using System.Collections;
using System.Collections.Generic;
using KeepAlive.Core;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.System
{
    /// <summary>
    /// 敌人出生系统：持续刷新、避让玩家、死亡减员、延迟回池
    /// </summary>
    public class EnemySpawnSystem : MonoBehaviour
    {
        [Header("敌人配置")]
        [SerializeField] private EnemyConfigSO _enemyConfig;

        [Header("出生点")]
        [SerializeField] private Transform _spawnRoot;              // 子物体即出生点
        [SerializeField] private float _minDistanceFromPlayer = 8f;  // 距玩家最小距离

        [Header("刷新规则")]
        [SerializeField] private float _spawnInterval = 3f;          // 刷新间隔
        [SerializeField] private int _maxAlive = 8;                  // 场上上限

        [Header("回收")]
        [SerializeField] private float _corpseDelay = 2f;            // 尸体停留时间

        private readonly List<Transform> _points = new();
        private float _timer;
        private int _aliveCount;
        private bool _running = true;
        private PlayerStatus _player;

        private void Awake()
        {
            if (_spawnRoot == null) return;
            foreach (var t in _spawnRoot.GetComponentsInChildren<Transform>())
            {
                if (t != _spawnRoot) _points.Add(t);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void Start()
        {
            if (PoolManager.Instance == null) return;
            if (_enemyConfig == null || _enemyConfig.EnemyPrefab == null)
            {
                Logger.Error("Spawn", "EnemySpawnSystem 缺少 EnemyConfig 或 EnemyPrefab");
                _running = false;
                return;
            }
            if (_points.Count == 0)
            {
                Logger.Warning("Spawn", "未配置出生点，敌人不会生成");
                _running = false;
                return;
            }

            // 预热对象池
            PoolManager.Instance.GetPool(_enemyConfig.EnemyPrefab, _maxAlive);
        }

        private void Update()
        {
            if (!_running || _aliveCount >= _maxAlive) return;

            _timer += Time.deltaTime;
            if (_timer < _spawnInterval) return;
            _timer = 0f;

            if (!EnsurePlayer()) return;

            var point = PickPoint();
            if (point == null) return;

            SpawnAt(point.position);
        }

        private bool EnsurePlayer()
        {
            if (_player != null && _player.Data != null && !_player.Data.IsDead) return true;

            _player = FindFirstObjectByType<PlayerStatus>();
            return _player != null && _player.Data != null && !_player.Data.IsDead;
        }

        private Transform PickPoint()
        {
            int maxTry = Mathf.Min(_points.Count, 8);
            for (int i = 0; i < maxTry; i++)
            {
                var p = _points[Random.Range(0, _points.Count)];
                if (Vector2.Distance(p.position, _player.transform.position) >= _minDistanceFromPlayer)
                    return p;
            }
            return null;   // 所有点都离玩家太近，本次跳过
        }

        private void SpawnAt(Vector3 pos)
        {
            var enemy = PoolManager.Instance.Spawn(_enemyConfig.EnemyPrefab, _maxAlive);
            if (enemy == null) return;

            Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
            enemy.transform.position = pos + offset;
            enemy.transform.rotation = Quaternion.identity;
            _aliveCount++;
        }

        private void OnEnemyDied(EnemyDiedEvent evt)
        {
            _aliveCount = Mathf.Max(0, _aliveCount - 1);
            if (evt.Enemy == null) return;

            // 尸体不再挡子弹/挡路
            foreach (var col in evt.Enemy.GetComponents<Collider2D>())
                col.enabled = false;

            StartCoroutine(RecycleAfter(evt.Enemy, _corpseDelay));
        }

        private IEnumerator RecycleAfter(EnemyEntity enemy, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (enemy == null) yield break;

            // 恢复碰撞，供下次复用
            foreach (var col in enemy.GetComponents<Collider2D>())
                col.enabled = true;

            PoolManager.Instance.Despawn(_enemyConfig.EnemyPrefab, enemy);
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            _running = false;
        }

        private void OnDrawGizmos()
        {
            if (_spawnRoot == null) return;
            Gizmos.color = Color.red;
            foreach (var t in _spawnRoot.GetComponentsInChildren<Transform>())
            {
                if (t != _spawnRoot) Gizmos.DrawWireSphere(t.position, 0.4f);
            }
        }
    }
}