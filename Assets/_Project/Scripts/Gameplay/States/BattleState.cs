using System.Threading;
using System.Threading.Tasks;
using KeepAlive.Core;
using KeepAlive.Framework.FSM;
using KeepAlive.Framework.Scene;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.States
{
    public class BattleState : IState
    {
        public async Task OnEnterAsync(CancellationToken ct = default)
        {
            Logger.Info("BattleState", "进入战斗状态，开始加载战斗场景");

            // 不需要打开任何 Loading UI！
            // 此时 SceneLoader 会发出 EventBus 事件，常驻的 TransitionCanvas 会自动收到并变黑

            // 2. 调用场景加载器 (自动清理旧模块和资源)
            bool success = await SceneLoader.Instance.LoadSceneAsync("BattleScene");

            if (success)
            {
                Logger.Info("BattleState", "战斗场景加载成功！准备生成实体...");
            }
            else
            {
                Logger.Error("BattleState", "战斗场景加载失败！");
            }
        }

        public void OnUpdate() { }

        public async Task OnExitAsync(CancellationToken ct = default)
        {
            Logger.Info("BattleState", "退出战斗状态");
            // 这里可以清理战斗内的 UI、对象池等
            await Task.CompletedTask;
        }
    }
}
