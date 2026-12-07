using System.Collections.Generic;
using ProtoBuf;

namespace Network.Shared.Messages
{
    /// <summary>客户端 → 服务器：玩家输入</summary>
    [ProtoContract]
    public class C2S_PlayerInputMsg
    {
        [ProtoMember(1)] public float MoveX;
        [ProtoMember(2)] public float MoveY;
        [ProtoMember(3)] public float SpeedMultiplier = 1f;   // 新增：1=正常，1.5=冲刺，0.5=蹲
    }

    /// <summary>单个玩家的快照</summary>
    [ProtoContract]
    public class PlayerSnapshotMsg
    {
        [ProtoMember(1)] public int PlayerId;
        [ProtoMember(2)] public float PosX;
        [ProtoMember(3)] public float PosY;
        [ProtoMember(4)] public float MoveX;   
        [ProtoMember(5)] public float MoveY;  
        [ProtoMember(6)] public float Speed;
        [ProtoMember(7)] public float Health;
        [ProtoMember(8)] public int State;   // ← PlayerState 的 int 值
        [ProtoMember(10)] public float Hunger;
        [ProtoMember(11)] public float Thirst;
        [ProtoMember(12)] public float Temperature;
        [ProtoMember(13)] public bool IsBleeding;
    }


    [ProtoContract]
    public class EnemySnapshotMsg
    {
        [ProtoMember(1)] public int EnemyId;
        [ProtoMember(2)] public float PosX;
        [ProtoMember(3)] public float PosY;
        [ProtoMember(4)] public float DirX;
        [ProtoMember(5)] public float DirY;
        [ProtoMember(6)] public float Speed;
        [ProtoMember(7)] public float Health;
        [ProtoMember(8)] public bool IsDead;
        [ProtoMember(9)] public int AttackCount;
    }

    [ProtoContract]
    public class S2C_EnemySnapshotMsg
    {
        [ProtoMember(1)] public List<EnemySnapshotMsg> Enemies = new List<EnemySnapshotMsg>();
    }

    /// <summary>服务器 → 客户端：全量快照（20Hz）</summary>
    [ProtoContract]
    public class S2C_SnapshotMsg
    {
        [ProtoMember(1)] public int Tick;
        [ProtoMember(2)] public List<PlayerSnapshotMsg> Players = new List<PlayerSnapshotMsg>();
    }

    /// <summary>服务器 → 客户端：玩家生成</summary>
    [ProtoContract]
    public class S2C_EntitySpawnMsg
    {
        [ProtoMember(1)] public int PlayerId;
        [ProtoMember(2)] public float PosX;
        [ProtoMember(3)] public float PosY;
    }

    /// <summary>服务器 → 客户端：玩家离开</summary>
    [ProtoContract]
    public class S2C_EntityDespawnMsg
    {
        [ProtoMember(1)] public int PlayerId;
    }

    /// <summary>客户端 → 服务器：我已进入战斗场景，请发送现有玩家</summary>
    [ProtoContract]
    public class C2S_SceneReadyMsg { }

    /// <summary>客户端 → 服务器：攻击请求</summary>
    [ProtoContract]
    public class C2S_AttackMsg
    {
        [ProtoMember(1)] public float AimX;
        [ProtoMember(2)] public float AimY;
        [ProtoMember(3)] public bool IsMelee;
    }

    /// <summary>服务器 → 客户端：伤害事件</summary>
    [ProtoContract]
    public class S2C_DamageMsg
    {
        [ProtoMember(1)] public int AttackerId;
        [ProtoMember(2)] public int TargetId;
        [ProtoMember(3)] public float Damage;
        [ProtoMember(4)] public float PosX;
        [ProtoMember(5)] public float PosY;
    }

    /// <summary>服务器 → 客户端：死亡事件</summary>
    [ProtoContract]
    public class S2C_DeathMsg
    {
        [ProtoMember(1)] public int PlayerId;
    }

    [ProtoContract]
    public class C2S_ReviveMsg
    {
        [ProtoMember(1)] public int TargetId;
    }

    [ProtoContract]
    public class C2S_GiveUpMsg { }

    [ProtoContract]
    public class S2C_PlayerDownedMsg
    {
        [ProtoMember(1)] public int PlayerId;
    }

    [ProtoContract]
    public class S2C_PlayerRevivedMsg
    {
        [ProtoMember(1)] public int PlayerId;
        [ProtoMember(2)] public int RescuerId;
    }

    /// <summary>服务器 → 客户端：攻击动画（远端看到别人攻击）</summary>
    [ProtoContract]
    public class S2C_AttackAnimMsg
    {
        [ProtoMember(1)] public int PlayerId;
        [ProtoMember(2)] public bool IsMelee;
        [ProtoMember(3)] public float AimX;
        [ProtoMember(4)] public float AimY;
    }


    [ProtoContract]
    public class C2S_SearchChestMsg
    {
        [ProtoMember(1)] public string ChestId;
    }

    [ProtoContract]
    public class S2C_LootSpawnMsg
    {
        [ProtoMember(1)] public int LootId;
        [ProtoMember(2)] public int ItemId;    // ConfigId
        [ProtoMember(3)] public int Amount;
        [ProtoMember(4)] public float PosX;
        [ProtoMember(5)] public float PosY;
    }

    [ProtoContract]
    public class C2S_PickupMsg
    {
        [ProtoMember(1)] public int LootId;
    }

    [ProtoContract]
    public class S2C_LootDespawnMsg
    {
        [ProtoMember(1)] public int LootId;
    }

    [ProtoContract]
    public class S2C_ChestSearchedMsg
    {
        [ProtoMember(1)] public string ChestId;
    }

    [ProtoContract]
    public class C2S_UseItemMsg
    {
        [ProtoMember(1)] public int ConfigId;
    }

    [ProtoContract]
    public class S2C_GameOverMsg { }
}