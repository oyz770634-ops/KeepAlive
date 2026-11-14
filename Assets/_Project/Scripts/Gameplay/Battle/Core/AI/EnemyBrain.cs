using UnityEngine;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Core.AI;
using KeepAlive.Gameplay.Battle.Entities;

namespace KeepAlive.Gameplay.Battle.Core.AI
{
    public class EnemyBrain : MonoBehaviour
    {
        public EnemyEntity Entity { get; private set; }
        public EnemyConfigSO Config { get; private set; }
        public Transform TargetTransform { get; private set; }

        public float DistanceToTarget { get; private set; }

        // 状态实例
        public EnemyIdleState IdleState { get; private set; }
        public EnemyChaseState ChaseState { get; private set; }
        public EnemyAttackState AttackState { get; private set; }

        private IEnemyState _currentState;

        public void Init(EnemyEntity entity, EnemyConfigSO config)
        {
            Entity = entity;
            Config = config;

            IdleState = new EnemyIdleState(this);
            ChaseState = new EnemyChaseState(this);
            AttackState = new EnemyAttackState(this);

            ChangeState(IdleState);
        }

        private void Update()
        {
            if (Config == null) return;

            // 更新目标与距离
            UpdateTarget();

            if (TargetTransform != null)
            {
                DistanceToTarget = Vector2.Distance(transform.position, TargetTransform.position);
            }

            // 驱动当前状态
            _currentState?.Update();
        }

        public void ChangeState(IEnemyState newState)
        {
            _currentState?.Exit();
            _currentState = newState;
            _currentState?.Enter();
        }

        private void UpdateTarget()
        {
            // 简单优化：如果当前目标还活着，就不去找新目标
            if (TargetTransform != null && TargetTransform.gameObject.activeInHierarchy) return;

            var player = FindFirstObjectByType<PlayerStatus>();
            TargetTransform = player != null ? player.transform : null;
        }
    }
}