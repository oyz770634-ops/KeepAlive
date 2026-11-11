using KeepAlive.Core;
using KeepAlive.Framework;
using KeepAlive.Framework.FSM;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Controllers;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Events.Net;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.UI;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace KeepAlive.Gameplay.States
{
    public class CharacterSelectState : IState
    {
        private GameMode _mode;
        /// <summary>
        /// 它是连接“玩家点击的哪个格子”和“硬盘上存哪个文件”的唯一桥梁
        /// 对于 UI：slotIndex 就是这个 UI 组件在列表里的数组下标。
        ///对于业务层：slotIndex 就是当前正在操作哪一份游戏档案。
        ///对于存储层：slotIndex 就是文件名后缀。
        /// </summary>
        private int _slotIndex;
        //private bool _isHost;
        private string _targetIp;
        private int _targetPort;

        public CharacterSelectState(GameMode mode, int slotIndex = -1, string ip = "127.0.0.1", int port = 8800)
        {
            _mode = mode;
            _slotIndex = slotIndex;
            //_isHost = isHost;
            _targetIp = ip;
            _targetPort = port;
        }

        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            Logger.Info("CharacterSelectState", $"进入选人状态, IsHost: {_mode==GameMode.MultiplayerHost}, Target: {_targetIp}:{_targetPort}");
            // 打开选人界面
            var ui = await UIManager.Instance.OpenUIAsync<CharacterSelectUI>("UI_CharacterSelectPanel");
            EventBus.Subscribe<CharacterConfirmedEvent>(OnCharacterConfirmed);
            EventBus.Subscribe<BackToMultiplayerMenuEvent>(OnBackToMenu);
            EventBus.Subscribe<HostRoomReadyEvent>(OnHostRoomReady);
            EventBus.Subscribe<NetworkConnectFailedEvent>(OnConnectFailed);
            // 把状态机的参数传给 UI（决定选完之后干嘛）
            if (ui is CharacterSelectUI selectUI)
                selectUI.Setup(_mode != GameMode.SinglePlayer && _mode == GameMode.MultiplayerHost);
            
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("CharacterSelectState", "退出选人状态");
            EventBus.Unsubscribe<CharacterConfirmedEvent>(OnCharacterConfirmed);
            EventBus.Unsubscribe<BackToMultiplayerMenuEvent>(OnBackToMenu);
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

            Logger.Info("CharacterSelectState", $"玩家确认: {PlayerSession.CharacterName}, 角色ID: {PlayerSession.CharacterId}，当前模式{_mode}0:单人/1:服务端/2:客户端");

            /*if (evt.IsHost)
            //{
            //    // 调用网络控制器启动服务器，连上后会自动发出 HostRoomReadyEvent
            //    NetworkController.Instance.StartHost(evt.CharacterName, evt.CharacterId);
            //}
            //else
            //{
            //    // 修改：非房主发起客户端连接
            //    NetworkController.Instance.StartClient(_targetIp, _targetPort, evt.CharacterName, evt.CharacterId);
            */
            if (_mode == GameMode.SinglePlayer)
            {
                // 单机模式：创建存档并直接进战斗
                var newSave = new SaveSlotMetaData
                {
                    SlotIndex = _slotIndex,
                    HasData = true,
                    CharacterName = evt.CharacterName,
                    CharacterId = evt.CharacterId,
                    SurvivalDays = 1
                };
                SaveManager.SaveMetaData(_slotIndex, newSave);

                Logger.Info("CharacterSelectState", "创建单机存档成功，进入战斗");
                _ = GameFlowManager.Instance.ChangeStateAsync(new BattleState());
            }
            else if (_mode == GameMode.MultiplayerHost)
            {
                NetworkController.Instance.StartHost(evt.CharacterName, evt.CharacterId);
            }
            else if (_mode == GameMode.MultiplayerClient)
            {
                NetworkController.Instance.StartClient(_targetIp, _targetPort, evt.CharacterName, evt.CharacterId);
            }

        }
        [Obsolete("此方法已彻底废弃，请使用 OnBackToMenu。", true)]
        private void OnBackToMultiplayerMenu(BackToMultiplayerMenuEvent evt)
        {
            Logger.Info("CharacterSelectState", "返回到多人选择界面");
            // 切回多人菜单状态
            _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }
        /// <summary>
        /// 处理返回事件
        /// </summary>
        /// <param name="evt"></param>
        private void OnBackToMenu(BackToMultiplayerMenuEvent evt)
        {
            // 如果是单机模式进来的，应该退回存档界面；联机退回多人菜单
            if (_mode == GameMode.SinglePlayer)
                _ = GameFlowManager.Instance.ChangeStateAsync(new SaveSlotState());
            else
                _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }




        /// <summary>
        /// 接收网络信号，正式切到房间
        /// </summary>
        /// <param name="evt"></param>
        private void OnHostRoomReady(HostRoomReadyEvent evt)
        {
            Logger.Info("CharacterSelectState", $"服务器已就绪 IP:{evt.IP}，进入房间页面！");
            _ = GameFlowManager.Instance.ChangeStateAsync(new RoomState(evt.IP, evt.Port, _mode == GameMode.MultiplayerHost));
        }
        /// <summary>
        /// 客户端连接时网络连接失败后调用，直接退回主菜单
        /// </summary>
        /// <param name="evt"></param>
        private void OnConnectFailed(NetworkConnectFailedEvent evt)
        {
            Logger.Error("CharacterSelectState", $"连接房主失败: {evt.Reason},回退主菜单（后续需要修正优化）");
            // 给 UI 弹个提示（此处简化，直接退回主菜单）
            _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }
    }
}