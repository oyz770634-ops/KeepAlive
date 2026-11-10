using UnityEngine;
using UnityEngine.UI;
using KeepAlive.Framework.UI;
using KeepAlive.Core;
using KeepAlive.Gameplay.Events.UI;
using Logger = KeepAlive.Core.Logger;
using TMPro;

namespace KeepAlive.Gameplay.UI
{
    public class CharacterSelectUI : UIBase
    {
        [Header("角色选择 (可以先当占位)")]
        [SerializeField] private Button _btnChar1;
        [SerializeField] private TextMeshProUGUI _textChar1;
        [SerializeField] private Button _btnChar2;
        [SerializeField] private TextMeshProUGUI _textChar2;
        [SerializeField] private Button _btnChar3;
        [SerializeField] private TextMeshProUGUI _textChar3;
        [SerializeField] private Button _btnChar4;
        [SerializeField] private TextMeshProUGUI _textChar4;
        [Header("信息输入")]
        [SerializeField] private Button _btnConfirm;
        [SerializeField] private Button _btnBack;

        // 当前选中的角色ID和从哪来的标识（是不是Host）
        private int _selectedCharId = -1;
        private string _selectedCharName = string.Empty;
        private bool _isHost;

        /// <summary>
        /// UIManager 实例化后，由 State 调用注入参数
        /// </summary>
        public void Setup(bool isHost)
        {
            _isHost = isHost;
            // 默认选中第一个角色，防止玩家不选直接点确认导致名字为空
            SelectChar(1, _textChar1.text);
        }
        public override void OnShow()
        {
            // 每次显示界面时，恢复按钮的点击状态
            _btnConfirm.interactable = true;
        }

        public override void OnInit()
        {
            _btnChar1.onClick.AddListener(() => SelectChar(1,_textChar1.text));
            _btnChar2.onClick.AddListener(() => SelectChar(2,_textChar2.text));
            _btnChar3.onClick.AddListener(() => SelectChar(3, _textChar3.text));
            _btnChar4.onClick.AddListener(() => SelectChar(4, _textChar4.text));


            _btnConfirm.onClick.AddListener(OnClickConfirm);
            _btnBack.onClick.AddListener(OnClickBack);
        }

        private void SelectChar(int charId,string charName)
        {
            _selectedCharId = charId;
            _selectedCharName = charName;
            Logger.Info("UI", $"选中角色 ID: {charId}");
        }

        private void OnClickConfirm()
        {
            //if (string.IsNullOrEmpty(_inputName.text)) return;
            // 防呆：如果没选角色直接返回
            if (_selectedCharId == -1) return;
            // 发布确认事件，携带数据
            EventBus.Publish(new CharacterConfirmedEvent
            {
                CharacterName = _selectedCharName,
                CharacterId = _selectedCharId,
                IsHost = _isHost
            });

            _btnConfirm.interactable = false; // 防连点
        }

        private void OnClickBack()
        {
            Logger.Info("UI", "点击了返回多人模式");
            EventBus.Publish(new BackToMultiplayerMenuEvent());
        }
    }
}
