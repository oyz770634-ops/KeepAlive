using KeepAlive.Core;
using KeepAlive.Framework;
using KeepAlive.Framework.FSM;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.UI;
using System.Threading;
using System.Threading.Tasks;

namespace KeepAlive.Gameplay.States
{
    public class CharacterSelectState : IState
    {
        private bool _isHost;
        private string _targetIp;
        private int _targetPort;

        public CharacterSelectState(bool isHost, string ip = "127.0.0.1", int port = 8800)
        {
            _isHost = isHost;
            _targetIp = ip;
            _targetPort = port;
        }

        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            Logger.Info("CharacterSelectState", $"进入选人状态, IsHost: {_isHost}, Target: {_targetIp}:{_targetPort}");
            // 打开选人界面
            var ui = await UIManager.Instance.OpenUIAsync<CharacterSelectUI>("UI_CharacterSelectPanel");
            EventBus.Subscribe<CharacterConfirmedEvent>(OnCharacterConfirmed);
            EventBus.Subscribe<BackToMultiplayerMenuEvent>(OnBackToMultiplayerMenu);
            EventBus.Subscribe<HostRoomReadyEvent>(OnHostRoomReady);
            EventBus.Subscribe<NetworkConnectFailedEvent>(OnConnectFailed);
            // 把状态机的参数传给 UI（决定选完之后干嘛）
            if (ui is CharacterSelectUI selectUI)
                selectUI.Setup(_isHost);
            
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("CharacterSelectState", "退出选人状态");
            EventBus.Unsubscribe<CharacterConfirmedEvent>(OnCharacterConfirmed);
            EventBus.Unsubscribe<BackToMultiplayerMenuEvent>(OnBackToMultiplayerMenu);
            EventBus.Unsubscribe<HostRoomReadyEvent>(OnHostRoomReady);
            EventBus.Unsubscribe<NetworkConnectFailedEvent>(OnConnectFailed);
            //监听网络开服成功的信号

            UIManager.Instance.CloseUI("UI_CharacterSelectPanel", destroy: true);

            await Task.CompletedTask;
        }
        /// <summary>
        /// 前置由JoinRoomState和MultiplaerMenuState进入此状态并且两者传isHost参数决定后续不同的Net逻辑
        /// 玩家选择后进入房间,调用Network并且由OnClientReceiveRoomState触发HostRoomReadyEvent
        /// </summary>
        /// <param name="evt"></param>
        private void OnCharacterConfirmed(CharacterConfirmedEvent evt)
        {
            // 1. 将玩家选择存起来
            PlayerSession.CharacterName = evt.CharacterName;
            PlayerSession.CharacterId = evt.CharacterId;

            Logger.Info("CharacterSelectState", $"玩家确认: {PlayerSession.CharacterName}, 角色ID: {PlayerSession.CharacterId}，IsHost:{evt.IsHost}");

            if (evt.IsHost)
            {
                // 调用网络控制器启动服务器，连上后会自动发出 HostRoomReadyEvent
                NetworkController.Instance.StartHost(evt.CharacterName, evt.CharacterId);
            }
            else
            {
                // 修改：非房主发起客户端连接
                NetworkController.Instance.StartClient(_targetIp, _targetPort, evt.CharacterName, evt.CharacterId);
            }
        }
        /// <summary>
        /// 处理返回事件
        /// </summary>
        /// <param name="evt"></param>
        private void OnBackToMultiplayerMenu(BackToMultiplayerMenuEvent evt)
        {
            Logger.Info("CharacterSelectState", "返回到多人选择界面");
            // 切回多人菜单状态
            _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }

        /// <summary>
        /// 接收网络信号，正式切到房间
        /// </summary>
        /// <param name="evt"></param>
        private void OnHostRoomReady(HostRoomReadyEvent evt)
        {
            Logger.Info("CharacterSelectState", $"服务器已就绪 IP:{evt.IP}，进入房间页面！");
            _ = GameFlowManager.Instance.ChangeStateAsync(new RoomState(evt.IP, evt.Port, _isHost));
        }
        /// <summary>
        /// 客户端连接时网络连接失败后调用，直接退回主菜单
        /// </summary>
        /// <param name="evt"></param>
        private void OnConnectFailed(NetworkConnectFailedEvent evt)
        {
            Logger.Error("Gameplay", $"连接房主失败: {evt.Reason}");
            // 给 UI 弹个提示（此处简化，直接退回主菜单）
            _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }
    }
}