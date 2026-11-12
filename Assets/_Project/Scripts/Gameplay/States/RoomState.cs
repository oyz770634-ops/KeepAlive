using KeepAlive.Core;
using KeepAlive.Framework;
using KeepAlive.Framework.FSM;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Events.Net;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.UI;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Analytics;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.States
{
    public class RoomState : IState
    {
        private string _ip;
        private int _port;
        private bool _isHost;

        public RoomState(string ip, int port, bool isHost)
        {
            _ip = ip;
            _port = port;
            _isHost = isHost;
        }

        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            Logger.Info("RoomState", $"[{Time.realtimeSinceStartup}] RoomState 开始进入，准备加载 UI, IsHost: {_isHost}");

            EventBus.Subscribe<RequestStartGameEvent>(OnRequestStartGame);
            EventBus.Subscribe<LeaveRoomEvent>(OnLeaveRoom);
            EventBus.Subscribe<RoomClosedEvent>(OnRoomClosed);
            EventBus.Subscribe<GameStartEvent>(OnGameStart);

            //Logger.Info("RoomState", $"[{Time.realtimeSinceStartup}] 开始 await OpenUIAsync");
            var ui = await UIManager.Instance.OpenUIAsync<RoomUI>("UI_RoomPanel");
            //Logger.Info("RoomState", $"[{Time.realtimeSinceStartup}] OpenUIAsync 结束，UI已加载");            
            if (ui is RoomUI roomUI)
            {
                if (_isHost) roomUI.SetupAsHost(_ip, _port);
                else roomUI.SetupAsClient();
            }
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("RoomState", "退出房间状态");
            EventBus.Unsubscribe<LeaveRoomEvent>(OnLeaveRoom);
            EventBus.Unsubscribe<RequestStartGameEvent>(OnRequestStartGame);
            EventBus.Unsubscribe<RoomClosedEvent>(OnRoomClosed);
            EventBus.Unsubscribe<GameStartEvent>(OnGameStart);

            UIManager.Instance.CloseUI("UI_RoomPanel", destroy: true);
            await Task.CompletedTask;
        }
        /// <summary>
        /// 玩家主动退出房间时调用
        /// </summary>
        /// <param name="evt"></param>
        private void OnLeaveRoom(LeaveRoomEvent evt)
        {
            Logger.Info("RoomState", "退出房间，准备返回多人菜单");
            //NetworkController.Instance.StopNetwork();
            NetworkController.Instance.LeaveRoom(); // 统一调用这个
            _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }
        /// <summary>
        /// host开启游戏
        /// </summary>
        /// <param name="evt"></param>
        private void OnRequestStartGame(RequestStartGameEvent evt)
        {
            Logger.Info("RoomState", "向网络层请求开始游戏...");
            // 通知网络层发包（只有房主会走到这里，因为客户端没有开始按钮）
            NetworkController.Instance.RequestStartGame();
        }

        /// <summary>
        /// 玩家被动退出房间时调用
        /// 被动收到房间解散的通知时由netcontro的OnClientReceiveRoomClosed方法发布，最后执行返回逻辑
        /// 同时在客户端中，服务端异常断开后也会发布这个方法
        /// </summary>
        /// <param name="evt"></param>
        private void OnRoomClosed(RoomClosedEvent evt)
        {
            // 此时网络已经在 NetworkController 里断开了
            _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }
        /// <summary>
        /// 客户端处理服务端的开始游戏广播
        /// </summary>
        /// <param name="evt"></param>
        private void OnGameStart(GameStartEvent evt)
        {
            Logger.Info("RoomState", "收到网络同步开始事件，准备进入战斗场景");
            // 状态机切换到战斗状态
            _ = GameFlowManager.Instance.ChangeStateAsync(new BattleState());
        }
    }
}