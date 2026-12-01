using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Entities.Player;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>
    /// 左固定装备面板：槽由你按 Minidayz 风格搭好（大小不一），
    /// 本脚本只负责绑定槽引用、刷新内容、点击卸下。
    /// </summary>
    public class EquipmentPanelUI : MonoBehaviour
    {
        [SerializeField] private EquipmentSlotUI[] _slots;   // 按槽类型顺序拖入 7 个

        private PlayerInventory _inventory;

        /// <summary>绑定背包数据与槽引用（打开背包时调用）</summary>
        public void Bind(PlayerInventory inventory)
        {
            _inventory = inventory;

            foreach (var slot in _slots)
            {
                if (slot != null) slot.Bind(this);
            }

            Refresh();
        }

        /// <summary>拖放装备到槽（内部校验类型 + 回滚）。上游：EquipmentSlotUI.OnDrop；下游：PlayerInventory.EquipToSlot</summary>
        public void TryEquip(EquipmentSlotType type, ItemInstance item)
        {
            if (_inventory == null || item == null) return;
            _inventory.EquipToSlot(type, item);   // 内部 CanEquipTo 校验
            Refresh();
        }

        /// <summary>刷新所有槽的内容</summary>
        public void Refresh()
        {
            if (_inventory == null) return;

            foreach (var slot in _slots)
            {
                if (slot == null) continue;
                slot.Refresh(_inventory.GetSlotItem(slot.SlotType));
            }
        }

        /// <summary>点击槽：卸下回背包（数据变化由 OnSlotChanged 驱动外层刷新）</summary>
        public void OnSlotClicked(EquipmentSlotType type)
        {
            if (_inventory == null) return;
            if (_inventory.GetSlotItem(type) == null) return;

            _inventory.UnequipFromSlot(type);
        }
    }
}