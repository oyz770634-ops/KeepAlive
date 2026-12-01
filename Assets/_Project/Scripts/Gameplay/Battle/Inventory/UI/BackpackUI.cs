using System.Collections.Generic;
using KeepAlive.Framework.UI;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Entities.Player;
using UnityEngine;
using UnityEngine.UI;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>
    /// 背包主界面协调者：三面板布局，按容器列表增删中间面板。
    /// 不渲染具体格子（左面板自管理，中间由 ContainerPanelUI 渲染）。
    /// </summary>
    public class BackpackUI : UIBase
    {
        [Header("左侧装备面板")]
        [SerializeField] private EquipmentPanelUI _equipmentPanel;

        [Header("中间容器列表")]
        [SerializeField] private Transform _containerRoot;          // ScrollView 的 Content
        [SerializeField] private ContainerPanelUI _containerPanelPrefab;

        [Header("右侧拾取/丢弃面板")]
        [SerializeField] private LootPanelUI _lootPanel;

        [Header("关闭按钮")]
        [SerializeField] private Button _closeButton;

        [Header("拖拽层（面板内最顶层，供拖拽块临时挂载）")]
        [SerializeField] private RectTransform _dragLayer;

        public RectTransform DragLayer => _dragLayer;

        private PlayerInventory _inventory;
        private PlayerItemUser _itemUser;
        private PlayerBackpackPresenter _presenter;
        private readonly List<ContainerPanelUI> _containerPanels = new();

     
        public PlayerInventory Inventory => _inventory;
        public PlayerItemUser ItemUser => _itemUser;

        public override void OnInit()
        {
            var player = FindFirstObjectByType<PlayerStatus>();
            if (player == null)
            {
                Logger.Error("Backpack", "未找到玩家，背包无法初始化");
                return;
            }

           
            _inventory = player.GetComponent<PlayerInventory>();
            _itemUser = player.GetComponent<PlayerItemUser>();
            if (_inventory == null) return;

            _inventory.OnInventoryChanged += RefreshAllContainers;
            _inventory.OnSlotChanged += HandleSlotChanged;

            _equipmentPanel?.Bind(_inventory);
            var interaction = player.GetComponent<PlayerInteraction>();
            _lootPanel?.Setup(this, interaction);
            RebuildContainerPanels();
        }

        public override void OnShow()
        {
            gameObject.SetActive(true);
            _equipmentPanel?.Refresh();   // 每次打开都刷一次左面板
            RebuildContainerPanels();
            _lootPanel?.Refresh();
        }

        public override void OnHide()
        {
            CancelAllDrags();
            gameObject.SetActive(false);
        }

        public override void OnDestroyUI()
        {
            if (_inventory == null) return;
            _inventory.OnInventoryChanged -= RefreshAllContainers;
            _inventory.OnSlotChanged -= HandleSlotChanged;
        }

        /// <summary>绑定背包流程控制器（Presenter 打开时注入），供关闭按钮使用</summary>
        public void BindPresenter(PlayerBackpackPresenter presenter)
        {
            _presenter = presenter;

            if (_closeButton != null)
            {
                _closeButton.onClick.RemoveAllListeners();
                _closeButton.onClick.AddListener(() => _presenter?.Toggle());
            }
        }

        /// <summary>装备槽变化：刷新左面板 + 重建中间容器列表</summary>
        private void HandleSlotChanged(EquipmentSlotType type, ItemInstance item)
        {
            _equipmentPanel?.Refresh();
            RebuildContainerPanels();
        }

        /// <summary>按 GetContainerPanels() 增删中间面板</summary>
        private void RebuildContainerPanels()
        {
            foreach (var panel in _containerPanels)
                if (panel != null) Destroy(panel.gameObject);
            _containerPanels.Clear();

            if (_inventory == null || _containerPanelPrefab == null || _containerRoot == null) return;

            foreach (var info in _inventory.GetContainerPanels())
            {
                var panel = Instantiate(_containerPanelPrefab, _containerRoot);
                panel.Setup(info, this);
                _containerPanels.Add(panel);
            }
        }

        /// <summary>物品增减：刷新所有容器面板</summary>
        private void RefreshAllContainers()
        {
            foreach (var panel in _containerPanels)
                if (panel != null) panel.Refresh();
        }

        /// <summary>关闭面板时取消所有拖拽：销毁悬浮块 + 清各面板状态。上游：OnHide；下游：ContainerPanelUI.CancelDrag</summary>
        private void CancelAllDrags()
        {
            // 1. 销毁 DragLayer 里的拖拽块（物品数据未变，安全）
            if (_dragLayer != null)
            {
                for (int i = _dragLayer.childCount - 1; i >= 0; i--)
                    Destroy(_dragLayer.GetChild(i).gameObject);
            }

            // 2. 清各容器面板的拖拽状态 + 预览
            foreach (var panel in _containerPanels)
                if (panel != null) panel.CancelDrag();

           
        }
    }
}