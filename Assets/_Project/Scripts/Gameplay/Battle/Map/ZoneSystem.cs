using System.Collections.Generic;
using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.Map
{
    /// <summary>
    /// 区域检测：按玩家位置判断所在区域，变化时发 ZoneChangedEvent。
    /// 挂在场景 Systems 下。
    /// </summary>
    public class ZoneSystem : MonoBehaviour
    {
        [SerializeField] private float _checkInterval = 0.1f;   // 检测间隔（秒）

        private readonly List<ZoneMarker> _zones = new List<ZoneMarker>();
        private Transform _player;
        private ZoneMarker _current;
        private float _timer;

        /// <summary>当前区域（无则为 null）</summary>
        public ZoneSO CurrentZone => _current != null ? _current.Zone : null;

        private void Start()
        {
            // 场景加载时收集全部区域（区域为场景静态对象）
            var zones = FindObjectsByType<ZoneMarker>(FindObjectsSortMode.None);
            _zones.AddRange(zones);
            Logger.Info("Zone", $"收集到 {_zones.Count} 个区域");
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < _checkInterval) return;
            _timer = 0f;

            // 玩家为运行时生成：懒查找
            if (_player == null)
            {
                var status = FindFirstObjectByType<PlayerStatus>();
                if (status == null) return;
                _player = status.transform;
            }

            var zone = GetZoneAt(_player.position);
            if (zone == _current) return;

            ZoneSO oldZone = _current != null ? _current.Zone : null;
            _current = zone;
            ZoneSO newZone = zone != null ? zone.Zone : null;

            Logger.Info("Zone", $"进入区域: {(newZone != null ? newZone.ZoneName : "无")}");
            EventBus.Publish(new ZoneChangedEvent { OldZone = oldZone, NewZone = newZone });
        }

        /// <summary>查询世界坐标所在区域。上游：Update；下游：无</summary>
        public ZoneMarker GetZoneAt(Vector2 pos)
        {
            for (int i = 0; i < _zones.Count; i++)
            {
                var z = _zones[i];
                if (z == null) continue;

                var col = z.GetComponent<Collider2D>();
                if (col != null && col.OverlapPoint(pos))
                    return z;
            }
            return null;
        }
    }
}