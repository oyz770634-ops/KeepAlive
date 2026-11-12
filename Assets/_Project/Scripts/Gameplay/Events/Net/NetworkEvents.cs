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

    /// <summary>
    /// 网络层收到服务器广播后发出，状态机监听并切场景
    /// </summary>
    public struct GameStartEvent : IEvent { }
}