using UnityEngine;

namespace KeepAlive.Gameplay.Battle
{
    /// <summary>
    /// 相机跟随：平滑跟随目标（由 BattleState 注入），可选限制在地图边界内。
    /// 不主动查找目标——联机时由生成逻辑注入"本地玩家"。
    /// </summary>
    public class CameraFollowSystem : MonoBehaviour
    {
        [Header("跟随")]
        [SerializeField] private Transform _target;          // 跟随目标（本地玩家）
        [SerializeField] private float _smoothTime = 0.12f;  // 平滑时间，越小越跟手
        [SerializeField] private Vector3 _offset = new Vector3(0f, 0f, -10f); // 2D 相机 z 偏移

        [Header("缩放")]
        [SerializeField] private float _outdoorSize = 8f;    // 室外相机大小
        [SerializeField] private float _indoorSize = 6f;     // 室内相机大小（更小 = 拉近）
        [SerializeField] private float _zoomSmoothTime = 0.25f;

        private float _targetSize;
        private float _sizeVelocity;

        [Header("边界（可选）")]
        [SerializeField] private bool _useBounds;
        [SerializeField] private Bounds _bounds;             // 地图边界（世界坐标）

        private Vector3 _velocity;

        private void Awake()
        {
            var cam = GetComponent<Camera>();
            if (cam != null && cam.orthographic)
                _outdoorSize = cam.orthographicSize;   // 用实际值作为室外基准

            _targetSize = _outdoorSize;
        }

        /// <summary>切换室内/室外缩放。上游：IndoorZone；下游：LateUpdate 插值</summary>
        public void SetIndoor(bool indoor)
        {
            _targetSize = indoor ? _indoorSize : _outdoorSize;
        }

        /// <summary>注入跟随目标。上游：BattleState 生成本地玩家后；下游：无</summary>
        public void SetTarget(Transform target) => _target = target;

        /// <summary>立即对齐到目标（开局/重生用，避免相机从原点平滑飞过去）。上游：BattleState；下游：无</summary>
        public void SnapToTarget()
        {
            if (_target == null) return;
            transform.position = _target.position + _offset;
            _velocity = Vector3.zero;
        }

        private void LateUpdate()
        {
            if (_target == null) return;

            Vector3 desired = _target.position + _offset;
            Vector3 pos = Vector3.SmoothDamp(transform.position, desired, ref _velocity, _smoothTime);

            var cam = GetComponent<Camera>();
            if (cam != null && cam.orthographic)
            {
                // 缩放：始终执行（室内/室外由 SetIndoor 切换 _targetSize）
                cam.orthographicSize = Mathf.SmoothDamp(
                    cam.orthographicSize, _targetSize, ref _sizeVelocity, _zoomSmoothTime);

                // 边界：只在开启时执行
                if (_useBounds)
                {
                    float halfH = cam.orthographicSize;
                    float halfW = halfH * cam.aspect;
                    pos.x = Mathf.Clamp(pos.x, _bounds.min.x + halfW, _bounds.max.x - halfW);
                    pos.y = Mathf.Clamp(pos.y, _bounds.min.y + halfH, _bounds.max.y - halfH);
                }
            }

            transform.position = pos;
        }
    }
}