using System.Collections.Generic;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Map
{
    /// <summary>
    /// 区域标记：挂在区域 prefab 根上（同物体需有 Collider2D）。
    /// 绑定 ZoneSO，并提供区域内点位查询。
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public class ZoneMarker : MonoBehaviour
    {
        [SerializeField] private ZoneSO _zone;

        public ZoneSO Zone => _zone;

        /// <summary>取指定类型的点位。上游：EnemySpawnSystem / MapSpawner；下游：无</summary>
        public List<Transform> GetSpawnPoints(SpawnPointType type)
        {
            var result = new List<Transform>();
            var points = GetComponentsInChildren<SpawnPoint>(true);
            for (int i = 0; i < points.Length; i++)
            {
                if (points[i].Type == type)
                    result.Add(points[i].transform);
            }
            return result;
        }
    }
}