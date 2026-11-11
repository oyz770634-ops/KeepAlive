using KeepAlive.Core;

namespace KeepAlive.Gameplay.Events.UI
{
    // 导航事件
    public struct GoToSinglePlayerEvent : IEvent { }

    // 槽位操作事件
    public struct RequestNewSaveEvent : IEvent { public int SlotIndex; }
    public struct RequestLoadSaveEvent : IEvent { public int SlotIndex; }
}