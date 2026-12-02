using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Crafting;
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

        [Header("制作按钮")]
        [SerializeField] private Button _craftButton;

        [Header("设置按钮")]
        [SerializeField] private Button _settingsButton;

        [Header("占位按钮（功能未实现，保持禁用）")]
        [SerializeField] private Button _mapButton;       
        

        private PlayerBackpackPresenter _presenter;
        private CraftingPresenter _craftingPresenter;   // 新增
        private SettingsPresenter _settingsPresenter;   // 新增


        private void Awake()
        {
            // 性能：只查一次，缓存引用
            _presenter = FindFirstObjectByType<PlayerBackpackPresenter>();
            _craftingPresenter = FindFirstObjectByType<CraftingPresenter>();
            _settingsPresenter = FindFirstObjectByType<SettingsPresenter>();

            if (_backpackButton != null)
                _backpackButton.onClick.AddListener(OnBackpackClicked);

            if (_craftButton != null)
                _craftButton.onClick.AddListener(OnCraftingClicked);

            if (_settingsButton != null)
                _settingsButton.onClick.AddListener(OnSettingsClicked);

            DisablePlaceholder(_mapButton);
          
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

        private void OnSettingsClicked()
        {
            if (_settingsPresenter == null) return;
            _settingsPresenter.Toggle();
        }

        private void OnCraftingClicked()
        {
            if (_craftingPresenter == null) return;
            _craftingPresenter.Toggle();
        }
    }


}