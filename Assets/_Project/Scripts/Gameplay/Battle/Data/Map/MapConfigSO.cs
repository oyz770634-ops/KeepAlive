using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Data
{
    /// <summary>单张地图的放置配置（未来多图参数都放这里）</summary>
    [CreateAssetMenu(fileName = "NewMapConfig", menuName = "GameConfig/Battle/Map Config")]
    public class MapConfigSO : ScriptableObject
    {
        public int ChestCount = 3;   // 本图刷几个可搜箱子
        public int PlankCount = 5;   // 本图刷几个木板（物资）
    }
}