using KeepAlive.Core;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Entities.Player;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Controllers;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Crafting
{
    /// <summary>
    /// 制作面板生命周期管理：谁打开谁关闭。
    /// 与背包一致：打开时暂停玩家输入，死亡时自动关闭。
    /// </summary>
    public class CraftingPresenter : MonoBehaviour
    {
        private const string CraftingUIKey = "UI_CraftingPanel";

        private PlayerInputHandler _inputHandler;
        private PlayerStatus _status;
        private bool _isOpen;

        private void Awake()
        {
            _inputHandler = GetComponent<PlayerInputHandler>();
            _status = GetComponent<PlayerStatus>();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PlayerDiedEvent>(OnPlayerDied);
        }

        /// <summary>开关制作面板（HUD 按钮入口）。上游：HudActionBar；下游：Open/Close</summary>
        public void Toggle()
        {
            if (_isOpen)
            {
                Close(restoreInput: true);
                return;
            }

            if (IsDead()) return;   // 死亡不允许打开
            Open();
        }

        private void OnPlayerDied(PlayerDiedEvent evt)
        {
            Close(restoreInput: false);   // 死亡收起，不恢复输入（玩家已死）
        }

        private async void Open()
        {
            // 互斥：关闭背包（不恢复输入，本面板接管）
            FindFirstObjectByType<PlayerBackpackPresenter>()?.ForceClose();
            var ui = await UIManager.Instance.OpenUIAsync<CraftingUI>(CraftingUIKey, UILayer.Popup);
            if (ui == null) return;

            if (IsDead())
            {
                UIManager.Instance.CloseUI(CraftingUIKey);
                return;
            }

            if (ui is CraftingUI craftingUI)
                craftingUI.BindPresenter(this);   // 关闭按钮走同一个 Toggle

            _inputHandler?.SetBlocked(true);
            _isOpen = true;
        }

        private void Close(bool restoreInput)
        {
            if (!_isOpen) return;

            UIManager.Instance.CloseUI(CraftingUIKey);
            _isOpen = false;

            if (restoreInput) _inputHandler?.SetBlocked(false);
        }

        /// <summary>强制关闭（供其它面板互斥调用，不恢复输入）。上游：PlayerBackpackPresenter.Open；下游：Close</summary>
        public void ForceClose()
        {
            Close(restoreInput: false);
        }

        private bool IsDead()
        {
            return _status != null && _status.Data != null && _status.Data.IsDead;
        }
    }
}