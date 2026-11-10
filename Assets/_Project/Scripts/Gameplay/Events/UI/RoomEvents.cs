using KeepAlive.Core;
using System.Collections.Generic;

namespace KeepAlive.Gameplay.Events.UI
{
    public class PlayerUIData
    {
        public int PlayerId;
        public string CharacterName;
        public int CharacterId;
        public bool IsHost;
        public int SlotIndex;
        public bool IsMine; // 新增：是不是我
    }
    /// <summary>
    /// 房间数据循环更新
    /// </summary>
    public struct RoomDataUpdatedEvent : IEvent
    {
        public List<PlayerUIData> Players;
    }
    /// <summary>
    /// 退房事件
    /// </summary>
    public struct RoomClosedEvent : IEvent
    {
        public string Reason;
    }
}