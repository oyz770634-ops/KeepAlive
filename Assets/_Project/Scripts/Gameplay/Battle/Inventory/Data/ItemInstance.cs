using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;

namespace KeepAlive.Gameplay.Battle.Core
{
    /// <summary>
    /// 物品实例：代表背包里的一个“具体的”物品（包含它的动态状态）
    /// </summary>
    public class ItemInstance
    {
        /// <summary>物品静态配置（只读）。来源：构造参数；读取：格子尺寸/堆叠上限/使用效果等</summary>
        public BaseItemConfigSO Config { get; private set; }
        /// <summary>堆叠数量。修改：AddStack / RemoveStack；读取：UI 显示 / 拾取判定</summary>
        public int StackCount { get; private set; } // 堆叠数量（比如 30发子弹）

        /// <summary>
        /// 如果是武器，它有独立的运行时数据（保留弹匣内的子弹）
        /// </summary>
        public WeaponRuntimeData WeaponData { get; private set; }

        /// <summary>容器物品（背包/弹挂）自带的格子；普通物品为 null</summary>
        public GridContainer Container { get; private set; }

        /// <summary>物品当前所在的容器；不在任何容器为 null</summary>
        public GridContainer ParentContainer { get; private set; }
        /// <summary>记录所属容器。上游：GridContainer.TryPlace；下游：无</summary>
        internal void SetParentContainer(GridContainer container) => ParentContainer = container;
        /// <summary>清除所属容器。上游：GridContainer.Remove；下游：无</summary>
        internal void ClearParentContainer() => ParentContainer = null;

        // ── 格子占位（由 GridContainer 维护，外部只读）──
        /// <summary>左上角锚点的列坐标。-1 表示不在任何容器中</summary>
        public int GridX { get; private set; } = -1;   // -1 表示不在任何容器中
        /// <summary>左上角锚点的行坐标。-1 表示不在任何容器中</summary>
        public int GridY { get; private set; } = -1;

        /// <summary>是否旋转了 90°（旋转后宽高互换）</summary>
        public bool Rotated { get; private set; }


        /// <summary>写入格子位置与朝向。上游：GridContainer.TryPlace；下游：无</summary>
        internal void SetPlacement(int x, int y, bool rotated)
        {
            GridX = x;
            GridY = y;
            Rotated = rotated;
        }

        /// <summary>清空格子位置与朝向。上游：GridContainer.Remove；下游：无</summary>
        internal void ClearPlacement()
        {
            GridX = -1;
            GridY = -1;
            Rotated = false;
        }
        /// <summary>
        /// 由配置创建实例，并按类型创建附属数据（武器运行时 / 容器物品的内部格子）。
        /// 上游：PlayerInventory.AddItem / 任何 new ItemInstance 的地方
        /// 下游：WeaponRuntimeData / GridContainer 构造
        /// </summary>
        public ItemInstance(BaseItemConfigSO config, int stackCount = 1)
        {
            Config = config;
            StackCount = stackCount;

            if (config is WeaponItemConfigSO weaponConfig)
            {
                WeaponData = new WeaponRuntimeData(weaponConfig);
            }

            // 容器物品：创建内部格子
            if (config is EquipmentConfigSO equip
                && equip.ContainerWidth > 0 && equip.ContainerHeight > 0)
            {
                Container = new GridContainer(equip.ContainerWidth, equip.ContainerHeight);
            }
        }

        /// <summary>
        /// 增加指定数量的物品
        /// </summary>
        /// <param name="amount"></param>
        public void AddStack(int amount) { StackCount += amount; }
        /// <summary>
        /// 移除指定数量的物品
        /// </summary>
        /// <param name="amount"></param>
        public void RemoveStack(int amount) { StackCount -= amount; }
    }
}