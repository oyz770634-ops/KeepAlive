using KeepAlive.Gameplay.Battle.Core;
using UnityEngine;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>
    /// 装备栏固定槽：槽类型在 Inspector 静态指定，
    /// 脚本只负责刷新内容与注册点击。
    /// </summary>
    public class EquipmentSlotUI : MonoBehaviour
    {
        [SerializeField] private EquipmentSlotType _slotType;   // Inspector 静态指定
        [SerializeField] private Image _icon;
        [SerializeField] private Button _button;

        public EquipmentSlotType SlotType => _slotType;

        /// <summary>绑定所属面板（一次），注册点击</summary>
        public void Bind(EquipmentPanelUI owner)
        {
            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(() => owner.OnSlotClicked(_slotType));
            }
        }

        /// <summary>刷新槽内物品显示</summary>
        public void Refresh(ItemInstance item)
        {
            if (_icon == null) return;

            if (item != null && item.Config != null)
            {
                _icon.sprite = item.Config.ItemSprite;
                _icon.enabled = true;
                _icon.color = item.Config.ItemSprite != null
                    ? Color.white
                    : new Color(0.6f, 0.6f, 0.6f, 0.5f);
            }
            else
            {
                _icon.sprite = null;
                _icon.enabled = false;
            }
        }
    }
}