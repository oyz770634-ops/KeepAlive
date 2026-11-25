namespace KeepAlive.Gameplay.Battle.Core
{
    /// <summary>装备槽类型。新槽只能加在末尾，不要修改已有值 </summary>
    public enum EquipmentSlotType
    {
        PrimaryWeapon = 0,   // 主武器
        SecondaryWeapon = 1, // 副武器
        Clothes = 2,         // 衣服（容器可选）
        Pants = 3,           // 裤子（容器可选）
        Backpack = 4,        // 背包（容器可选）
        Helmet = 5,          // 头盔
        Armor = 6,           // 护甲 / 防弹背心（容器可选）
    }

    /// <summary>一个装备槽：类型 + 当前物品</summary>
    public class EquipmentSlot
    {
        /// <summary>该槽的固定类型。来源：构造参数</summary>
        public EquipmentSlotType Type { get; }

        /// <summary>槽内当前物品；null 表示空槽。修改：Set / Clear</summary>
        public ItemInstance Item { get; private set; }

        /// <summary>创建指定类型的空槽。上游：PlayerInventory.CreateSlots；下游：无</summary>
        public EquipmentSlot(EquipmentSlotType type) => Type = type;

        /// <summary>是否空槽。上游：PlayerInventory.EquipToSlot / UnequipFromSlot</summary>
        public bool IsEmpty => Item == null;

        /// <summary>放入物品。上游：PlayerInventory.EquipToSlot；下游：无</summary>
        public void Set(ItemInstance item) => Item = item;

        /// <summary>清空槽位。上游：PlayerInventory.UnequipFromSlot；下游：无</summary>
        public void Clear() => Item = null;
    }

    /// <summary>容器面板信息：来源名 + 容器（由具体物品实例决定）</summary>
    public readonly struct ContainerPanelInfo
    {
        /// <summary>面板标题（Hands / Clothes / Pants / Armor / Backpack）</summary>
        public readonly string Name;

        /// <summary>该面板对应的格子容器</summary>
        public readonly GridContainer Grid;

        /// <summary>创建面板信息。上游：PlayerInventory.GetContainerPanels；下游：BackpackUI 面板生成</summary>
        public ContainerPanelInfo(string name, GridContainer grid)
        {
            Name = name;
            Grid = grid;
        }
    }
}