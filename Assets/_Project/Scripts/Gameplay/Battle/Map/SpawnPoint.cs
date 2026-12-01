using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Map
{
    /// <summary>点位类型</summary>
    public enum SpawnPointType
    {
        Enemy,  // 敌人刷新点
        Chest,  // 可搜刮容器点
        Item,   // 物资放置点
    }

    /// <summary>
    /// 区域内的点位标记（空物体上挂此组件）。
    /// 上游：手工摆放在区域 prefab 内；下游：ZoneMarker.GetSpawnPoints 查询
    /// </summary>
    public class SpawnPoint : MonoBehaviour
    {
        [SerializeField] private SpawnPointType _type;

        public SpawnPointType Type => _type;
    }
}