using KeepAlive.Core;
using KeepAlive.Framework;
using KeepAlive.Framework.FSM;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.UI;
using System.Threading;
using System.Threading.Tasks;

namespace KeepAlive.Gameplay.States
{
    public class JoinRoomState : IState
    {
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            Logger.Info("Gameplay", "进入输入 IP 状态");

            EventBus.Subscribe<RequestJoinRoomEvent>(OnRequestJoinRoom);
            EventBus.Subscribe<BackToMultiplayerMenuEvent>(OnBackToMenu);

            await UIManager.Instance.OpenUIAsync<JoinRoomUI>("UI_JoinRoomPanel");
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            EventBus.Unsubscribe<RequestJoinRoomEvent>(OnRequestJoinRoom);
            EventBus.Unsubscribe<BackToMultiplayerMenuEvent>(OnBackToMenu);

            UIManager.Instance.CloseUI("UI_JoinRoomPanel", destroy: true);
            await Task.CompletedTask;
        }
        /// <summary>
        /// 通过在JoinRoom中点击确认触发，后续到ChracterSelect中调用confirm时不传入isHost后走非主机逻辑
        /// </summary>
        /// <param name="evt"></param>
        private void OnRequestJoinRoom(RequestJoinRoomEvent evt)
        {
            // 把输入的 IP 和 Port 传给选人状态
            _ = GameFlowManager.Instance.ChangeStateAsync(new CharacterSelectState(GameMode.MultiplayerClient, -1,evt.IP, evt.Port));
        }

        private void OnBackToMenu(BackToMultiplayerMenuEvent evt)
        {
            _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }
    }
}
