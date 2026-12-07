using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Controllers;
using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Client
{
    /// <summary>本地玩家：位置纠正 + 倒地表现。</summary>
    public class LocalPlayerSync : MonoBehaviour
    {
        public static LocalPlayerSync Instance { get; private set; }
       

        private Rigidbody2D _rb;
        private Animator _animator;
        private PlayerController _controller;
        private PlayerStatus _status;

        private Vector2 _serverPos;
        private bool _hasTarget;
        private Vector2 _smoothVelocity;

        private const float IgnoreThreshold = 0.12f;
        private const float HardThreshold = 2f;
        private const float SmoothTime = 0.1f;

        private void Awake()
        {
            Instance = this;
            _rb = GetComponent<Rigidbody2D>();
            _animator = GetComponentInChildren<Animator>();
            _controller = GetComponent<PlayerController>();
            _status = GetComponent<PlayerStatus>();
        }

        private void OnEnable() => NetworkController.OnSelfSnapshot += HandleSnapshot;
        private void OnDisable() => NetworkController.OnSelfSnapshot -= HandleSnapshot;

        private void HandleSnapshot(Vector2 serverPos)
        {
            _serverPos = serverPos;
            _hasTarget = true;
        }

        private void FixedUpdate()
        {
            if (!_hasTarget) return;
            if (_status != null && _status.Data != null && _status.Data.IsDowned) return;   // 倒地不纠正
            Vector2 local = transform.position;
            float dist = Vector2.Distance(local, _serverPos);
            if (dist < IgnoreThreshold) return;

            if (dist > HardThreshold)
            {
                if (_rb != null) { _rb.position = _serverPos; _rb.linearVelocity = Vector2.zero; }
                else transform.position = _serverPos;
                return;
            }

            Vector2 target = Vector2.SmoothDamp(local, _serverPos, ref _smoothVelocity, SmoothTime);
            if (_rb != null) _rb.position = target;
            else transform.position = target;
        }

        /// <summary>进入倒地：播 Die 一次 + 降速。（Die 非循环，播完停最后一帧）</summary>
        public void EnterDowned()
        {
          

            if (_animator != null)
            {
                string[] dirs = { "Down", "Up", "Left", "Right" };
                int dir = _controller != null ? _controller.LastDirection : 0;
                _animator.Play($"Die_{dirs[Mathf.Clamp(dir, 0, 3)]}", 0, 0f);
            }

            if (_controller != null) _controller.SetDowned(true);
        }

        /// <summary>复活：退出倒地。</summary>
        public void ExitDowned()
        {
            
            if (_controller != null) _controller.SetDowned(false);
            // 强制切回 Idle（动画状态机没有 Die → Idle 转换）
            if (_animator != null) _animator.Play("Idle", 0, 0f);
        }
    }
}