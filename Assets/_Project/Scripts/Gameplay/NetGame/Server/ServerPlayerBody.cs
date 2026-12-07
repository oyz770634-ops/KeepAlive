using KeepAlive.Gameplay.NetGame.Shared;
using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Server
{
    /// <summary>服务器玩家物理假体：只负责物理（位置/碰撞），数据在 PlayerRuntimeData。</summary>
    public class ServerPlayerBody : MonoBehaviour
    {
        public int PlayerId { get; private set; }
        public Vector2 Position => transform.position;

        private Rigidbody2D _rb;

        public static ServerPlayerBody Create(int playerId, Vector2 spawnPos, Transform parent)
        {
            var go = new GameObject($"ServerPlayerBody_{playerId}");
            go.transform.SetParent(parent, false);
            go.transform.position = spawnPos;
            go.layer = LayerMask.NameToLayer("ServerBody");

            var body = go.AddComponent<ServerPlayerBody>();
            body.PlayerId = playerId;

            var rb = go.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.interpolation = RigidbodyInterpolation2D.None;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Discrete;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.simulated = false;

            var col = go.AddComponent<CapsuleCollider2D>();
            col.size = new Vector2(0.4f, 0.4f);
            col.offset = new Vector2(0f, 0.25f);
            col.direction = CapsuleDirection2D.Vertical;

            body._rb = rb;
            return body;
        }

        public void ActivateAt(Vector2 pos)
        {
            transform.position = pos;
            if (_rb != null)
            {
                _rb.linearVelocity = Vector2.zero;
                _rb.simulated = true;
            }
        }

        public void SetVelocity(Vector2 dir, float multiplier = 1f)
        {
            if (_rb == null) return;
            Vector2 d = dir.sqrMagnitude > 1f ? dir.normalized : dir;
            _rb.linearVelocity = d * NetConstants.MoveSpeed * multiplier;
        }

        public void Stop()
        {
            if (_rb != null) _rb.linearVelocity = Vector2.zero;
        }
    }
}