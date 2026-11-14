using KeepAlive.Gameplay.Battle.Data;
using KeepAlive.Gameplay.Battle.Data.Item;

namespace KeepAlive.Gameplay.Battle.Core
{
    /// <summary>
    /// 物品实例：代表背包里的一个“具体的”物品（包含它的动态状态）
    /// </summary>
    public class ItemInstance
    {
        public BaseItemConfigSO Config { get; private set; }
        public int StackCount { get; private set; } // 堆叠数量（比如 30发子弹）

        // 如果是武器，它有独立的运行时数据（保留弹匣内的子弹）
        public WeaponRuntimeData WeaponData { get; private set; }

        public ItemInstance(BaseItemConfigSO config, int stackCount = 1)
        {
            Config = config;
            StackCount = stackCount;

            if (config is WeaponItemConfigSO weaponConfig)
            {
                WeaponData = new WeaponRuntimeData(weaponConfig);
            }
        }

        public void AddStack(int amount) { StackCount += amount; }
        public void RemoveStack(int amount) { StackCount -= amount; }
    }
}