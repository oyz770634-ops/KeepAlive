using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Map
{
    /// <summary>
    /// 地图空间查询管理器：碰撞/移动/视线/边界。
    /// 单例，挂 BattleScene 里的 MapManager 对象。
    /// 服务器权威移动时用 CastMove 做碰撞。
    /// </summary>
    public class MapManager : MonoBehaviour
    {
        public static MapManager Instance { get; private set; }

        [Header("障碍物层（Wall）")]
        [SerializeField] private LayerMask _obstacleMask;

        [Header("地图边界（世界坐标）")]
        [SerializeField] private Vector2 _worldMin;
        [SerializeField] private Vector2 _worldMax;

        private void Awake()
        {
            Instance = this;
        }

        /// <summary>位置是否可走（以 pos 为圆心、radius 为半径内无 Wall）。上游：出生/刷怪校验；下游：Physics2D.OverlapCircle</summary>
        public bool IsWalkable(Vector2 pos, float radius)
        {
            return Physics2D.OverlapCircle(pos, radius, _obstacleMask) == null;
        }

        /// <summary>从 from 沿 delta 移动，撞墙则停在墙前（胶囊形状，和本地 CapsuleCollider2D 一致）。上游：服务器权威移动；下游：Physics2D.BoxCast</summary>
        public Vector2 CastMove(Vector2 from, Vector2 delta, Vector2 size)
        {
            Vector2 pos = from;

            // X 轴：hit 在 if 作用域内
            if (Mathf.Abs(delta.x) > 0.0001f)
            {
                float sign = Mathf.Sign(delta.x);
                var hit = Physics2D.CapsuleCast(pos, size, CapsuleDirection2D.Vertical, 0f,
                    new Vector2(sign, 0f), Mathf.Abs(delta.x), _obstacleMask);

                float step = Mathf.Abs(delta.x);
                if (hit.collider != null) step = Mathf.Max(0f, hit.distance - 0.01f);
                pos.x += sign * step;
            }

            // Y 轴：另一个 hit（同名但不同作用域）
            if (Mathf.Abs(delta.y) > 0.0001f)
            {
                float sign = Mathf.Sign(delta.y);
                var hit = Physics2D.CapsuleCast(pos, size, CapsuleDirection2D.Vertical, 0f,
                    new Vector2(0f, sign), Mathf.Abs(delta.y), _obstacleMask);

                float step = Mathf.Abs(delta.y);
                if (hit.collider != null) step = Mathf.Max(0f, hit.distance - 0.01f);
                pos.y += sign * step;
            }

            return pos;
        }
        /// <summary>射线查询（视线/前方障碍）。上游：敌人视线/射击遮挡；下游：Physics2D.Raycast</summary>
        public RaycastHit2D Raycast(Vector2 from, Vector2 dir, float dist)
        {
            return Physics2D.Raycast(from, dir, dist, _obstacleMask);
        }

        /// <summary>把位置限制在地图边界内。上游：移动/出生；下游：Mathf.Clamp</summary>
        public Vector2 ClampToWorld(Vector2 pos)
        {
            pos.x = Mathf.Clamp(pos.x, _worldMin.x, _worldMax.x);
            pos.y = Mathf.Clamp(pos.y, _worldMin.y, _worldMax.y);
            return pos;
        }
    }
}