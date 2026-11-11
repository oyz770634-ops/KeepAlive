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
    public class MultiplayerMenuState : IState
    {
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            Logger.Info("MultiplayerMenuState", "进入多人模式菜单状态 ");
            // 1. 打开多人菜单 UI
            await UIManager.Instance.OpenUIAsync<MultiplayerMenuUI>("UI_MultiplayerMenuPanel");

            // 2. 监听 UI 发来的事件
            EventBus.Subscribe<BackToMainMenuEvent>(OnBackToMainMenu);
            EventBus.Subscribe<GoToJoinRoomEvent>(OnGoToJoinRoom);
            EventBus.Subscribe<RequestCreateRoomEvent>(OnRequestCreateRoom);
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("MultiplayerMenuState", "退出多人模式菜单状态");

            // 1. 取消监听
            EventBus.Unsubscribe<BackToMainMenuEvent>(OnBackToMainMenu);
            EventBus.Unsubscribe<GoToJoinRoomEvent>(OnGoToJoinRoom);
            EventBus.Unsubscribe<RequestCreateRoomEvent>(OnRequestCreateRoom);

            // 2. 关闭并销毁 UI
            UIManager.Instance.CloseUI("UI_MultiplayerMenuPanel", destroy: true);

            await Task.CompletedTask;
        }

        // ── 事件回调 ──

        private void OnBackToMainMenu(BackToMainMenuEvent evt)
        {
            _ = GameFlowManager.Instance.ChangeStateAsync(new MainMenuState());
        }

        private void OnGoToJoinRoom(GoToJoinRoomEvent evt)
        {
            // TODO: 下一步实现 JoinRoomState（输入 IP 页面）
            Logger.Info("MultiplayerMenuState", "准备切换到输入 IP 页面 ");
            _ = GameFlowManager.Instance.ChangeStateAsync(new JoinRoomState());
        }

        private void OnRequestCreateRoom(RequestCreateRoomEvent evt)
        {
            Logger.Info("MultiplayerMenuState", "准备进入选人页面 (Host模式)...");
            // 切换到选人状态，传 true 表示是房主
            _ = GameFlowManager.Instance.ChangeStateAsync(new CharacterSelectState(GameMode.MultiplayerHost));
        }
    }
}
