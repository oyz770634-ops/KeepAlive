using KeepAlive.Core;
using KeepAlive.Framework;
using KeepAlive.Framework.FSM;
using KeepAlive.Framework.Scene;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.UI;
using System.Threading;
using System.Threading.Tasks;

namespace KeepAlive.Gameplay.States
{
    public class MainMenuState : IState
    {
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            //UI状态机实现事件监听，与跳转
            Logger.Info("Gameplay", "进入主菜单状态");

            // 确保回到主菜单场景（战斗结束返回时 BattleScene 仍在）
            await SceneLoader.Instance.EnsureSceneAsync("MainScene");

            // 异步加载并打开主菜单面板 (这里的 Key 必须和 Addressable 里的一致)
            await UIManager.Instance.OpenUIAsync<MainMenuUI>("UI_MainMenuPanel");

            // 监听跳转事件
            EventBus.Subscribe<GoToMultiplayerEvent>(OnGoToMultiplayer);
            EventBus.Subscribe<GoToSinglePlayerEvent>(OnGoToSinglePlayer);
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("Gameplay", "退出主菜单状态");

            // 取消事件监听，防止内存泄漏
            EventBus.Unsubscribe<GoToMultiplayerEvent>(OnGoToMultiplayer);
            // 在 OnExitAsync 中退订
            EventBus.Unsubscribe<GoToSinglePlayerEvent>(OnGoToSinglePlayer);

            // 关闭并彻底销毁界面，释放内存
            UIManager.Instance.CloseUI("UI_MainMenuPanel", destroy: true);

            await Task.CompletedTask;
        }

        private void OnGoToMultiplayer(GoToMultiplayerEvent evt)
        {
            // 收到事件，切换状态机
            _ = GameFlowManager.Instance.ChangeStateAsync(new MultiplayerMenuState());
        }

        private void OnGoToSinglePlayer(GoToSinglePlayerEvent evt)
        {
            _ = GameFlowManager.Instance.ChangeStateAsync(new SaveSlotState());
        }
    }
}
