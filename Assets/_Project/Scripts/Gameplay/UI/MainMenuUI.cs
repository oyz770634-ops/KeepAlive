using UnityEngine;
using UnityEngine.UI;
using KeepAlive.Framework.UI;
using KeepAlive.Core;
using KeepAlive.Gameplay.Events.UI;

namespace KeepAlive.Gameplay.UI
{
    public class MainMenuUI : UIBase
    {
        [Header("四大主按钮")]
        [SerializeField] private Button _btnSinglePlayer;
        [SerializeField] private Button _btnMultiplayer;
        [SerializeField] private Button _btnSettings;
        [SerializeField] private Button _btnQuit;

        public override void OnInit()
        {
            // 绑定点击事件
            _btnMultiplayer.onClick.AddListener(OnClickMultiplayer);
            _btnSinglePlayer.onClick.AddListener(OnClickSinglePlayer);
            _btnSettings.onClick.AddListener(() => Debug.Log("点击了设置"));
            _btnQuit.onClick.AddListener(() => Application.Quit());
        }

        private void OnClickMultiplayer()
        {
            // 向事件总线广播：我要去多人模式
            EventBus.Publish(new GoToMultiplayerEvent());
        }

        private void OnClickSinglePlayer()
        {
            EventBus.Publish(new GoToSinglePlayerEvent());
        }
    }
}