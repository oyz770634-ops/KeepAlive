using KeepAlive.Core;
using KeepAlive.Framework;
using KeepAlive.Gameplay.States;
using UnityEngine;

namespace KeepAlive.Gameplay
{
    public class GameLauncher : MonoBehaviour
    {
        private async void Start()
        {
            
            KeepAlive.Core.Logger.Info("GmaneLauncher","[Launcher] 游戏启动，准备进入主菜单...");

           

            // 稍微等一下，确保所有的 Manager 都完成了 Awake 初始化
            await System.Threading.Tasks.Task.Yield();

            // 启动全局状态机
            await GameFlowManager.Instance.StartWithAsync(new MainMenuState());
        }
    }
}