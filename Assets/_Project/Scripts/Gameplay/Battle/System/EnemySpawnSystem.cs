using KeepAlive.Core;
using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Battle.Map;
using KeepAlive.Gameplay.Controllers;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.System
{
    /// <summary>
    /// 敌人出生系统：按玩家所在区域刷新（定点 + 周围动态），切区域停刷、旧怪保留。
    /// </summary>
    public class EnemySpawnSystem : MonoBehaviour
    {
        [Header("敌人配置")]
        [SerializeField] private EnemyConfigSO _enemyConfig;

        [Header("刷新规则")]
        [SerializeField] private float _minDistanceFromPlayer = 8f;   // 距玩家最小距离
        [SerializeField] private LayerMask _obstacleMask;              // 动态刷：障碍检测层（墙/树/房子）

        [Header("回收")]
        [SerializeField] private float _corpseDelay = 2f;

        private readonly List<ZoneMarker> _zoneMarkers = new List<ZoneMarker>();
        private readonly List<Transform> _currentPoints = new List<Transform>();
        private readonly Dictionary<ZoneMarker, int> _aliveByZone = new Dictionary<ZoneMarker, int>();
        private readonly Dictionary<EnemyEntity, ZoneMarker> _enemyZone = new Dictionary<EnemyEntity, ZoneMarker>();

        private ZoneMarker _currentZone;
        private float _timer;
        private bool _running = true;
        private PlayerStatus _player;

        private void Start()
        {

            // 联机客户端：不本地刷怪（由服务器同步）
            if (NetworkController.Instance != null
                && NetworkController.Instance.IsMultiplayer
                && !NetworkController.Instance.IsHost)
            {
                _running = false;
                return;
            }

            _zoneMarkers.AddRange(FindObjectsByType<ZoneMarker>(FindObjectsSortMode.None));

            if (PoolManager.Instance == null) return;
            if (_enemyConfig == null || _enemyConfig.EnemyPrefab == null)
            {
                Logger.Error("Spawn", "EnemySpawnSystem 缺少 EnemyConfig 或 EnemyPrefab");
                _running = false;
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Subscribe<ZoneChangedEvent>(OnZoneChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<EnemyDiedEvent>(OnEnemyDied);
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
            EventBus.Unsubscribe<ZoneChangedEvent>(OnZoneChanged);
        }

        private void Update()
        {
            if (!_running || _currentZone == null) return;

            var zone = _currentZone.Zone;
            if (zone == null || zone.EnemySpawnCount <= 0) return;

            if (GetAlive(_currentZone) >= zone.EnemySpawnCount) return;
            if (!EnsurePlayer()) return;

            _timer += Time.deltaTime;
            if (_timer < Mathf.Max(0.5f, zone.EnemySpawnInterval)) return;
            _timer = 0f;

            if (!TryPickPosition(zone, out Vector3 pos)) return;
            SpawnAt(pos, _currentZone);
        }

        private bool EnsurePlayer()
        {
            if (_player != null && _player.Data != null && !_player.Data.IsDead) return true;

            _player = FindFirstObjectByType<PlayerStatus>();
            return _player != null && _player.Data != null && !_player.Data.IsDead;
        }

        private int GetAlive(ZoneMarker zone)
        {
            return _aliveByZone.TryGetValue(zone, out int n) ? n : 0;
        }

        /// <summary>选刷怪位置：定点/动态加权，失败互相回退。上游：Update；下游：PickFixedPoint/TryDynamicPosition</summary>
        private bool TryPickPosition(ZoneSO zone, out Vector3 pos)
        {
            pos = default;

            float fixedW = Mathf.Max(0f, zone.FixedSpawnWeight);
            float dynW = Mathf.Max(0f, zone.DynamicSpawnWeight);
            float total = fixedW + dynW;
            if (total <= 0f) return false;

            bool dynamicFirst = Random.value < dynW / total;

            if (dynamicFirst && TryDynamicPosition(zone, out pos)) return true;

            var point = PickFixedPoint();
            if (point != null)
            {
                pos = point.position;
                return true;
            }

            if (!dynamicFirst && TryDynamicPosition(zone, out pos)) return true;
            return false;
        }

        /// <summary>定点刷：从当前区域 EnemyPoint 随机。上游：TryPickPosition；下游：无</summary>
        private Transform PickFixedPoint()
        {
            if (_currentPoints.Count == 0) return null;

            int maxTry = Mathf.Min(_currentPoints.Count, 8);
            for (int i = 0; i < maxTry; i++)
            {
                var p = _currentPoints[Random.Range(0, _currentPoints.Count)];
                if (Vector2.Distance(p.position, _player.transform.position) >= _minDistanceFromPlayer)
                    return p;
            }
            return null;
        }

        /// <summary>动态刷：玩家周围环形取点（区域内 + 无遮挡）。上游：TryPickPosition；下游：无</summary>
        private bool TryDynamicPosition(ZoneSO zone, out Vector3 pos)
        {
            pos = default;

            var col = _currentZone.GetComponent<Collider2D>();
            if (col == null || _player == null) return false;

            float minDist = Mathf.Max(zone.DynamicMinDist, _minDistanceFromPlayer);
            float maxDist = Mathf.Max(minDist + 1f, zone.DynamicMaxDist);

            for (int i = 0; i < 10; i++)
            {
                float angle = Random.Range(0f, Mathf.PI * 2f);
                float dist = Random.Range(minDist, maxDist);
                Vector2 candidate = (Vector2)_player.transform.position +
                                    new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * dist;

                if (!col.OverlapPoint(candidate)) continue;   // 必须在当前区域内

                if (_obstacleMask.value != 0 &&
                    Physics2D.OverlapCircle(candidate, 0.4f, _obstacleMask) != null) continue;

                if (Vector2.Distance(candidate, _player.transform.position) < _minDistanceFromPlayer) continue;

                pos = candidate;
                return true;
            }
            return false;
        }

        private void SpawnAt(Vector3 pos, ZoneMarker zone)
        {
            var enemy = PoolManager.Instance.Spawn(_enemyConfig.EnemyPrefab, zone.Zone.EnemySpawnCount);
            if (enemy == null) return;

            Vector3 offset = new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.5f, 0.5f), 0f);
            enemy.transform.position = pos + offset;
            enemy.transform.rotation = Quaternion.identity;

            _enemyZone[enemy] = zone;
            _aliveByZone[zone] = GetAlive(zone) + 1;
        }

        private void OnZoneChanged(ZoneChangedEvent evt)
        {
            ZoneMarker marker = null;
            if (evt.NewZone != null)
            {
                for (int i = 0; i < _zoneMarkers.Count; i++)
                {
                    if (_zoneMarkers[i].Zone == evt.NewZone)
                    {
                        marker = _zoneMarkers[i];
                        break;
                    }
                }
            }

            _currentZone = marker;
            _timer = 0f;
            _currentPoints.Clear();

            if (marker != null)
                _currentPoints.AddRange(marker.GetSpawnPoints(SpawnPointType.Enemy));

            Logger.Info("Spawn", marker != null
                ? $"切换刷怪区域: {marker.Zone.ZoneName}（点位 {_currentPoints.Count} 个）"
                : "离开区域，停止刷怪");
        }

        private void OnEnemyDied(EnemyDiedEvent evt)
        {
            if (evt.Enemy != null && _enemyZone.TryGetValue(evt.Enemy, out var zone))
            {
                _enemyZone.Remove(evt.Enemy);
                if (zone != null && _aliveByZone.ContainsKey(zone))
                    _aliveByZone[zone] = Mathf.Max(0, _aliveByZone[zone] - 1);
            }

            if (evt.Enemy == null) return;

            foreach (var col in evt.Enemy.GetComponents<Collider2D>())
                col.enabled = false;

            StartCoroutine(RecycleAfter(evt.Enemy, _corpseDelay));
        }

        private IEnumerator RecycleAfter(EnemyEntity enemy, float delay)
        {
            yield return new WaitForSeconds(delay);
            if (enemy == null) yield break;

            foreach (var col in enemy.GetComponents<Collider2D>())
                col.enabled = true;

            PoolManager.Instance.Despawn(_enemyConfig.EnemyPrefab, enemy);
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            _running = false;
        }
    }
}