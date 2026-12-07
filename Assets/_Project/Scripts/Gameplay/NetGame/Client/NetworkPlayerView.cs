using KeepAlive.Gameplay.NetGame.Shared;
using System.Collections.Generic;
using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Client
{
    /// <summary>
    /// 远程玩家表现：快照缓冲插值（平滑）+ 动画（含倒地冻结）。
    /// </summary>
    public class NetworkPlayerView : MonoBehaviour
    {
        public int PlayerId { get; private set; }

        [SerializeField] private Animator _animator;

        /// <summary>一帧快照（时间戳 + 位置 + 动画参数 + 状态）</summary>
        private struct SnapshotFrame
        {
            public float Time;
            public Vector3 Position;
            public Vector2 Direction;
            public float Speed;
            public PlayerState State;
        }

        private readonly List<SnapshotFrame> _buffer = new List<SnapshotFrame>();

        private const float InterpDelay = 0.1f;   // 插值延迟（100ms）
        private const int MaxBuffer = 16;

        private bool _downed;   // 倒地动画只播一次

        private static readonly Dictionary<int, NetworkPlayerView> _all = new Dictionary<int, NetworkPlayerView>();

        public static void Spawn(int playerId, Vector2 pos, GameObject prefab)
        {
            if (_all.TryGetValue(playerId, out var existing))
            {
                if (existing != null) return;
                _all.Remove(playerId);
            }

            var go = Object.Instantiate(prefab, pos, Quaternion.identity);
            var view = go.GetComponent<NetworkPlayerView>();
            if (view == null) view = go.AddComponent<NetworkPlayerView>();
            view.PlayerId = playerId;
            if (view._animator == null) view._animator = go.GetComponentInChildren<Animator>();
            _all[playerId] = view;
        }

        public static void Despawn(int playerId)
        {
            if (_all.TryGetValue(playerId, out var view))
            {
                _all.Remove(playerId);
                if (view != null) Destroy(view.gameObject);
            }
        }

        public static void ClearAll()
        {
            foreach (var view in _all.Values)
                if (view != null) Destroy(view.gameObject);
            _all.Clear();
        }

        /// <summary>收到快照：写入每个远程玩家的缓冲。</summary>
        public static void ApplySnapshot(List<PlayerSnapshot> players)
        {
            float now = Time.time;

            foreach (var p in players)
                if (_all.TryGetValue(p.PlayerId, out var view))
                    view.PushSnapshot(now, p.Position, p.MoveDirection, p.Speed, p.State);
        }

        private void PushSnapshot(float time, Vector2 pos, Vector2 dir, float speed, PlayerState state)
        {
            _buffer.Add(new SnapshotFrame
            {
                Time = time,
                Position = new Vector3(pos.x, pos.y, 0),
                Direction = dir,
                Speed = speed,
                State = state,
            });

            if (_buffer.Count > MaxBuffer) _buffer.RemoveAt(0);
        }

        private void Update()
        {
            if (_buffer.Count == 0) return;

            if (_buffer.Count == 1)
            {
                transform.position = _buffer[0].Position;
                ApplyAnimator(_buffer[0]);
                return;
            }

            float renderTime = Time.time - InterpDelay;

            for (int i = 0; i < _buffer.Count - 1; i++)
            {
                if (renderTime >= _buffer[i].Time && renderTime <= _buffer[i + 1].Time)
                {
                    float t = Mathf.InverseLerp(_buffer[i].Time, _buffer[i + 1].Time, renderTime);
                    transform.position = Vector3.Lerp(_buffer[i].Position, _buffer[i + 1].Position, t);

                    ApplyAnimator(_buffer[i + 1]);
                    return;
                }
            }

            var last = _buffer[^1];
            transform.position = last.Position;
            ApplyAnimator(last);
        }

        private void ApplyAnimator(SnapshotFrame frame)
        {
            if (_animator == null) return;

            // 倒地：播 Die 一次 → 冻结（保持最后一帧）
            if (frame.State == PlayerState.Downed || frame.State == PlayerState.Dead)
            {
                if (!_downed)
                {
                    _downed = true;
                    string[] dirs = { "Down", "Up", "Left", "Right" };
                    int d = GetDirIndex(frame.Direction);
                    _animator.Play($"Die_{dirs[d]}", 0, 0f);
                }
                return;   // 不再驱动 Speed/MoveX
            }

            // 从倒地恢复（State 变回 Idle/Move）
            if (_downed)
            {
                _downed = false;
                _animator.Play("Idle", 0, 0f);   // ← 强制切回 Idle
            }          
            _animator.SetFloat("Speed", frame.Speed);
            _animator.SetFloat("MoveX", frame.Direction.x);
            _animator.SetFloat("MoveY", frame.Direction.y);
        }

        private static int GetDirIndex(Vector2 dir)
        {
            if (Mathf.Abs(dir.x) >= Mathf.Abs(dir.y)) return dir.x < 0 ? 2 : 3;   // Left/Right
            return dir.y < 0 ? 0 : 1;   // Down/Up
        }

        /// <summary>播放攻击动画（远端）。上游：NetworkController.OnAttackAnim。</summary>
        public static void PlayAttack(int playerId, Vector2 aim, bool isMelee)
        {
            if (_all.TryGetValue(playerId, out var view))
                view.DoAttack(aim, isMelee);
        }

        private void DoAttack(Vector2 aim, bool isMelee)
        {
            if (_animator == null) return;
            if (_downed) return;   // 倒地不攻击

            bool horizontal = Mathf.Abs(aim.x) >= Mathf.Abs(aim.y);
            _animator.SetFloat("AttackX", horizontal ? Mathf.Sign(aim.x) : 0f);
            _animator.SetFloat("AttackY", horizontal ? 0f : Mathf.Sign(aim.y));
            _animator.SetTrigger(isMelee ? "AttackMelee" : "AttackPistol");
        }
    }
}