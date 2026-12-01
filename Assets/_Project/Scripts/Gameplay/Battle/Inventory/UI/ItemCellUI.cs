using KeepAlive.Gameplay.Battle.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.UI
{
    public class ItemCellUI : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private Image _icon;
        [SerializeField] private TextMeshProUGUI _countText;
        [SerializeField] private Button _button;
        [SerializeField] private CanvasGroup _canvasGroup;   // 拖拽期间关闭射线阻挡
        private ItemInstance _item;       
        private ContainerPanelUI _owner; 

        private Vector2 _dragOffset;
        private bool _dragging;


        /// <summary>当前物品实例。上游：Setup；下游：Drop 目标（LootPanel/跨容器）</summary>
        public ItemInstance Item => _item;
        /// <summary>所在容器面板（源）。上游：Setup；下游：跨容器 Drop</summary>
        public ContainerPanelUI OwnerPanel => _owner;


        public void Setup(ItemInstance item, ContainerPanelUI owner, float cellSize, float cellGap)
        {
            _item = item;
            _owner = owner;

            int w = item.Rotated ? item.Config.Height : item.Config.Width;
            int h = item.Rotated ? item.Config.Width : item.Config.Height;

            float step = cellSize + cellGap;
            float width = w * cellSize + (w - 1) * cellGap;
            float height = h * cellSize + (h - 1) * cellGap;

            var rt = (RectTransform)transform;
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(item.GridX * step, -item.GridY * step);
            rt.sizeDelta = new Vector2(width, height);

            if (_icon != null)
            {
                _icon.sprite = item.Config.ItemSprite;
                _icon.enabled = true;
                 //_icon.rectTransform.localRotation =
                 //   item.Rotated ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity;
                _icon.color = item.Config.ItemSprite != null
                    ? Color.white
                    : new Color(0.6f, 0.6f, 0.6f, 0.5f);
            }

            if (_countText != null)
                _countText.text = item.Config.MaxStack > 1 ? item.StackCount.ToString() : string.Empty;

            if (_button != null)
            {
                _button.onClick.RemoveAllListeners();
                //_button.onClick.AddListener(() => _owner.OnItemClicked(_item));
            }
        }

        // ── 拖拽 ──
        public void OnBeginDrag(PointerEventData e)
        {
            if (_item == null) return;

            _dragOffset = (Vector2)transform.position - e.position;
            _dragging = true;

            // 1. 移到独立顶层：不被 ScrollView Mask 裁剪、不被其他面板遮挡
            var dragLayer = _owner.GetDragLayer();
            if (dragLayer != null)
                transform.SetParent(dragLayer, true);   // worldPositionStays=true 保持屏幕位置

            // 2. 关闭射线阻挡：让 LootPanelUI 等 Drop 目标能收到事件
            if (_canvasGroup != null) _canvasGroup.blocksRaycasts = false;

            _owner.OnBeginDragItem(_item);
        }
        public void OnDrag(PointerEventData e)
        {
            if (!_dragging) return;

            transform.position = e.position + _dragOffset;               // 块跟随鼠标
            _owner.OnDragItem(e.position + _dragOffset);                 // 以块左上角算格子
        }

        public void OnEndDrag(PointerEventData e)
        {
            if (!_dragging) return;
            _dragging = false;

            if (_canvasGroup != null) _canvasGroup.blocksRaycasts = true;

            _owner.OnEndDragItem(_item, e.position + _dragOffset);
        }

        /// <summary>右键使用/装备。上游：EventSystem；下游：ContainerPanelUI.OnItemClicked</summary>
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Right) return;
            if (_item == null) return;
            _owner?.OnItemClicked(_item);
        }

        /// <summary>悬停显示物品提示。上游：PointerEnter；下游：ItemTooltipUI.ShowFor</summary>
        public void OnPointerEnter(PointerEventData e)
        {
            if (_item != null)
                ItemTooltipUI.ShowFor(_item.Config, e.position);
        }

        public void OnPointerExit(PointerEventData e)
        {
            ItemTooltipUI.HideTooltip();

        }
    }
}