using KeepAlive.Gameplay.NetGame.Shared;
using Network.Protocol;
using Network.Server;
using Network.Shared;
using Network.Shared.Messages;
using System;
using System.Collections.Generic;
using UnityEngine;

namespace KeepAlive.Gameplay.NetGame.Server
{
    /// <summary>
    /// 服务器游戏门面：业务层只依赖这个接口，不碰 MsgId/消息类。
    /// 内部是唯一知道 C2S_PlayerInputMsg / S2C_SnapshotMsg 的地方。
    /// </summary>
    public class GameServer
    {
        private readonly ServerNetworkService _net;

        // ── 业务层订阅 ──
        public event Action<int, Vector2, float> OnPlayerInput;   // playerId, 移动, 速度倍率
        public event Action<int> OnSceneReady;             // playerId                                                       
        public event Action<int, Vector2, bool> OnAttack;   // playerId, aim, isMelee
        public event Action<int, int> OnRevive;   // (rescuerId, targetId)
        public event Action<int> OnGiveUp;        // (playerId)
        public event Action<string> OnSearchChest;   // chestId
        public event Action<int> OnPickup;           // lootId
        public event Action<int, int> OnUseItem;   // playerId, configId
        public GameServer(ServerNetworkService net)
        {
            _net = net;
            RegisterHandlers();
        }

        private void RegisterHandlers()
        {
            _net.RegisterHandler<C2S_PlayerInputMsg>((int)MsgId.C2S_PlayerInput, (session, msg) =>
            OnPlayerInput?.Invoke(session.PlayerId, new Vector2(msg.MoveX, msg.MoveY), msg.SpeedMultiplier));

            _net.RegisterHandler<C2S_SceneReadyMsg>((int)MsgId.C2S_SceneReady, (session, msg) =>
                OnSceneReady?.Invoke(session.PlayerId));

            _net.RegisterHandler<C2S_AttackMsg>((int)MsgId.C2S_Attack, (session, msg) =>
           OnAttack?.Invoke(session.PlayerId, new Vector2(msg.AimX, msg.AimY), msg.IsMelee));

            _net.RegisterHandler<C2S_ReviveMsg>((int)MsgId.C2S_Revive, (session, msg) =>
                OnRevive?.Invoke(session.PlayerId, msg.TargetId));

            _net.RegisterHandler<C2S_GiveUpMsg>((int)MsgId.C2S_GiveUp, (session, msg) =>
                OnGiveUp?.Invoke(session.PlayerId));

            _net.RegisterHandler<C2S_SearchChestMsg>((int)MsgId.C2S_SearchChest, (session, msg) =>
         OnSearchChest?.Invoke(msg.ChestId));

            _net.RegisterHandler<C2S_PickupMsg>((int)MsgId.C2S_Pickup, (session, msg) =>
                OnPickup?.Invoke(msg.LootId));

            _net.RegisterHandler<C2S_UseItemMsg>((int)MsgId.C2S_UseItem, (session, msg) =>
           OnUseItem?.Invoke(session.PlayerId, msg.ConfigId));
        }

        // ── 业务层调用 ──
        /// <summary>广播所有玩家（客户端收到后自行跳过自己）。</summary>
        public void BroadcastSpawns(IEnumerable<KeyValuePair<int, Vector2>> players)
        {
            foreach (var kv in players)
                _net.Broadcast((int)MsgId.S2C_EntitySpawn, new S2C_EntitySpawnMsg
                {
                    PlayerId = kv.Key,
                    PosX = kv.Value.x,
                    PosY = kv.Value.y,
                });
        }

        public void BroadcastDespawn(int playerId)
        {
            _net.Broadcast((int)MsgId.S2C_EntityDespawn, new S2C_EntityDespawnMsg { PlayerId = playerId });
        }

        public void BroadcastSnapshot(List<PlayerSnapshot> snapshots)
        {
            var msg = new S2C_SnapshotMsg();
            foreach (var s in snapshots)
                msg.Players.Add(new PlayerSnapshotMsg
                {
                    PlayerId = s.PlayerId,
                    PosX = s.Position.x,
                    PosY = s.Position.y,
                    MoveX = s.MoveDirection.x,
                    MoveY = s.MoveDirection.y,
                    Speed = s.Speed,
                    Health = s.Health,
                    State = (int)s.State,
                    Hunger = s.Hunger,            
                    Thirst = s.Thirst,            
                    Temperature = s.Temperature,  
                    IsBleeding = s.IsBleeding,    
                });

            _net.Broadcast((int)MsgId.S2C_Snapshot, msg);
        }

        public void BroadcastDamage(int attackerId, int targetId, float damage, Vector2 pos)
        {
            _net.Broadcast((int)MsgId.S2C_Damage, new S2C_DamageMsg
            {
                AttackerId = attackerId,
                TargetId = targetId,
                Damage = damage,
                PosX = pos.x,
                PosY = pos.y,
            });
        }

        public void BroadcastDeath(int playerId)
        {
            _net.Broadcast((int)MsgId.S2C_Death, new S2C_DeathMsg { PlayerId = playerId });
        }

        public void BroadcastDowned(int playerId)
        {
            _net.Broadcast((int)MsgId.S2C_PlayerDowned, new S2C_PlayerDownedMsg { PlayerId = playerId });
        }

        public void BroadcastRevived(int playerId, int rescuerId)
        {
            _net.Broadcast((int)MsgId.S2C_PlayerRevived, new S2C_PlayerRevivedMsg { PlayerId = playerId, RescuerId = rescuerId });
        }

        public void BroadcastAttackAnim(int playerId, Vector2 aim, bool isMelee)
        {
            _net.Broadcast((int)MsgId.S2C_AttackAnim, new S2C_AttackAnimMsg
            {
                PlayerId = playerId,
                IsMelee = isMelee,
                AimX = aim.x,
                AimY = aim.y,
            });
        }

        public void BroadcastEnemySnapshot(List<EnemySnapshot> enemies)
        {
            var msg = new S2C_EnemySnapshotMsg();
            foreach (var e in enemies)
                msg.Enemies.Add(new EnemySnapshotMsg
                {
                    EnemyId = e.EnemyId,
                    PosX = e.Position.x,
                    PosY = e.Position.y,
                    DirX = e.Direction.x,
                    DirY = e.Direction.y,
                    Speed = e.Speed,
                    Health = e.Health,
                    IsDead = e.IsDead,
                    AttackCount = e.AttackCount,
                });

            _net.Broadcast((int)MsgId.S2C_EnemySnapshot, msg);
        }

        public void BroadcastLootSpawn(int lootId, int itemId, int amount, Vector2 pos)
        {
            _net.Broadcast((int)MsgId.S2C_LootSpawn, new S2C_LootSpawnMsg
            {
                LootId = lootId,
                ItemId = itemId,
                Amount = amount,
                PosX = pos.x,
                PosY = pos.y,
            });
        }

        public void BroadcastLootDespawn(int lootId)
        {
            _net.Broadcast((int)MsgId.S2C_LootDespawn, new S2C_LootDespawnMsg { LootId = lootId });
        }

        public void BroadcastChestSearched(string chestId)
        {
            _net.Broadcast((int)MsgId.S2C_ChestSearched, new S2C_ChestSearchedMsg { ChestId = chestId });
        }
        public void BroadcastGameOver()
        {
            _net.Broadcast((int)MsgId.S2C_GameOver, new S2C_GameOverMsg());
        }
    }
}