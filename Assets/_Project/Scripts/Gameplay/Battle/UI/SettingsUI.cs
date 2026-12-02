using KeepAlive.Framework;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.States;
using UnityEngine;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>设置面板：先只做"退出主菜单"，后续加音量等控制。</summary>
    public class SettingsUI : UIBase
    {
        [Header("按钮")]
        [SerializeField] private Button _exitToMenuButton;
        [SerializeField] private Button _closeButton;

        private SettingsPresenter _presenter;

        public override void OnInit() { }
        public override void OnShow() => gameObject.SetActive(true);
        public override void OnHide() => gameObject.SetActive(false);
        public override void OnDestroyUI() { }

        /// <summary>注入 Presenter（打开时由 SettingsPresenter 调用）。上游：SettingsPresenter.Open；下游：按钮</summary>
        public void BindPresenter(SettingsPresenter presenter)
        {
            _presenter = presenter;

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveAllListeners();
                _closeButton.onClick.AddListener(() => _presenter?.Toggle());
            }

            if (_exitToMenuButton != null)
            {
                _exitToMenuButton.onClick.RemoveAllListeners();
                _exitToMenuButton.onClick.AddListener(OnExitToMenu);
            }
        }

        /// <summary>退出到主菜单：走状态机切换，触发 BattleState.OnExit 存档。上游：_exitToMenuButton；下游：GameFlowManager</summary>
        private void OnExitToMenu()
        {
            // 先关闭设置（不恢复输入，切状态后场景卸载）
            _presenter?.ForceClose();
            _ = GameFlowManager.Instance.ChangeStateAsync(new MainMenuState());
        }
    }
}