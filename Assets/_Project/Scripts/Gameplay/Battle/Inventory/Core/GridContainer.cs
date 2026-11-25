using System.Collections.Generic;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Core
{
    /// <summary>
    /// 格子容器：背包的二维网格。
    /// 每个格子存 null 或某个 ItemInstance；一个多格物品会让所有覆盖的格子都指向它自己。
    /// </summary>
    public class GridContainer
    {
        /// <summary>容器列数（宽，单位：格）。来源：构造参数</summary>
        public int Width { get; }
        /// <summary>容器行数（高，单位：格）。来源：构造参数</summary>
        public int Height { get; }
        /// <summary>格子矩阵：[x,y] 存占用该格的物品实例，null 表示空格</summary>
        private readonly ItemInstance[,] _cells;
        /// <summary>
        /// 创建指定尺寸的容器。
        /// 上游：PlayerInventory（手部容器）/ ItemInstance（容器物品的内部格子）
        /// 下游：无
        /// </summary>
        public GridContainer(int width, int height)
        {
            Width = width;
            Height = height;
            _cells = new ItemInstance[width, height];
        }





        /// <summary>物品在当前朝向下的实际宽高（旋转则宽高互换）。上游：本类各方法；下游：ItemInstance.Config</summary>
        private (int w, int h) GetSize(ItemInstance item, bool rotated)
        {
            if (item?.Config == null) return (0, 0);

            int w = Mathf.Max(1, item.Config.Width);
            int h = Mathf.Max(1, item.Config.Height);
            return rotated ? (h, w) : (w, h);
        }

        /// <summary>能否把物品以某朝向放到 (x,y)。上游：TryPlace / FindFreeSpot / TryRotate / TryMove；下游：GetSize</summary>
        public bool CanPlace(ItemInstance item, int x, int y, bool rotated, ItemInstance ignore = null)
        {
            if (item == null || item.Config == null) return false;
            var (w, h) = GetSize(item, rotated);

            // 越界
            if (x < 0 || y < 0 || x + w > Width || y + h > Height) return false;

            // 重叠
            for (int i = x; i < x + w; i++)
                for (int j = y; j < y + h; j++)
                {
                    var cell = _cells[i, j];
                    if (cell != null && cell != ignore) return false;   // ← ignore 跳过自身
                }

            return true;
        }

        /// <summary>尝试放置，成功则占格并回写物品坐标。上游：PlayerInventory.TryPlaceInAny；下游：CanPlace / ItemInstance.SetPlacement</summary>
        public bool TryPlace(ItemInstance item, int x, int y, bool rotated)
        {
            if (!CanPlace(item, x, y, rotated)) return false;

            var (w, h) = GetSize(item, rotated);
            for (int i = x; i < x + w; i++)
                for (int j = y; j < y + h; j++)
                    _cells[i, j] = item;

            item.SetPlacement(x, y, rotated);
            item.SetParentContainer(this);
            return true;
        }

        /// <summary>移除物品并清空它占用的所有格子。上游：PlayerInventory（增删/消耗/装备）；下游：ItemInstance.ClearPlacement / ClearParentContainer</summary>
        public bool Remove(ItemInstance item)
        {
            if (item == null || item.GridX < 0 || item.GridY < 0) return false;

            for (int i = 0; i < Width; i++)
                for (int j = 0; j < Height; j++)
                    if (_cells[i, j] == item) _cells[i, j] = null;

            item.ClearPlacement();
            item.ClearParentContainer();
            return true;
        }

        /// <summary>从左到右、从上到下找第一个能放下的空位。上游：PlayerInventory.TryPlaceInAny；下游：CanPlace</summary>
        public bool FindFreeSpot(ItemInstance item, out int x, out int y, bool rotated = false)
        {
            x = -1;
            y = -1;
            if (item == null) return false;

            for (int j = 0; j < Height; j++)
                for (int i = 0; i < Width; i++)
                    if (CanPlace(item, i, j, rotated))
                    {
                        x = i;
                        y = j;
                        return true;
                    }

            return false;
        }

        /// <summary>原地旋转；转完放不下则回退到原朝向。上游：ContainerPanelUI（拖拽中按 R）；下游：Remove / CanPlace / TryPlace</summary>
        public bool TryRotate(ItemInstance item)
        {
            if (item == null || item.Config == null) return false;
            if (!item.Config.CanRotate) return false;
            if (item.GridX < 0 || item.GridY < 0) return false;

            int x = item.GridX;
            int y = item.GridY;
            bool target = !item.Rotated;

            Remove(item);
            if (CanPlace(item, x, y, target))
            {
                TryPlace(item, x, y, target);
                return true;
            }

            // 放不下 → 回退
            TryPlace(item, x, y, !target);
            return false;
        }

        /// <summary>移动到新位置；放不下则回退原位。上游：ContainerPanelUI（拖拽松手）；下游：Remove / CanPlace / TryPlace</summary>
        public bool TryMove(ItemInstance item, int x, int y, bool rotated)
        {
            if (item == null || item.GridX < 0 || item.GridY < 0) return false;

            int oldX = item.GridX;
            int oldY = item.GridY;
            bool oldRot = item.Rotated;

            Remove(item);
            if (CanPlace(item, x, y, rotated))
            {
                TryPlace(item, x, y, rotated);
                return true;
            }

            TryPlace(item, oldX, oldY, oldRot);   // 回退原位
            return false;
        }

        /// <summary>获取 (x,y) 格子的物品（可能为 null）。上游：UI / 调试；下游：无</summary>
        public ItemInstance GetItem(int x, int y)
        {
            if (x < 0 || y < 0 || x >= Width || y >= Height) return null;
            return _cells[x, y];
        }

        /// <summary>收集容器内所有物品（多格物品只返回一次）。上游：PlayerInventory / ContainerPanelUI；下游：无</summary>
        public List<ItemInstance> GetAllItems()
        {
            var list = new List<ItemInstance>();
            for (int i = 0; i < Width; i++)
                for (int j = 0; j < Height; j++)
                {
                    var item = _cells[i, j];
                    if (item != null && !list.Contains(item))
                        list.Add(item);
                }
            return list;
        }
    }
}