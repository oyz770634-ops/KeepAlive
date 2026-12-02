using System.Collections.Generic;
using ProtoBuf;

namespace KeepAlive.Gameplay.Data
{
    /// <summary>单机存档根数据（ProtoBuf，配合现有 SaveManager 加密存储）</summary>
    [ProtoContract]
    public class SaveData
    {
        [ProtoMember(1)] public int Version = 1;
        [ProtoMember(2)] public float PlayTime;

        [ProtoMember(3)] public PlayerSaveData Player;
        [ProtoMember(4)] public List<ItemSaveData> Items = new List<ItemSaveData>();
        [ProtoMember(5)] public List<string> UnlockedRecipes = new List<string>();
        [ProtoMember(6)] public List<ChestSaveData> Chests = new List<ChestSaveData>();
    }

    [ProtoContract]
    public class PlayerSaveData
    {
        [ProtoMember(1)] public float PosX;
        [ProtoMember(2)] public float PosY;
        [ProtoMember(3)] public float Health;
        [ProtoMember(4)] public float Hunger;
        [ProtoMember(5)] public float Thirst;
        [ProtoMember(6)] public float Temperature;
        [ProtoMember(7)] public bool IsBleeding;
    }

    [ProtoContract]
    public class ItemSaveData
    {
        [ProtoMember(1)] public int ConfigId;
        [ProtoMember(2)] public int Amount;
        [ProtoMember(3)] public string ContainerKey;   // Hands/Backpack/.../Slot_0..Slot_6
        [ProtoMember(4)] public int GridX;
        [ProtoMember(5)] public int GridY;
        [ProtoMember(6)] public bool Rotated;
    }

    [ProtoContract]
    public class ChestSaveData
    {
        [ProtoMember(1)] public string ChestKey;   // 场景层级路径
        [ProtoMember(2)] public bool Searched;
    }
}