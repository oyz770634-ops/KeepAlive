using KeepAlive.Gameplay.Battle.Entities.Player;
using UnityEngine;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>
    /// 战斗内右侧按钮栏（背包等快捷入口）。
    /// Presenter 只在 Awake 查找一次并缓存，之后零扫描开销。
    /// </summary>
    public class HudActionBar : MonoBehaviour
    {
        [Header("背包按钮")]
        [SerializeField] private Button _backpackButton;

        [Header("占位按钮（功能未实现，保持禁用）")]
        [SerializeField] private Button _mapButton;
        [SerializeField] private Button _craftButton;
        [SerializeField] private Button _settingsButton;

        private PlayerBackpackPresenter _presenter;

        private void Awake()
        {
            // 性能：只查一次，缓存引用
            _presenter = FindFirstObjectByType<PlayerBackpackPresenter>();

            if (_backpackButton != null)
                _backpackButton.onClick.AddListener(OnBackpackClicked);

            DisablePlaceholder(_mapButton);
            DisablePlaceholder(_craftButton);
            DisablePlaceholder(_settingsButton);
        }

        private void OnBackpackClicked()
        {
            if (_presenter == null) return;
            _presenter.Toggle();
        }

        private void DisablePlaceholder(Button button)
        {
            if (button != null) button.interactable = false;
        }
    }
}