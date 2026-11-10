using UnityEngine;
using UnityEngine.UI;
using KeepAlive.Framework.UI;
using KeepAlive.Core;
using KeepAlive.Gameplay.Events.UI;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.UI
{
    public class MultiplayerMenuUI : UIBase
    {
        [Header("按钮绑定")]
        [SerializeField] private Button _btnCreateRoom;
        [SerializeField] private Button _btnJoinRoom;
        [SerializeField] private Button _btnBack;

        public override void OnInit()
        {
            _btnCreateRoom.onClick.AddListener(OnClickCreateRoom);
            _btnJoinRoom.onClick.AddListener(OnClickJoinRoom);
            _btnBack.onClick.AddListener(OnClickBack);
        }

        private void OnClickCreateRoom()
        {
            Logger.Info("UI", "点击了创建房间");
            EventBus.Publish(new RequestCreateRoomEvent());
        }

        private void OnClickJoinRoom()
        {
            Logger.Info("UI", "点击了加入房间");
            EventBus.Publish(new GoToJoinRoomEvent());
        }

        private void OnClickBack()
        {
            Logger.Info("UI", "取消选人，返回多人菜单");
            // 发布返回事件
            EventBus.Publish(new BackToMainMenuEvent());
        }
    }
}