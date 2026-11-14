using KeepAlive.Core;

// 命名空间加上 .UI，和物理文件夹对齐
namespace KeepAlive.Gameplay.Events.UI
{
    /// <summary>
    /// 导航事件：请求从主菜单进入多人模式页面
    /// </summary>
    public struct GoToMultiplayerEvent : IEvent { }

    /// <summary>
    /// 导航事件：请求返回主菜单
    /// </summary>
    public struct BackToMainMenuEvent : IEvent { }

    /// <summary>
    /// UI 发出：请求退出房间
    /// </summary>
    public struct LeaveRoomEvent : IEvent { }
    /// <summary>
    /// UI 发出：房主请求开始游戏
    /// </summary>
    public struct RequestStartGameEvent : IEvent { }

    /// <summary>
    /// 请求创建房间（作为 Host）
    /// </summary>
    public struct RequestCreateRoomEvent : IEvent { }

    /// <summary>
    /// 请求加入房间（准备进入输入 IP 页面）
    /// </summary>
    public struct GoToJoinRoomEvent : IEvent { }

    /// <summary>
    /// 请求进入选人界面。参数 IsHost 表示是房主（开房）还是普通玩家（加入房间）
    /// </summary>
    public struct GoToCharacterSelectEvent : IEvent
    {
        public bool IsHost;
    }

    /// <summary>
    /// 玩家在界面确认了角色和名字
    /// </summary>
    public struct CharacterConfirmedEvent : IEvent
    {
        public string CharacterName;
        public int CharacterId;
        public bool IsHost; // 确认完后，如果是Host就要去开服
    }
    /// <summary>
    /// 从选人页面返回多人菜单页面
    /// </summary>
    public struct BackToMultiplayerMenuEvent : IEvent { }

    // 在 KeepAlive.Gameplay.Events.UI 命名空间下新增：
    public struct RequestJoinRoomEvent : IEvent
    {
        public string IP;
        public int Port;
    }

    /// <summary>
    /// 网络连接失败事件（用于 UI 提示并退回选人界面）
    /// </summary>
    public struct NetworkConnectFailedEvent : IEvent
    {
        public string Reason;
    }


    /// <summary>
    /// 战斗结束（触发结算）
    /// </summary>
    public struct GameOverEvent : IEvent
    {
        public float SurvivalTime;
    }

    /// <summary>
    /// 从结算界面返回主菜单
    /// </summary>
    public struct BackToMainMenuFromResultEvent : IEvent { }

}