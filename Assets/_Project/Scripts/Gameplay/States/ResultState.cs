using System.Threading;
using System.Threading.Tasks;
using KeepAlive.Core;
using KeepAlive.Framework;
using KeepAlive.Framework.FSM;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Events.UI;
using KeepAlive.Gameplay.UI;

namespace KeepAlive.Gameplay.States
{
    public class ResultState : IState
    {
        private float _survivalSeconds;

        public ResultState(float survivalSeconds)
        {
            _survivalSeconds = survivalSeconds;
        }
        /// <summary>
        /// 玩家死亡后由BattleState主动触发切换逻辑
        /// 内部则进入结算面板逻辑
        /// </summary>
        /// <param name="ct"></param>
        /// <returns></returns>
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            Logger.Info("ResultState", "进入结算状态");

            EventBus.Subscribe<BackToMainMenuFromResultEvent>(OnBackToMenu);

            // 打开结算面板
            var ui = await UIManager.Instance.OpenUIAsync<ResultUI>("UI_ResultPanel");

            if (ui is ResultUI resultUI)
            {
                resultUI.SetResult(_survivalSeconds);
            }
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("ResultState", "退出结算状态");

            EventBus.Unsubscribe<BackToMainMenuFromResultEvent>(OnBackToMenu);
            UIManager.Instance.CloseUI("UI_ResultPanel", destroy: true);

            await Task.CompletedTask;
        }

        private void OnBackToMenu(BackToMainMenuFromResultEvent evt)
        {
            // 切回主菜单状态
            _ = GameFlowManager.Instance.ChangeStateAsync(new MainMenuState());
        }
    }
}