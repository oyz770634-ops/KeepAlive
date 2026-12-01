using KeepAlive.Core;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Crafting;
using KeepAlive.Gameplay.Battle.Event;
using KeepAlive.Gameplay.Battle.UI;
using KeepAlive.Gameplay.Controllers;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 背包 UI 的生命周期管理：谁打开谁关闭。
    /// 只依赖 InputManager（读 Tab）与 PlayerInputHandler（请求闸门）。
    /// </summary>
    public class PlayerBackpackPresenter : MonoBehaviour
    {
        private const string BackpackUIKey = "UI_BackpackPanel";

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

        private void Update()
        {
            if (InputManager.Instance == null) return;
            if (!InputManager.Instance.BackpackPressed) return;

            Toggle();
        }
        /// <summary>开关背包：Tab 与 HUD 按钮共用入口</summary>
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
            // 死亡时收起背包，但不恢复输入（玩家已死）
            Close(restoreInput: false);
        }

        private async void Open()
        {
            // 互斥：关闭制作面板（不恢复输入，本面板接管）
            FindFirstObjectByType<CraftingPresenter>()?.ForceClose();

            var ui = await UIManager.Instance.OpenUIAsync<BackpackUI>(BackpackUIKey, UILayer.Popup);
            if (ui == null) return;

            // 加载期间玩家可能已死亡
            if (IsDead())
            {
                UIManager.Instance.CloseUI(BackpackUIKey);
                return;
            }
            if (ui is BackpackUI backpackUI)
                backpackUI.BindPresenter(this);   // 注入：关闭按钮走同一个 Toggle
            _inputHandler?.SetBlocked(true);
            _isOpen = true;
        }

        private void Close(bool restoreInput)
        {
            if (!_isOpen) return;

            UIManager.Instance.CloseUI(BackpackUIKey);
            _isOpen = false;

            if (restoreInput) _inputHandler?.SetBlocked(false);
        }

        /// <summary>强制关闭（供其它面板互斥调用，不恢复输入）。上游：CraftingPresenter.Open；下游：Close</summary>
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