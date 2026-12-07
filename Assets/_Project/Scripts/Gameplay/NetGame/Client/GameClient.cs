using Network.Protocol;
using Network.Shared;
using Network.Shared.Messages;
using System;
using System.Collections.Generic;
using KeepAlive.Gameplay.NetGame.Shared;
using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Client
{
    /// <summary>
    /// 客户端游戏门面：表现层只依赖这个接口，不碰 MsgId/消息类。
    /// </summary>
    public class GameClient
    {
        private readonly NetworkService _net;

        // ── 表现层订阅 ──
        public event Action<int, Vector2> OnPlayerSpawned;
        public event Action<int> OnPlayerDespawned;
        /// <summary>
        /// OnSnapshot 的订阅者是 NetworkController
        /// </summary>
        public event Action<List<PlayerSnapshot>> OnSnapshot;
        public event Action<int, int, float, Vector2> OnDamage;   // attackerId, targetId, damage, pos
        public event Action<int> OnDeath;                          // playerId
        public event Action<int> OnDowned;                  // playerId
        public event Action<int, int> OnRevived;            // playerId, rescuerId
        public event Action<int, Vector2, bool> OnAttackAnim;   // playerId, aim, isMelee
        public event Action<List<EnemySnapshot>> OnEnemySnapshot;
        public event Action<int, int, int, Vector2> OnLootSpawn;   // lootId, itemId, amount, pos
        public event Action<int> OnLootDespawn;                    // lootId
        public event Action<string> OnChestSearched;   // chestId
        public event Action OnGameOver;
        public GameClient(NetworkService net)
        {
            _net = net;
            RegisterHandlers();
        }

        private void RegisterHandlers()
        {
            _net.RegisterHandler<S2C_EntitySpawnMsg>((int)MsgId.S2C_EntitySpawn, msg =>
                OnPlayerSpawned?.Invoke(msg.PlayerId, new Vector2(msg.PosX, msg.PosY)));

            _net.RegisterHandler<S2C_EntityDespawnMsg>((int)MsgId.S2C_EntityDespawn, msg =>
                OnPlayerDespawned?.Invoke(msg.PlayerId));

            _net.RegisterHandler<S2C_SnapshotMsg>((int)MsgId.S2C_Snapshot, msg =>
            {
                var list = new List<PlayerSnapshot>();
                foreach (var p in msg.Players)
                    list.Add(new PlayerSnapshot
                    {
                        PlayerId = p.PlayerId,
                        Position = new Vector2(p.PosX, p.PosY),
                        MoveDirection = new Vector2(p.MoveX, p.MoveY),
                        Speed = p.Speed,
                        Health = p.Health,
                        State = (PlayerState)p.State,
                        Hunger = p.Hunger,             
                        Thirst = p.Thirst,             
                        Temperature = p.Temperature,   
                        IsBleeding = p.IsBleeding,     
                    });
                OnSnapshot?.Invoke(list);
            });

            _net.RegisterHandler<S2C_DamageMsg>((int)MsgId.S2C_Damage, msg =>
               OnDamage?.Invoke(msg.AttackerId, msg.TargetId, msg.Damage, new Vector2(msg.PosX, msg.PosY)));

            _net.RegisterHandler<S2C_DeathMsg>((int)MsgId.S2C_Death, msg =>
                OnDeath?.Invoke(msg.PlayerId));

            _net.RegisterHandler<S2C_PlayerDownedMsg>((int)MsgId.S2C_PlayerDowned, msg =>
                OnDowned?.Invoke(msg.PlayerId));

            _net.RegisterHandler<S2C_PlayerRevivedMsg>((int)MsgId.S2C_PlayerRevived, msg =>
                OnRevived?.Invoke(msg.PlayerId, msg.RescuerId));

            _net.RegisterHandler<S2C_AttackAnimMsg>((int)MsgId.S2C_AttackAnim, msg =>
                OnAttackAnim?.Invoke(msg.PlayerId, new Vector2(msg.AimX, msg.AimY), msg.IsMelee));

            _net.RegisterHandler<S2C_EnemySnapshotMsg>((int)MsgId.S2C_EnemySnapshot, msg =>
            {
              
                var list = new List<EnemySnapshot>();
                foreach (var e in msg.Enemies)
                    list.Add(new EnemySnapshot
                    {
                        EnemyId = e.EnemyId,
                        Position = new Vector2(e.PosX, e.PosY),
                        Direction = new Vector2(e.DirX, e.DirY),
                        Speed = e.Speed,
                        Health = e.Health,
                        IsDead = e.IsDead,
                        AttackCount = e.AttackCount,
                    });
                OnEnemySnapshot?.Invoke(list);
            });

            _net.RegisterHandler<S2C_LootSpawnMsg>((int)MsgId.S2C_LootSpawn, msg =>
           OnLootSpawn?.Invoke(msg.LootId, msg.ItemId, msg.Amount, new Vector2(msg.PosX, msg.PosY)));

            _net.RegisterHandler<S2C_LootDespawnMsg>((int)MsgId.S2C_LootDespawn, msg =>
                OnLootDespawn?.Invoke(msg.LootId));

            _net.RegisterHandler<S2C_ChestSearchedMsg>((int)MsgId.S2C_ChestSearched, msg =>
                OnChestSearched?.Invoke(msg.ChestId));

            _net.RegisterHandler<S2C_GameOverMsg>((int)MsgId.S2C_GameOver, msg =>
          OnGameOver?.Invoke());
        }

        // ── 表现层调用 ──
        public void SendInput(Vector2 move, float speedMultiplier)
        {
            _net.Send((int)MsgId.C2S_PlayerInput, new C2S_PlayerInputMsg
            {
                MoveX = move.x,
                MoveY = move.y,
                SpeedMultiplier = speedMultiplier,
            });
        }

        public void NotifySceneReady()
        {
            _net.Send((int)MsgId.C2S_SceneReady, new C2S_SceneReadyMsg());
        }
        public void SendAttack(Vector2 aim, bool isMelee)
        {
            _net.Send((int)MsgId.C2S_Attack, new C2S_AttackMsg { AimX = aim.x, AimY = aim.y, IsMelee = isMelee });
        }
        public void SendRevive(int targetId)
        {
            _net.Send((int)MsgId.C2S_Revive, new C2S_ReviveMsg { TargetId = targetId });
        }
        public void SendGiveUp()
        {
            _net.Send((int)MsgId.C2S_GiveUp, new C2S_GiveUpMsg());
        }

        public void SendSearchChest(string chestId)
        {
            _net.Send((int)MsgId.C2S_SearchChest, new C2S_SearchChestMsg { ChestId = chestId });
        }

        public void SendPickup(int lootId)
        {
            _net.Send((int)MsgId.C2S_Pickup, new C2S_PickupMsg { LootId = lootId });
        }

        public void SendUseItem(int configId)
        {
            _net.Send((int)MsgId.C2S_UseItem, new C2S_UseItemMsg { ConfigId = configId });
        }
    }
}