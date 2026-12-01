using System.Collections.Generic;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Entities.Player;
using UnityEngine;
using UnityEngine.EventSystems;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>
    /// 右侧面板：附近拾取列表 + 丢弃区。
    /// 点击列表项 = 拾取；把容器物品拖到本面板 = 丢弃。
    /// </summary>
    public class LootPanelUI : MonoBehaviour, IDropHandler
    {
        [SerializeField] private Transform _listRoot;       // 列表容器
        [SerializeField] private LootEntryUI _entryPrefab;

        private BackpackUI _owner;
        private PlayerInteraction _interaction;
        private readonly List<LootEntryUI> _entries = new();

        /// <summary>绑定依赖（打开背包时由 BackpackUI 调用）</summary>
        public void Setup(BackpackUI owner, PlayerInteraction interaction)
        {
            _owner = owner;
            _interaction = interaction;

            if (_interaction != null)
                _interaction.OnNearbyPickupsChanged += Refresh;

            Refresh();
        }

        /// <summary>重建附近物品列表</summary>
        public void Refresh()
        {
            foreach (var e in _entries)
                if (e != null) Destroy(e.gameObject);
            _entries.Clear();

            if (_interaction == null || _listRoot == null || _entryPrefab == null) return;

            foreach (var pickup in _interaction.NearbyPickups)
            {
                var entry = Instantiate(_entryPrefab, _listRoot);
                entry.Setup(pickup, this);
                _entries.Add(entry);
            }
        }

        /// <summary>点击附近物品 → 拾取</summary>
        public void OnEntryClicked(IPickupable pickup)
        {
            if (pickup == null || _owner?.Inventory == null) return;
            pickup.PickUp(_owner.Inventory);
            // 拾取后 NearbyPickups 变化会触发 Refresh
        }

        /// <summary>拖拽到本面板 → 丢弃。上游：EventSystem 的 OnDrop；下游：PlayerItemUser.Drop</summary>
        public void OnDrop(PointerEventData eventData)
        {
            // 从拖拽源取物品（不再依赖 DraggingItem，避免 OnEndDrag 先清空的时序问题）
            var cell = eventData.pointerDrag != null
                ? eventData.pointerDrag.GetComponent<ItemCellUI>()
                : null;
            if (cell == null || cell.Item == null) return;
            if (_owner == null || _owner.ItemUser == null) return;

            _owner.ItemUser.Drop(cell.Item);
        }

        private void OnDestroy()
        {
            if (_interaction != null)
                _interaction.OnNearbyPickupsChanged -= Refresh;
        }
    }
}