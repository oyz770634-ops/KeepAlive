using KeepAlive.Gameplay.NetGame.Shared;
using System.Collections.Generic;
using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Client
{
    /// <summary>远程敌人表现：快照缓冲插值 + 动画。</summary>
    public class NetworkEnemyView : MonoBehaviour
    {
        public int EnemyId { get; private set; }

        [SerializeField] private Animator _animator;

        private int _lastAttackCount;
        private struct Frame
        {
            public float Time;
            public Vector3 Position;
            public Vector2 Direction;
            public float Speed;
            public bool IsDead;
            public int AttackCount;
        }

        private readonly List<Frame> _buffer = new List<Frame>();
        private const float InterpDelay = 0.1f;
        private const int MaxBuffer = 16;

        private static readonly Dictionary<int, NetworkEnemyView> _all = new();

        public static NetworkEnemyView Spawn(int enemyId, Vector2 pos, GameObject prefab, Transform parent)
        {
            if (_all.TryGetValue(enemyId, out var existing))
            {
                if (existing != null) return existing;
                _all.Remove(enemyId);
            }

            var go = Object.Instantiate(prefab, pos, Quaternion.identity, parent);
            var view = go.GetComponent<NetworkEnemyView>();
            if (view == null) view = go.AddComponent<NetworkEnemyView>();
            view.EnemyId = enemyId;
            if (view._animator == null) view._animator = go.GetComponentInChildren<Animator>();
            _all[enemyId] = view;
            return view;
        }

        public static void Despawn(int enemyId)
        {
            if (_all.TryGetValue(enemyId, out var view))
            {
                _all.Remove(enemyId);
                if (view != null) Destroy(view.gameObject);
            }
        }

        public static void ApplySnapshot(List<EnemySnapshot> enemies, GameObject prefab, Transform parent)
        {
            if (prefab == null) { Debug.LogError("[NetworkEnemyView] prefab 为空！"); return; }
            // Debug.Log($"[NetworkEnemyView] 快照 {enemies.Count} 个敌人");
            float now = Time.time;

            // 确保都生成
            foreach (var e in enemies)
                if (!_all.ContainsKey(e.EnemyId))
                    Spawn(e.EnemyId, e.Position, prefab, parent);

            // 更新缓冲
            foreach (var e in enemies)
                if (_all.TryGetValue(e.EnemyId, out var view))
                    view.Push(now, e);

            // 移除不在快照里的
            var toRemove = new List<int>();
            foreach (var kv in _all)
            {
                bool found = false;
                foreach (var e in enemies) if (e.EnemyId == kv.Key) { found = true; break; }
                if (!found) toRemove.Add(kv.Key);
            }
            foreach (var id in toRemove) Despawn(id);
        }

        private void Push(float time, EnemySnapshot e)
        {
            _buffer.Add(new Frame
            {
                Time = time,
                Position = new Vector3(e.Position.x, e.Position.y, 0),
                Direction = e.Direction,
                Speed = e.Speed,
                IsDead = e.IsDead,
                AttackCount = e.AttackCount,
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

        private void ApplyAnimator(Frame frame)
        {
            if (_animator == null) return;

            _animator.SetFloat("Speed", frame.Speed);
            _animator.SetFloat("MoveX", frame.Direction.x);
            _animator.SetFloat("MoveY", frame.Direction.y);
            _animator.SetBool("IsDead", frame.IsDead);

            // 攻击计数变化 → 触发攻击动画
            if (frame.AttackCount != _lastAttackCount)
            {
                _lastAttackCount = frame.AttackCount;
                _animator.SetTrigger("Attack");
            }
        }
    }
}