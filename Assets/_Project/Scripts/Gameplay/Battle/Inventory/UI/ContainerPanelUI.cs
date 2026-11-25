using System.Collections.Generic;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities.Player;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>中间容器小面板：标题 + 网格 + 物品块 + 面板内拖拽</summary>
    public class ContainerPanelUI : MonoBehaviour
    {
        [Header("标题")]
        [SerializeField] private TextMeshProUGUI _title;

        [Header("网格配置")]
        [SerializeField] private RectTransform _gridRoot;
        [SerializeField] private Transform _bgLayer;
        [SerializeField] private RectTransform _itemsLayer;
        [SerializeField] private GameObject _cellPrefab;
        [SerializeField] private ItemCellUI _itemBlockPrefab;
        [SerializeField] private float _cellSize = 60f;
        [SerializeField] private float _cellGap = 4f;

        [Header("拖拽预览")]
        [SerializeField] private Image _previewRect;
        [SerializeField] private Color _validColor = new Color(0, 1, 0, 0.5f);
        [SerializeField] private Color _invalidColor = new Color(1, 0, 0, 0.5f);

        private GridContainer _grid;
        private BackpackUI _owner;
        private PlayerInventory _inventory;
        private PlayerItemUser _itemUser;
        private readonly List<ItemCellUI> _blocks = new();

        private ItemInstance _dragItem;
        private bool _dragRotated;
        private Vector2 _lastDragScreenPos;

        public GridContainer Grid => _grid;

        /// <summary>供 ItemCellUI 获取拖拽顶层</summary>
        public RectTransform GetDragLayer() => _owner?.DragLayer;

        /// <summary>绑定容器（面板列表动态生成时调用）</summary>
        public void Setup(ContainerPanelInfo info, BackpackUI owner)
        {
            _grid = info.Grid;
            _owner = owner;
            _inventory = owner.Inventory;
            _itemUser = owner.ItemUser;

            if (_title != null) _title.text = info.Name;

            BuildBackground();
            Refresh();
        }

        /// <summary>生成背景格子并统一锚点尺寸</summary>
        private void BuildBackground()
        {
            foreach (Transform child in _bgLayer)
                Destroy(child.gameObject);
            foreach (var b in _blocks)
                if (b != null) Destroy(b.gameObject);
            _blocks.Clear();

            if (_grid == null) return;

            float step = _cellSize + _cellGap;
            float gridW = _grid.Width * step - _cellGap;
            float gridH = _grid.Height * step - _cellGap;

            _gridRoot.anchorMin = _gridRoot.anchorMax = new Vector2(0f, 1f);
            _gridRoot.pivot = new Vector2(0f, 1f);
            _gridRoot.sizeDelta = new Vector2(gridW, gridH);

            _itemsLayer.anchorMin = _itemsLayer.anchorMax = new Vector2(0f, 1f);
            _itemsLayer.pivot = new Vector2(0f, 1f);
            _itemsLayer.sizeDelta = new Vector2(gridW, gridH);

            var layout = _bgLayer.GetComponent<GridLayoutGroup>();
            if (layout == null) layout = _bgLayer.gameObject.AddComponent<GridLayoutGroup>();
            layout.cellSize = new Vector2(_cellSize, _cellSize);
            layout.spacing = new Vector2(_cellGap, _cellGap);
            layout.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            layout.constraintCount = _grid.Width;

            for (int i = 0; i < _grid.Width * _grid.Height; i++)
                Instantiate(_cellPrefab, _bgLayer);
        }

        /// <summary>重建物品块</summary>
        public void Refresh()
        {
            if (_grid == null || _itemBlockPrefab == null) return;

            foreach (var b in _blocks)
                if (b != null) Destroy(b.gameObject);
            _blocks.Clear();

            foreach (var item in _grid.GetAllItems())
            {
                var block = Instantiate(_itemBlockPrefab, _itemsLayer);
                block.Setup(item, this, _cellSize, _cellGap);
                _blocks.Add(block);
            }
        }

        /// <summary>点击物品：消耗品使用，武器装备</summary>
        public void OnItemClicked(ItemInstance item)
        {
            if (item == null || _inventory == null) return;

            if (item.Config is ConsumableConfigSO)
            {
                if (_itemUser == null) return;
                if (_itemUser.TryUse(item)) Refresh();
            }
            else if (item.Config is WeaponItemConfigSO)
            {
                _inventory.EquipToSlot(EquipmentSlotType.PrimaryWeapon, item);
            }
        }

        // ── 拖拽（面板内移动）──
        public void OnBeginDragItem(ItemInstance item)
        {
            _dragItem = item;
            _dragRotated = item.Rotated;
            _owner.DraggingItem = item;

            if (_previewRect != null)
            {
                _previewRect.raycastTarget = false;
                _previewRect.transform.SetParent(_itemsLayer, false);
                _previewRect.gameObject.SetActive(true);
            }
        }

        public void OnDragItem(Vector2 screenPos)
        {
            _lastDragScreenPos = screenPos;
            if (_dragItem == null || _previewRect == null) return;

            if (!TryGetCell(_dragItem, screenPos, out int x, out int y))
            {
                _previewRect.gameObject.SetActive(false);   // ← 越界隐藏，不再只变红
                return;
            }

            bool can = _grid.CanPlace(_dragItem, x, y, _dragRotated, _dragItem);
            _previewRect.color = can ? _validColor : _invalidColor;
            PositionPreview(x, y);
        }

        public void OnEndDragItem(ItemInstance item, Vector2 screenPos)
        {
            if (_previewRect != null) _previewRect.gameObject.SetActive(false);

            if (_dragItem != null && TryGetCell(item, screenPos, out int x, out int y))
            {
                _grid.TryMove(item, x, y, _dragRotated);
            }
            _owner.DraggingItem = null;
            _dragItem = null;
            Refresh();
        }

        private void Update()
        {
            if (_dragItem == null) return;

            var kb = Keyboard.current;
            if (kb != null && kb.rKey.wasPressedThisFrame && _dragItem.Config.CanRotate)
            {
                _dragRotated = !_dragRotated;
                OnDragItem(_lastDragScreenPos);
            }
        }

        private bool TryGetCell(ItemInstance item, Vector2 screenPos, out int x, out int y)
        {
            x = 0; y = 0;
            if (_gridRoot == null || item == null || _grid == null) return false;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_gridRoot, screenPos, null, out var local);

            float step = _cellSize + _cellGap;
            x = Mathf.FloorToInt(local.x / step);
            y = Mathf.FloorToInt(-local.y / step);

            int w = _dragRotated ? item.Config.Height : item.Config.Width;
            int h = _dragRotated ? item.Config.Width : item.Config.Height;

            return x >= 0 && y >= 0 && x + w <= _grid.Width && y + h <= _grid.Height;
        }

        private void PositionPreview(int x, int y)
        {
            if (_previewRect == null || _dragItem == null) return;

            int w = _dragRotated ? _dragItem.Config.Height : _dragItem.Config.Width;
            int h = _dragRotated ? _dragItem.Config.Width : _dragItem.Config.Height;

            float step = _cellSize + _cellGap;
            var rt = _previewRect.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x * step, -y * step);
            rt.sizeDelta = new Vector2(
                w * _cellSize + (w - 1) * _cellGap,
                h * _cellSize + (h - 1) * _cellGap);
        }
    }
}