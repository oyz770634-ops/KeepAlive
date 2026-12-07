namespace Network.Shared
{
    /// <summary>
    /// 消息号枚举
    /// </summary>
    public enum MsgId
    {
        // 系统级 (1 - 99)
        Ping = 1,
        Pong = 2,

        // 业务级 (1000+)
        C2S_Login = 1001,   // Client to Server
        S2C_Login = 1002,   // Server to Client

        C2S_Chat = 2001,
        S2C_Chat = 2002,

        C2S_EnterRoom = 3001, 
        S2C_RoomState = 3002,

        C2S_LeaveRoom = 3003,
        S2C_RoomClosed = 3004,

        C2S_StartGame = 3101, // 房主请求开始
        S2C_StartGame = 3102, // 服务端广播开始


        // 游戏同步 (4000+)
        C2S_PlayerInput = 4001,   // Client → Server
        S2C_Snapshot = 4002,   // Server → Client (20Hz)
        S2C_EntitySpawn = 4003,
        S2C_EntityDespawn = 4004,
        C2S_SceneReady = 4005,
        C2S_Attack = 4006,
        S2C_Damage = 4007,
        S2C_Death = 4008,
        C2S_Revive = 4009,
        C2S_GiveUp = 4010,
        S2C_PlayerDowned = 4011,
        S2C_PlayerRevived = 4012,
        S2C_AttackAnim = 4013,
        S2C_EnemySnapshot = 4014,


        C2S_SearchChest = 4015,
        S2C_LootSpawn = 4016,
        C2S_Pickup = 4017,
        S2C_LootDespawn = 4018,
        S2C_ChestSearched = 4019,
        C2S_UseItem = 4020,
        S2C_GameOver = 4021,
    }
}