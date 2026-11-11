using KeepAlive.Core;

namespace KeepAlive.Gameplay.Events.Net
{
    /// <summary>
    /// 房间准备就绪，可以进入房间页面了
    /// </summary>
    public struct HostRoomReadyEvent : IEvent
    {
        public string IP;
        public int Port;
    }
}