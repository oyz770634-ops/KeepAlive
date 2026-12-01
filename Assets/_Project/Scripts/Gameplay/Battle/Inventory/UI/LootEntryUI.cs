using KeepAlive.Gameplay.Battle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>附近物品列表项</summary>
    public class LootEntryUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private TextMeshProUGUI _amountText;
        [SerializeField] private Button _button;

        private IPickupable _pickup;
        private LootPanelUI _owner;

        public void Setup(IPickupable pickup, LootPanelUI owner)
        {
            _pickup = pickup;
            _owner = owner;

            if (_icon != null)
            {
                _icon.sprite = pickup.ItemIcon;
                _icon.enabled = pickup.ItemIcon != null;
            }
            if (_nameText != null) _nameText.text = pickup.ItemName;
            if (_amountText != null) _amountText.text = $"x{pickup.Amount}";

            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                _button.onClick.AddListener(() => _owner.OnEntryClicked(_pickup));
            }
        }

        public void OnPointerEnter(PointerEventData e)
        {
            if (_pickup != null && _pickup.Config != null)
                ItemTooltipUI.ShowFor(_pickup.Config, e.position);
        }

        public void OnPointerExit(PointerEventData e)
        {
            ItemTooltipUI.HideTooltip();
        }
    }
}