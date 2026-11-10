using KeepAlive.Core;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Events.UI;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.UI
{
    public class JoinRoomUI : UIBase
    {
        [SerializeField] private TMP_InputField _inputIP;
        [SerializeField] private TMP_InputField _inputPort;
        [SerializeField] private Button _btnJoin;
        [SerializeField] private Button _btnBack;

        public override void OnInit()
        {
            _btnJoin.onClick.AddListener(OnClickJoin);
            _btnBack.onClick.AddListener(OnClickBack);
        }

        public override void OnShow()
        {
            _inputIP.text = "127.0.0.1"; // 默认测试用
            _inputPort.text = "8800";
            _btnJoin.interactable = true;
        }

        private void OnClickJoin()
        {
            if (string.IsNullOrEmpty(_inputIP.text)) return;

            _btnJoin.interactable = false; // 防连点

            int port = 8800;
            int.TryParse(_inputPort.text, out port);

            // 发布事件：请求连接
            EventBus.Publish(new RequestJoinRoomEvent
            {
                IP = _inputIP.text,
                Port = port
            });
        }

        private void OnClickBack()
        {
            EventBus.Publish(new BackToMultiplayerMenuEvent());
        }
    }
}
