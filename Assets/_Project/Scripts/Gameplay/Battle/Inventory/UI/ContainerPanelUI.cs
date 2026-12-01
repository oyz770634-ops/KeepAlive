using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities.Player;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace KeepAlive.Gameplay.Battle.UI
{
    /// <summary>中间容器小面板：标题 + 网格 + 物品块 + 面板内拖拽</summary>
    public class ContainerPanelUI : MonoBehaviour, IDropHandler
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
        private ContainerPanelUI _lastTargetPanel;   // 拖动中最后悬停的其它面板

        public GridContainer Grid => _grid;


        /// <summary>拖动中的旋转状态（源面板暴露给目标面板）。上游：OnBeginDragItem/Update；下游：OnDrop</summary>
        public bool IsDraggingRotated => _dragRotated;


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


        
        /// <summary>生成格子背景并设置面板高度。上游：Setup；下游：GridLayoutGroup/Instantiate</summary>
        private void BuildBackground()
        {
            foreach (Transform child in _bgLayer)
                Destroy(child.gameObject);
            foreach (var b in _blocks)
                if (b != null) Destroy(b.gameObject);
            _blocks.Clear();

            if (_grid == null) return;

            const float TitleHeight = 30f;
            const float Padding = 8f;

            float step = _cellSize + _cellGap;
            float gridW = _grid.Width * step - _cellGap;
            float gridH = _grid.Height * step - _cellGap;

            // ① 只设高度（宽度/锚点/pivot 交给布局组和 prefab）
            var rootRt = (RectTransform)transform;
            rootRt.sizeDelta = new Vector2(rootRt.sizeDelta.x, TitleHeight + gridH + Padding * 2f);

            // ② 网格与物品层：标题下方
            var gridPos = new Vector2(Padding, -(TitleHeight + Padding));
            _gridRoot.anchorMin = _gridRoot.anchorMax = new Vector2(0f, 1f);
            _gridRoot.pivot = new Vector2(0f, 1f);
            _gridRoot.anchoredPosition = gridPos;
            _gridRoot.sizeDelta = new Vector2(gridW, gridH);

            _itemsLayer.anchorMin = _itemsLayer.anchorMax = new Vector2(0f, 1f);
            _itemsLayer.pivot = new Vector2(0f, 1f);
            _itemsLayer.anchoredPosition = Vector2.zero;
            _itemsLayer.sizeDelta = new Vector2(gridW, gridH);

            // ③ 格子背景层
            var bgRt = (RectTransform)_bgLayer;
            bgRt.anchorMin = bgRt.anchorMax = new Vector2(0f, 1f);
            bgRt.pivot = new Vector2(0f, 1f);
            bgRt.anchoredPosition = Vector2.zero;
            bgRt.sizeDelta = new Vector2(gridW, gridH);

            // ④ GridLayoutGroup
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
            if (_previewRect == null) return;

            // 先找鼠标下的目标面板（跨面板预览）
            var target = FindPanelUnder(screenPos);
            if (target != _lastTargetPanel)
            {
                _lastTargetPanel?.HidePreview();   // 上一个目标隐藏
                _lastTargetPanel = target;
            }
            if (target != null && target != this)
            {
                HidePreview();
                target.ShowExternalPreview(_dragItem, _dragRotated, screenPos);
                return;
            }
            if (!TryGetCell(_dragItem, screenPos, out int x, out int y))
            {
                HidePreview();
                return;
            }

            bool can = _grid.CanPlace(_dragItem, x, y, _dragRotated, _dragItem);
            _previewRect.gameObject.SetActive(true);   // ← 新增：回到范围内重新显示
            _previewRect.color = can ? _validColor : _invalidColor;
            PositionPreview(x, y);
        }

        public void OnEndDragItem(ItemInstance item, Vector2 screenPos)
        {
            HidePreview();
            _lastTargetPanel?.HidePreview();   // ← 清理目标面板残留
            _lastTargetPanel = null;
            if (_previewRect != null) _previewRect.gameObject.SetActive(false);

            if (_dragItem != null && TryGetCell(item, screenPos, out int x, out int y))
            {
                _grid.TryMove(item, x, y, _dragRotated);
            }
          
            _dragItem = null;
            Refresh();
        }


        /// <summary>接收其它面板拖来的物品（跨容器移动）。上游：EventSystem；下游：PlayerInventory.TryMoveToContainer</summary>
        public void OnDrop(PointerEventData eventData)
        {

            HidePreview();   // ← 先清理本面板的预览（无论成败）
            var cell = eventData.pointerDrag != null
                ? eventData.pointerDrag.GetComponent<ItemCellUI>()
                : null;
            if (cell == null || cell.Item == null) return;
            if (_grid == null || _inventory == null) return;

            var item = cell.Item;
            var sourcePanel = cell.OwnerPanel;
            bool rotated = sourcePanel != null ? sourcePanel.IsDraggingRotated : item.Rotated;

            if (!TryGetCell(item, eventData.position, out int x, out int y)) return;
            if (!_grid.CanPlace(item, x, y, rotated, item)) return;

            _inventory.TryMoveToContainer(item, _grid, x, y, rotated);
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

        /// <summary>按指定旋转状态计算格子坐标。上游：OnDragItem/ShowExternalPreview；下游：无</summary>
        private bool TryGetCellWithRotation(ItemInstance item, bool rotated, Vector2 screenPos, out int x, out int y)
        {
            x = 0;
            y = 0;
            if (_gridRoot == null || item == null || _grid == null) return false;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(_gridRoot, screenPos, null, out var local);

            float step = _cellSize + _cellGap;
            x = Mathf.FloorToInt(local.x / step);
            y = Mathf.FloorToInt(-local.y / step);

            int w = rotated ? item.Config.Height : item.Config.Width;
            int h = rotated ? item.Config.Width : item.Config.Height;

            return x >= 0 && y >= 0 && x + w <= _grid.Width && y + h <= _grid.Height;
        }

        /// <summary>本面板拖动时的格子计算（用当前拖动旋转）。上游：OnDragItem/OnEndDragItem；下游：TryGetCellWithRotation</summary>
        private bool TryGetCell(ItemInstance item, Vector2 screenPos, out int x, out int y)
        {
            return TryGetCellWithRotation(item, _dragRotated, screenPos, out x, out y);
        }

        /// <summary>预览方块定位（支持外部旋转）。上游：OnDragItem/ShowExternalPreview；下游：无</summary>
        private void PositionPreview(int x, int y, ItemInstance item, bool rotated)
        {
            if (_previewRect == null || item == null) return;

            int w = rotated ? item.Config.Height : item.Config.Width;
            int h = rotated ? item.Config.Width : item.Config.Height;

            float step = _cellSize + _cellGap;
            var rt = _previewRect.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0f, 1f);
            rt.anchoredPosition = new Vector2(x * step, -y * step);
            rt.sizeDelta = new Vector2(
                w * _cellSize + (w - 1) * _cellGap,
                h * _cellSize + (h - 1) * _cellGap);
        }

        /// <summary>本面板拖动时的预览定位（用当前拖动旋转）。上游：OnDragItem；下游：PositionPreview</summary>
        private void PositionPreview(int x, int y)
        {
            PositionPreview(x, y, _dragItem, _dragRotated);
        }
        /// <summary>拖动中查找鼠标下的面板。上游：OnDragItem；下游：EventSystem.RaycastAll</summary>
        private ContainerPanelUI FindPanelUnder(Vector2 screenPos)
        {
            if (EventSystem.current == null) return null;

            var pointer = new PointerEventData(EventSystem.current) { position = screenPos };
            var results = new List<RaycastResult>();
            EventSystem.current.RaycastAll(pointer, results);

            for (int i = 0; i < results.Count; i++)
            {
                var panel = results[i].gameObject.GetComponentInParent<ContainerPanelUI>();
                if (panel != null) return panel;
            }
            return null;
        }

        /// <summary>其它面板拖入本面板时的预览。上游：源面板 OnDragItem；下游：Preview</summary>
        public void ShowExternalPreview(ItemInstance item, bool rotated, Vector2 screenPos)
        {
            if (_previewRect == null || _grid == null || item == null)
            {
                HidePreview();
                return;
            }

            if (!TryGetCellWithRotation(item, rotated, screenPos, out int x, out int y))
            {
                HidePreview();
                return;
            }

            bool can = _grid.CanPlace(item, x, y, rotated, item);
            _previewRect.transform.SetParent(_itemsLayer, false);
            _previewRect.raycastTarget = false;
            _previewRect.gameObject.SetActive(true);
            _previewRect.color = can ? _validColor : _invalidColor;
            PositionPreview(x, y, item, rotated);
        }

        public void HidePreview()
        {
            if (_previewRect != null) _previewRect.gameObject.SetActive(false);
        }

        /// <summary>取消本面板正在进行的拖拽（关闭面板时调用）。上游：BackpackUI.OnHide；下游：HidePreview</summary>
        public void CancelDrag()
        {
            _dragItem = null;
            _dragRotated = false;
            HidePreview();
            if (_lastTargetPanel != null)
            {
                _lastTargetPanel.HidePreview();
                _lastTargetPanel = null;
            }
        }
    }
}