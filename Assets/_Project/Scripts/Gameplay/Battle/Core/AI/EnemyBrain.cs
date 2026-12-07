using KeepAlive.Core;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using System;
using UnityEngine;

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


        /// <summary>联机目标提供者（服务器设置：返回玩家假体）。上游：GameServerLoop；下游：UpdateTarget</summary>
        public static Func<Vector2, Transform> TargetProvider;


        private void OnEnable()
        {
            EventBus.Subscribe<GunshotEvent>(OnGunshot);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<GunshotEvent>(OnGunshot);
        }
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
            if (Entity == null || Entity.IsDead) return;

            // 更新目标与距离
            UpdateTarget();

            // 没有目标：距离视为无穷远并强制回待机，避免用陈旧距离误判
            if (TargetTransform == null)
            {
                DistanceToTarget = float.MaxValue;
                if (_currentState != IdleState)
                    ChangeState(IdleState);
                return;
            }

            DistanceToTarget = Vector2.Distance(transform.position, TargetTransform.position);
            _currentState?.Update();
        }


        /// <summary>
        /// 听到枪声：半径内且处于待机 → 找到玩家并进入追击。
        /// 上游：EventBus(GunshotEvent)；下游：UpdateTarget / ChangeState
        /// </summary>
        private void OnGunshot(GunshotEvent evt)
        {
            // Init 前收到事件（Entity 未绑定）直接忽略
            if (Entity == null || Entity.IsDead) return;

            // 已经在追/攻击的不受枪声影响
            if (_currentState == ChaseState || _currentState == AttackState) return;

            // 超出噪音半径 → 听不见
            if (Vector2.Distance(transform.position, evt.Position) > evt.Radius) return;

            UpdateTarget();
            if (TargetTransform == null) return;

            ChangeState(ChaseState);
        }

        public void ChangeState(IEnemyState newState)
        {
            _currentState?.Exit();
            _currentState = newState;
            _currentState?.Enter();
        }


        /// <summary>
        /// 这里每帧会 GetComponent<PlayerStatus>() 一次。单机少量敌人没问题；C 组做 SpawnSystem 时可以改成缓存 PlayerStatus 字段来省调用。
        /// </summary>
        private void UpdateTarget()
        {
            // 联机：用目标提供者（按敌人位置找最近玩家）
            if (TargetProvider != null)
            {
                TargetTransform = TargetProvider(transform.position);
                return;
            }

            // 单机：原有逻辑
            if (TargetTransform != null && TargetTransform.gameObject.activeInHierarchy)
            {
                var status = TargetTransform.GetComponent<PlayerStatus>();
                if (status == null || (status.Data != null && !status.Data.IsDead))
                    return;
            }

            var player = FindFirstObjectByType<PlayerStatus>();
            TargetTransform = (player != null && player.Data != null && !player.Data.IsDead)
                ? player.transform
                : null;
        }
    }
}