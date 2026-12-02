using KeepAlive.Core;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Controllers;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>设置面板生命周期：谁打开谁关闭（打开时暂停玩家输入，死亡自动关闭）。</summary>
    public class SettingsPresenter : MonoBehaviour
    {
        private const string SettingsUIKey = "UI_SettingsPanel";

        private PlayerInputHandler _inputHandler;
        private bool _isOpen;

        private void Awake()
        {
            _inputHandler = GetComponent<PlayerInputHandler>();
        }

        private void OnEnable() => EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        private void OnDisable() => EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);

        public void Toggle()
        {
            if (_isOpen) { Close(restoreInput: true); return; }
            Open();
        }

        private void OnPlayerDied(PlayerDiedEvent evt) => Close(restoreInput: false);

        private async void Open()
        {
            var ui = await UIManager.Instance.OpenUIAsync<SettingsUI>(SettingsUIKey, UILayer.Popup);
            if (ui == null) return;

            if (ui is SettingsUI settings)
                settings.BindPresenter(this);

            _inputHandler?.SetBlocked(true);
            _isOpen = true;
        }

        private void Close(bool restoreInput)
        {
            if (!_isOpen) return;
            UIManager.Instance.CloseUI(SettingsUIKey);
            _isOpen = false;
            if (restoreInput) _inputHandler?.SetBlocked(false);
        }

        /// <summary>强制关闭（退出主菜单时，不恢复输入）。上游：SettingsUI.OnExitToMenu；下游：Close</summary>
        public void ForceClose() => Close(restoreInput: false);
    }
}