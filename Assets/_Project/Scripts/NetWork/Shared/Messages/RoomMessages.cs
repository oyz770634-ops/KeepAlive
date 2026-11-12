using ProtoBuf;
using System.Collections.Generic;

namespace Network.Shared.Messages
{
    // 玩家信息（用于下发）
    [ProtoContract]
    public class PlayerInfoMsg
    {
        [ProtoMember(1)] public int PlayerId;
        [ProtoMember(2)] public string CharacterName;
        [ProtoMember(3)] public int CharacterId;
        [ProtoMember(4)] public bool IsHost;
        [ProtoMember(5)] public int SlotIndex; // 坑位索引 (0-3)
    }

    // 客户端进房请求 (C2S)
    [ProtoContract]
    public class C2S_EnterRoomMsg
    {
        [ProtoMember(1)] public string CharacterName;
        [ProtoMember(2)] public int CharacterId;
    }

    // 服务器广播房间状态 (S2C)
    [ProtoContract]
    public class S2C_RoomStateMsg
    {
        [ProtoMember(1)] public int RoomId;
        [ProtoMember(2)] public int RecipientPlayerId;   // 新增：发给谁
        [ProtoMember(3)] public List<PlayerInfoMsg> Players = new List<PlayerInfoMsg>();
    }

    [ProtoContract]
    public class C2S_LeaveRoomMsg { } // 空包体即可

    [ProtoContract]
    public class S2C_RoomClosedMsg
    {
        [ProtoMember(1)] public string Reason;
    }

    [ProtoContract]
    public class C2S_StartGameMsg { } // 客户端请求开始

    [ProtoContract]
    public class S2C_StartGameMsg { } // 服务端广播开始
}