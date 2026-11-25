using UnityEngine;
using KeepAlive.Gameplay.Battle.Entities;

namespace KeepAlive.Gameplay.Battle.Core.AI
{
    // ==========================================
    // 状态 1：待机 (Idle)
    // ==========================================
    public class EnemyIdleState : IEnemyState
    {
        private readonly EnemyBrain _brain;

        public EnemyIdleState(EnemyBrain brain) { _brain = brain; }

        public void Enter()
        {
            _brain.Entity.StopMove();
        }

        public void Update()
        {
            // 如果发现了玩家，切换到追击状态
            if (_brain.DistanceToTarget <= _brain.Config.DetectRange)
            {
                _brain.ChangeState(_brain.ChaseState);
            }
        }

        public void Exit() { }
    }

    // ==========================================
    // 状态 2：追击 (Chase)
    // ==========================================
    public class EnemyChaseState : IEnemyState
    {
        private readonly EnemyBrain _brain;

        public EnemyChaseState(EnemyBrain brain) { _brain = brain; }

        public void Enter() { }

        public void Update()
        {
            // 丢失目标（走出脱离距离），回到待机
            if (_brain.DistanceToTarget > _brain.Config.ChaseExitRange)
            {
                _brain.ChangeState(_brain.IdleState);
                return;
            }

            // 如果进入了攻击范围，切换到攻击状态
            if (_brain.DistanceToTarget <= _brain.Config.AttackRange)
            {
                _brain.ChangeState(_brain.AttackState);
                return;
            }

            // 还没到攻击距离，继续朝目标移动
            Vector2 dir = ((Vector2)_brain.TargetTransform.position - (Vector2)_brain.transform.position).normalized;
            _brain.Entity.Move(dir);
        }

        public void Exit()
        {
            _brain.Entity.StopMove();
        }
    }

    // ==========================================
    // 状态 3：攻击 (Attack)
    // ==========================================
    public class EnemyAttackState : IEnemyState
    {
        private readonly EnemyBrain _brain;

        public EnemyAttackState(EnemyBrain brain) { _brain = brain; }

        public void Enter()
        {
            _brain.Entity.StopMove();
        }

        public void Update()
        {
            // 如果目标跑了（超出了攻击范围），继续追
            if (_brain.DistanceToTarget > _brain.Config.AttackRange)
            {
                _brain.ChangeState(_brain.ChaseState);
                return;
            }

            // 原地执行攻击逻辑（攻击冷却由实体内部处理）
            _brain.Entity.TryAttack(_brain.TargetTransform);
        }

        public void Exit() { }
    }
}