using KeepAlive.Framework.Pool;
using KeepAlive.Gameplay.Battle.Core.AI;
using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;
using KeepAlive.Gameplay.Battle.System;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.NetGame.Shared;
using Network.Server;
using System.Collections.Generic;
using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Server
{
    /// <summary>服务器游戏循环：物理假体 + PlayerRuntimeData（权威数据）。</summary>
    public class GameServerLoop : MonoBehaviour
    {
        private const float TickInterval = 1f / 30f;

        [SerializeField] private PlayerConfigSO _playerConfig;   // 服务器玩家配置（Inspector 拖）

        private GameServer _server;
        private readonly Dictionary<int, ServerPlayerBody> _bodies = new();
        private readonly Dictionary<int, PlayerRuntimeData> _states = new();
        private readonly Dictionary<int, Vector2> _directions = new();
        private readonly Dictionary<int, Vector2> _facing = new();
        private readonly Dictionary<int, float> _multipliers = new();
        private readonly Dictionary<int, LootItem> _lootById = new();
        private readonly Dictionary<int, SurvivalSystem> _survivalSystems = new();
        private float _snapshotTimer;
        [Header("物品同步")]
        [SerializeField] private LootItem _lootPrefab;          // 服务器掉落物 prefab
        [SerializeField] private ItemConfigDatabaseSO _itemDatabase;   // ItemId → 配置
        private int _nextLootId = 1;

        private bool _gameOver;
        private void Awake()
        {
            enabled = false;   // 默认禁用
        }

        public void Init(GameServer server, GameServerManager manager)
        {
            _server = server;
            server.OnPlayerInput += HandleInput;
            server.OnSceneReady += HandleSceneReady;
            server.OnAttack += HandleAttack;
            server.OnRevive += HandleRevive;
            server.OnGiveUp += HandleGiveUp;
            server.OnSearchChest += HandleSearchChest;
            server.OnPickup += HandlePickup;
            server.OnUseItem += HandleUseItem;
            manager.OnSessionConnected += HandleConnected;
            manager.OnSessionDisconnected += HandleDisconnected;
            enabled = true;   // Init 后启用

            // 联机：敌人目标 = 最近的玩家假体
            EnemyBrain.TargetProvider = (enemyPos) =>
            {
                ServerPlayerBody nearest = null;
                float best = float.MaxValue;

                foreach (var kv in _bodies)
                {
                    if (kv.Value == null) continue;

                    // 排除死亡 + 倒地（倒地无敌，僵尸不追）
                    if (_states.TryGetValue(kv.Key, out var s)
                        && (s.CurrentState == PlayerState.Dead || s.CurrentState == PlayerState.Downed))
                        continue;

                    float d = Vector2.Distance(enemyPos, kv.Value.Position);
                    if (d < best) { best = d; nearest = kv.Value; }
                }

                return nearest != null ? nearest.transform : null;
            };

        }

        private void HandleConnected(ServerSession session)
        {
            var body = ServerPlayerBody.Create(session.PlayerId, Vector2.zero, transform);
            var state = new PlayerRuntimeData(_playerConfig, session.PlayerId);
            // 生存系统（服务器侧）
 
            state.OnDied += () => HandleDeathState(session.PlayerId);

            _bodies[session.PlayerId] = body;
            _states[session.PlayerId] = state;
            _directions[session.PlayerId] = Vector2.zero;
            _facing[session.PlayerId] = Vector2.zero;
            _multipliers[session.PlayerId] = 1f;
            _survivalSystems[session.PlayerId] = new SurvivalSystem(state, _playerConfig);
        }

        private void HandleDisconnected(ServerSession session)
        {
            if (_bodies.TryGetValue(session.PlayerId, out var body))
            {
                if (body != null) Destroy(body.gameObject);
                _bodies.Remove(session.PlayerId);
            }
            _survivalSystems.Remove(session.PlayerId);
            _states.Remove(session.PlayerId);
            _directions.Remove(session.PlayerId);
            _facing.Remove(session.PlayerId);
            _multipliers.Remove(session.PlayerId);
            _server.BroadcastDespawn(session.PlayerId);
        }

        /// <summary>死亡判定：血量≤0 → 倒地（Downed，不直接死）。</summary>
        private void HandleDeathState(int playerId)
        {
            if (!_states.TryGetValue(playerId, out var state)) return;
            if (state.CurrentState == PlayerState.Downed || state.CurrentState == PlayerState.Dead) return;

            state.SetStateForSync(PlayerState.Downed);   // 倒地
            _server.BroadcastDowned(playerId);
        }

        private void HandleInput(int playerId, Vector2 move, float multiplier)
        {
            _directions[playerId] = move;
            _multipliers[playerId] = multiplier;

            if (move.sqrMagnitude > 0.001f)
            {
                Vector2 dir = move;
                if (dir.sqrMagnitude > 1f) dir.Normalize();
                _facing[playerId] = dir;
            }
        }

        private void HandleSceneReady(int playerId)
        {
            if (_bodies.TryGetValue(playerId, out var body))
            {
                var spawn = GetSpawnPosition(playerId);
                body.ActivateAt(spawn);
                if (_states.TryGetValue(playerId, out var state)) state.SetPositionForSync(spawn);
            }

            BroadcastSpawns();
        }
        /// <summary>
        /// 扣血路径
        /// </summary>
        /// <param name="playerId"></param>
        /// <param name="aim"></param>
        /// <param name="isMelee"></param>
        private void HandleAttack(int playerId, Vector2 aim, bool isMelee)
        {
            if (!_states.TryGetValue(playerId, out var attacker)) return;
            if (attacker.CurrentState != PlayerState.Idle && attacker.CurrentState != PlayerState.Move
                && attacker.CurrentState != PlayerState.Sprint && attacker.CurrentState != PlayerState.Crouch) return;

            if (!_bodies.TryGetValue(playerId, out var attackerBody)) return;

            _server.BroadcastAttackAnim(playerId, aim, isMelee);

            if (isMelee) HandleMeleeAttack(playerId, attackerBody.Position, aim);
            else HandleRangedAttack(playerId, attackerBody.Position, aim);
        }

        private void HandleMeleeAttack(int playerId, Vector2 pos, Vector2 aim)
        {
            const float range = 0.8f;
            var mask = (1 << LayerMask.NameToLayer("ServerBody")) | (1 << LayerMask.NameToLayer("Enemy"));
            var hits = Physics2D.OverlapCircleAll(pos + aim * (range * 0.5f), range * 0.5f, mask);

            foreach (var hit in hits)
            {
                // 玩家假体（PvP）
                if (hit.TryGetComponent<ServerPlayerBody>(out var target) && target.PlayerId != playerId)
                {
                    ApplyDamage(playerId, target.PlayerId, 20f, pos);
                    continue;
                }

                // 敌人（PvE）
                if (hit.TryGetComponent<EnemyEntity>(out var enemy))
                    enemy.TakeDamage(20f, pos);
            }
        }

        private void HandleRangedAttack(int playerId, Vector2 pos, Vector2 aim)
        {
            var mask = (1 << LayerMask.NameToLayer("ServerBody")) | (1 << LayerMask.NameToLayer("Enemy"));
            var hit = Physics2D.Raycast(pos, aim, 20f, mask);

            if (hit.collider == null) return;

            if (hit.collider.TryGetComponent<ServerPlayerBody>(out var target) && target.PlayerId != playerId)
                ApplyDamage(playerId, target.PlayerId, 25f, hit.point);
            else if (hit.collider.TryGetComponent<EnemyEntity>(out var enemy))
                enemy.TakeDamage(25f, hit.point);
        }

        /// <summary>扣血（通过 RuntimeData）+ 广播伤害 + 倒地判定。</summary>
        private void ApplyDamage(int attackerId, int targetId, float damage, Vector2 pos)
        {
            if (!_states.TryGetValue(targetId, out var target)) return;
            if (target.CurrentState == PlayerState.Downed || target.CurrentState == PlayerState.Dead) return;

            target.TakeDamage(damage);   // 内部：扣血 + OnHealthChanged + 血量≤0 → OnDied
            _server.BroadcastDamage(attackerId, targetId, damage, pos);
        }

        private void HandleRevive(int rescuerId, int targetId)
        {
            if (!_bodies.TryGetValue(rescuerId, out var rescuer)) return;
            if (!_bodies.TryGetValue(targetId, out var targetBody)) return;
            if (!_states.TryGetValue(rescuerId, out var rescuerState)) return;
            if (!_states.TryGetValue(targetId, out var targetState)) return;

            if (rescuerState.CurrentState == PlayerState.Downed || rescuerState.CurrentState == PlayerState.Dead) return;
            if (targetState.CurrentState != PlayerState.Downed) return;

            if (Vector2.Distance(rescuer.Position, targetBody.Position) > NetConstants.ReviveDistance) return;

            targetState.SetHealthForSync(targetState.MaxHealth * NetConstants.ReviveHealthRatio);
            targetState.SetStateForSync(PlayerState.Idle);
            _server.BroadcastRevived(targetId, rescuerId);
        }

        private void HandleGiveUp(int playerId)
        {
            if (!_states.TryGetValue(playerId, out var state)) return;
            if (state.CurrentState != PlayerState.Downed) return;

            state.SetStateForSync(PlayerState.Dead);
            _server.BroadcastDeath(playerId);
        }

        private void BroadcastSpawns()
        {
            var positions = new Dictionary<int, Vector2>();
            foreach (var kv in _bodies)
                positions[kv.Key] = kv.Value.Position;
            _server.BroadcastSpawns(positions);
        }

        private Vector2 GetSpawnPosition(int playerId)
        {
            var spawnPoint = GameObject.Find("PlayerSpawnPoint");
            if (spawnPoint != null) return spawnPoint.transform.position;
            return Vector2.zero;
        }

        private void FixedUpdate()
        {
            if (_server == null) return;
            CheckAllDowned();
            // ① 假体移动（物理）
            foreach (var kv in _bodies)
            {
                if (kv.Value == null) continue;
                if (!_states.TryGetValue(kv.Key, out var state)) continue;

                bool downed = state.CurrentState == PlayerState.Downed;
                bool dead = state.CurrentState == PlayerState.Dead;

                if (state.CurrentState == PlayerState.Dead)
                {
                    kv.Value.Stop();
                    continue;
                }

                Vector2 dir = _directions.TryGetValue(kv.Key, out var d) ? d : Vector2.zero;
                float mult = _multipliers.TryGetValue(kv.Key, out var m) ? m : 1f;

                // 倒地：缓慢爬行
                if (state.CurrentState == PlayerState.Downed)
                    mult *= NetConstants.DownedSpeedMultiplier;

                // 有方向 → 移动；无方向 → 停
                if (dir.sqrMagnitude > 0.01f) kv.Value.SetVelocity(dir, mult);
                else kv.Value.Stop();
            }

            // ② 假体位置 → RuntimeData.Position
            foreach (var kv in _bodies)
                if (_states.TryGetValue(kv.Key, out var state))
                    state.SetPositionForSync(kv.Value.Position);

            // ③ 快照 30Hz
            _snapshotTimer += Time.fixedDeltaTime;
            if (_snapshotTimer < TickInterval) return;
            _snapshotTimer -= TickInterval;

            var snapshots = new List<PlayerSnapshot>();
            foreach (var kv in _states)
            {
                Vector2 dir = _facing.TryGetValue(kv.Key, out var f) ? f : Vector2.zero;
                bool moving = _directions.TryGetValue(kv.Key, out var d2) && d2.sqrMagnitude > 0.01f;
                float speed = moving ? NetConstants.MoveSpeed : 0f;

                snapshots.Add(new PlayerSnapshot
                {
                    PlayerId = kv.Key,
                    Position = kv.Value.Position,
                    MoveDirection = dir,
                    Speed = speed,
                    Health = kv.Value.CurrentHealth,
                    State = kv.Value.CurrentState,
                    Hunger = kv.Value.CurrentHunger,        
                    Thirst = kv.Value.CurrentThirst,        
                    Temperature = kv.Value.Temperature,     
                    IsBleeding = kv.Value.IsBleeding,
                });
            }

            _server.BroadcastSnapshot(snapshots);

            // 敌人快照
            var enemies = FindObjectsByType<EnemyEntity>(FindObjectsSortMode.None);
            var enemySnapshots = new List<EnemySnapshot>();
            foreach (var e in enemies)
                enemySnapshots.Add(new EnemySnapshot
                {
                    EnemyId = e.NetworkId,
                    Position = e.NetworkPosition,
                    Direction = e.NetworkDirection,
                    Speed = e.NetworkSpeed,
                    Health = e.NetworkHealth,
                    IsDead = e.IsDead,
                    AttackCount = e.AttackCount,
                });

            _server.BroadcastEnemySnapshot(enemySnapshots);

            // 生存衰减（饥饿/口渴/温度/出血）
            foreach (var kv in _survivalSystems)
                kv.Value.Tick(Time.fixedDeltaTime);


        }

        /// <summary>敌人攻击玩家（服务器扣血 + 出血）。上游：NetworkController；下游：PlayerRuntimeData.TakeDamage</summary>
        public void HandleEnemyAttack(int playerId, float damage, float bleedChance)
        {
            if (!_states.TryGetValue(playerId, out var state)) return;
            if (state.CurrentState == PlayerState.Downed || state.CurrentState == PlayerState.Dead) return;

            state.TakeDamage(damage);

            // 出血概率（和单机一致）
            if (bleedChance > 0f && Random.value < bleedChance)
                state.StartBleeding();

            _server.BroadcastDamage(0, playerId, damage, state.Position);
        u

        /// <summary>服务器：搜索箱子 → 生成掉落物 + 广播。上游：C2S_SearchChest。</summary>
        private void HandleSearchChest(string chestId)
        {
            var searchable = FindSearchable(chestId);
            if (searchable == null) return;

            searchable.SetSearched(true);

            foreach (var d in searchable.GenerateDrops())
            {
                Vector3 pos = searchable.transform.position +
                    new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(-0.8f, 0.8f), 0f);

                SpawnLootServer(d.config, d.amount, pos);
            }

            _server.BroadcastChestSearched(chestId);
        }
        /// <summary>服务器：拾取 → 移除掉落物 + 广播。上游：C2S_Pickup。</summary>
        private void HandlePickup(int lootId)
        {
            if (_lootById.TryGetValue(lootId, out var loot))
            {
                _lootById.Remove(lootId);
                if (loot != null)
                {
                    if (PoolManager.Instance != null) PoolManager.Instance.Despawn(_lootPrefab, loot);
                    else Destroy(loot.gameObject);
                }
            }

            _server.BroadcastLootDespawn(lootId);
        }

        /// <summary>服务器：生成掉落物 + 广播（箱子/点位/怪物共用）。上游：HandleSearchChest/MapSpawner/EnemyEntity。</summary>
        public void SpawnLootServer(BaseItemConfigSO config, int amount, Vector3 pos)
        {
            if (config == null) return;
            if (PoolManager.Instance == null || _lootPrefab == null) return;

            int lootId = _nextLootId++;

            var loot = PoolManager.Instance.Spawn(_lootPrefab, 5);
            if (loot == null) return;

            loot.transform.position = pos;
            loot.Setup(config, _lootPrefab, amount);
            loot.SetNetworkId(lootId);

            _lootById[lootId] = loot;
            _server.BroadcastLootSpawn(lootId, config.ItemId, amount, pos);
        }
        private Searchable FindSearchable(string chestId)
        {
            foreach (var s in FindObjectsByType<Searchable>(FindObjectsSortMode.None))
                if (s.BuildChestKey() == chestId) return s;
            return null;
        }

        /// <summary>服务器：使用物品效果（血量/饥饿/口渴/止血）。上游：C2S_UseItem。</summary>
        private void HandleUseItem(int playerId, int configId)
        {
            if (!_states.TryGetValue(playerId, out var state)) return;
            if (state.IsDead || state.IsDowned) return;

            var config = _itemDatabase != null ? _itemDatabase.GetById(configId) : null;
            if (config is not ConsumableConfigSO consumable) return;

            switch (consumable.Effect)
            {
                case ConsumableConfigSO.EffectType.Health: state.Heal(consumable.RestoreAmount); break;
                case ConsumableConfigSO.EffectType.Food: state.AddHunger(consumable.RestoreAmount); break;
                case ConsumableConfigSO.EffectType.Water: state.AddThirst(consumable.RestoreAmount); break;
                case ConsumableConfigSO.EffectType.StopBleeding: state.StopBleeding(); break;
            }
        }

        /// <summary>全灭检测：所有玩家倒地/死亡 → 结束。上游：FixedUpdate；下游：BroadcastGameOver</summary>
        private void CheckAllDowned()
        {
            if (_gameOver || _states.Count == 0) return;

            foreach (var kv in _states)
            {
                var state = kv.Value.CurrentState;
                if (state != PlayerState.Downed && state != PlayerState.Dead)
                    return;   // 还有人活着
            }

            _gameOver = true;
            _server.BroadcastGameOver();
        }
    }
}