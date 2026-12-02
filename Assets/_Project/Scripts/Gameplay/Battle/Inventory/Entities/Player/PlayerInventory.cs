using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Crafting;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Data;
using KeepAlive.Gameplay.Save;
using System;
using System.Collections.Generic;
using UnityEngine;
using Logger = KeepAlive.Core.Logger;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 背包：格子容器 + 装备槽，存储的唯一真相。
    /// 分区：存储结构 → 事件 → 初始化 → 容器访问 → 查询 → 进出 → 消耗 → 装备栏
    /// </summary>
    public class PlayerInventory : MonoBehaviour,ISaveable
    {
        // ══════════════════════════════════════════════════
        // ① 存储结构（数据真相：一个手部容器 + 七个装备槽）
        // ══════════════════════════════════════════════════

        [Header("手部容器（格）")]
        /// <summary>手部容器列数（人物自带，固定）</summary>
        [SerializeField] private int _handsWidth = 2;

        /// <summary>手部容器行数（人物自带，固定）</summary>
        [SerializeField] private int _handsHeight = 2;

        /// <summary>手部容器实例（始终存在）。创建：Awake</summary>
        private GridContainer _handsContainer;

        // 槽在字段初始化时创建，避免其他组件 Awake 先于本类 Awake 时访问到 null 槽
        /// <summary>装备槽数组（7 个，下标 = EquipmentSlotType）</summary>
        private readonly EquipmentSlot[] _slots = CreateSlots();

        /// <summary>Items 属性的快照缓存，避免每次访问都分配新 List</summary>
        private readonly List<ItemInstance> _itemSnapshot = new();

        /// <summary>已解锁配方 ID 集合。上游：UnlockRecipe/初始化；下游：CraftingService.GetUnlockedRecipes</summary>
        private readonly HashSet<string> _unlockedRecipes = new HashSet<string>();

        [Header("存档")]
        [SerializeField] private ItemConfigDatabaseSO _itemDb;   // 还原物品用的配置库

        // ══════════════════════════════════════════════════
        // ② 对外事件（变化广播，表现层订阅）
        // ══════════════════════════════════════════════════

        /// <summary>容器内物品增减事件。发布：本类增删/消耗方法；订阅：BackpackUI / LootPanelUI</summary>
        public event Action OnInventoryChanged;

        /// <summary>装备槽变化事件（槽类型, 新物品，null 表示卸下）。发布：EquipToSlot / UnequipFromSlot；订阅：BackpackUI / PlayerEquipment / PlayerStatus</summary>
        public event Action<EquipmentSlotType, ItemInstance> OnSlotChanged;

        // ══════════════════════════════════════════════════
        // ③ 初始化
        // ══════════════════════════════════════════════════

        /// <summary>创建手部容器。上游：Unity 生命周期；下游：GridContainer 构造</summary>
        private void Awake()
        {
            _handsContainer = new GridContainer(_handsWidth, _handsHeight);
        }

        /// <summary>按枚举生成全部装备槽（字段初始化时调用，早于 Awake）。上游：_slots 字段初始化；下游：EquipmentSlot 构造</summary>
        private static EquipmentSlot[] CreateSlots()
        {
            var types = (EquipmentSlotType[])Enum.GetValues(typeof(EquipmentSlotType));
            var slots = new EquipmentSlot[types.Length];
            for (int i = 0; i < types.Length; i++)
                slots[i] = new EquipmentSlot(types[i]);
            return slots;
        }

        // ══════════════════════════════════════════════════
        // ④ 容器访问（内部工具：把"多个容器"当整体操作）
        // ══════════════════════════════════════════════════

        /// <summary>所有活跃容器（背包容器优先，其次手部容器）。上游：查询/进出/消耗方法；下游：GetContainerPanels</summary>
        private IEnumerable<GridContainer> AllContainers()
        {
            foreach (var panel in GetContainerPanels())
                yield return panel.Grid;
        }

        /// <summary>在任意容器里找空位放下。上游：AddItem / EquipToSlot / UnequipFromSlot；下游：GridContainer.FindFreeSpot / TryPlace</summary>
        private bool TryPlaceInAny(ItemInstance item, out GridContainer target)
        {
            foreach (var container in AllContainers())
            {
                if (container.FindFreeSpot(item, out int x, out int y))
                {
                    container.TryPlace(item, x, y, false);
                    target = container;
                    return true;
                }
            }
            target = null;
            return false;
        }

        /// <summary>主容器：有背包显示背包，否则显示手部容器</summary>
        public GridContainer Grid => MainContainer;

        /// <summary>主容器取法：背包槽物品自带容器优先，否则手部容器。上游：Grid；下游：GetSlotItem / _handsContainer</summary>
        private GridContainer MainContainer
        {
            get
            {
                var backpack = GetSlotItem(EquipmentSlotType.Backpack);
                return backpack?.Container ?? _handsContainer;
            }
        }

        // ══════════════════════════════════════════════════
        // ⑤ 只读查询（不改任何数据）
        // ══════════════════════════════════════════════════

        /// <summary>只读槽列表。上游：BackpackUI / EquipmentPanelUI 渲染；下游：_slots</summary>
        public IReadOnlyList<EquipmentSlot> Slots => _slots;

        /// <summary>所有容器中的物品快照（多格物品与装备容器内的物品都只出现一次）。上游：PlayerItemUser / UI；下游：AllContainers / GridContainer.GetAllItems</summary>
        public IReadOnlyList<ItemInstance> Items
        {
            get
            {
                _itemSnapshot.Clear();
                foreach (var container in AllContainers())
                    foreach (var item in container.GetAllItems())
                        if (!_itemSnapshot.Contains(item))
                            _itemSnapshot.Add(item);
                return _itemSnapshot;
            }
        }

        /// <summary>取槽内物品；槽未初始化时返回 null 而非抛异常。上游：PlayerStatus/UI；下游：_slots</summary>
        public ItemInstance GetSlotItem(EquipmentSlotType type)
        {
            var slot = _slots[(int)type];
            return slot != null ? slot.Item : null;
        }

        /// <summary>按配置找第一个匹配的物品实例。上游：PlayerLoadout / LootItem.PickUp / UI；下游：AllContainers</summary>
        public ItemInstance GetItemByConfig(BaseItemConfigSO config)
        {
            foreach (var container in AllContainers())
                foreach (var item in container.GetAllItems())
                    if (item.Config == config) return item;
            return null;
        }

        /// <summary>统计某口径弹药总数。上游：WeaponController.TryReload；下游：AllContainers</summary>
        public int GetAmmoCount(AmmoType type)
        {
            int count = 0;
            foreach (var container in AllContainers())
                foreach (var item in container.GetAllItems())
                    if (item.Config is AmmoConfigSO ammo && ammo.AmmoType == type)
                        count += item.StackCount;
            return count;
        }

        /// <summary>统计某物品配置的总数量（跨所有容器）。上游：CraftingService.CanCraft；下游：AllContainers</summary>
        public int CountOf(BaseItemConfigSO config)
        {
            if (config == null) return 0;
            int count = 0;
            foreach (var container in AllContainers())
                foreach (var item in container.GetAllItems())
                    if (item.Config == config)
                        count += item.StackCount;
            return count;
        }

        /// <summary>
        /// 所有容器面板：Hands 固定存在，其余由"具体装备实例是否带容器"决定。
        /// 上游：AllContainers / BackpackUI.RebuildContainerPanels；下游：TryAddPanel
        /// </summary>
        public List<ContainerPanelInfo> GetContainerPanels()
        {
            var list = new List<ContainerPanelInfo>
            {
                new ContainerPanelInfo("Hands", _handsContainer)
            };

            TryAddPanel(list, "Clothes", EquipmentSlotType.Clothes);
            TryAddPanel(list, "Pants", EquipmentSlotType.Pants);
            TryAddPanel(list, "Armor", EquipmentSlotType.Armor);
            TryAddPanel(list, "Backpack", EquipmentSlotType.Backpack);
            return list;
        }

        /// <summary>某槽物品带容器时追加一个面板。上游：GetContainerPanels；下游：GetSlotItem</summary>
        private void TryAddPanel(List<ContainerPanelInfo> list, string name, EquipmentSlotType type)
        {
            var item = GetSlotItem(type);
            if (item?.Container != null)   // ← 面板由实例决定：无 Container 就不出现
                list.Add(new ContainerPanelInfo(name, item.Container));
        }

        // ══════════════════════════════════════════════════
        // ⑥ 物品进出（增删）
        // ══════════════════════════════════════════════════

        /// <summary>放入物品，返回实际放入的数量（0 = 一个都没进）。上游：LootItem.PickUp / Searchable / MapSpawner / PlayerLoadout；下游：TryPlaceInAny / OnInventoryChanged</summary>
        public int AddItem(BaseItemConfigSO config, int amount = 1)
        {
            if (config == null || amount <= 0) return 0;
            int remaining = amount;

            // 1. 优先堆叠
            if (config.MaxStack > 1)
            {
                foreach (var container in AllContainers())
                {
                    foreach (var item in container.GetAllItems())
                    {
                        if (item.Config != config) continue;
                        int space = config.MaxStack - item.StackCount;
                        if (space <= 0) continue;

                        int add = Mathf.Min(space, remaining);
                        item.AddStack(add);
                        remaining -= add;
                        if (remaining <= 0) break;
                    }
                    if (remaining <= 0) break;
                }
            }

            // 2. 剩余占格
            while (remaining > 0)
            {
                int stack = Mathf.Min(config.MaxStack, remaining);
                var instance = new ItemInstance(config, stack);

                if (!TryPlaceInAny(instance, out _)) break;
                remaining -= stack;
            }

            int added = amount - remaining;
            if (added > 0) OnInventoryChanged?.Invoke();
            return added;
        }

        /// <summary>移除指定物品实例。上游：UI 丢弃/外部调用；下游：GridContainer.Remove / OnInventoryChanged</summary>
        public bool RemoveItem(ItemInstance item)
        {
            if (item == null || item.ParentContainer == null) return false;

            bool removed = item.ParentContainer.Remove(item);
            if (removed) OnInventoryChanged?.Invoke();
            return removed;
        }

        /// <summary>跨容器移动：源容器移除 + 目标容器放置，失败回滚。上游：ContainerPanelUI.OnDrop；下游：GridContainer</summary>
        public bool TryMoveToContainer(ItemInstance item, GridContainer target, int x, int y, bool rotated)
        {
            if (item == null || target == null) return false;

            var source = item.ParentContainer;
            if (source == null) return false;

            // 同容器：走现有逻辑（内部已处理移除/放置）
            if (source == target) return target.TryMove(item, x, y, rotated);

            if (!target.CanPlace(item, x, y, rotated)) return false;

            int oldX = item.GridX;
            int oldY = item.GridY;
            bool oldRotated = item.Rotated;

            source.Remove(item);
            if (!target.TryPlace(item, x, y, rotated))
            {
                source.TryPlace(item, oldX, oldY, oldRotated);   // 回滚
                return false;
            }

            OnInventoryChanged?.Invoke();
            return true;
        }

        // ══════════════════════════════════════════════════
        // ⑦ 消耗（扣数量，栈空则移除格子）
        // ══════════════════════════════════════════════════

        /// <summary>扣除指定物品数量，栈空则移除格子。上游：PlayerItemUser.TryUse / Drop、ConsumeByConfig；下游：GridContainer.Remove / OnInventoryChanged</summary>
        public void ConsumeStack(ItemInstance item, int amount)
        {
            if (item == null || amount <= 0) return;

            item.RemoveStack(amount);
            if (item.StackCount <= 0) item.ParentContainer?.Remove(item);
            OnInventoryChanged?.Invoke();
        }

        /// <summary>按口径消耗弹药并返回消耗详情。上游：WeaponController.HandleFinishReload；下游：GridContainer.Remove / OnInventoryChanged</summary>
        public AmmoConsumeResult ConsumeAmmo(AmmoType type, int amount)
        {
            int need = amount;
            AmmoConfigSO firstConsumed = null;

            foreach (var container in AllContainers())
            {
                var items = container.GetAllItems();
                for (int i = items.Count - 1; i >= 0; i--)
                {
                    var item = items[i];
                    if (item.Config is not AmmoConfigSO ammo || ammo.AmmoType != type) continue;

                    int consumeFromThis = Mathf.Min(item.StackCount, need);
                    if (firstConsumed == null && consumeFromThis > 0) firstConsumed = ammo;

                    item.RemoveStack(consumeFromThis);
                    need -= consumeFromThis;

                    if (item.StackCount <= 0) container.Remove(item);
                    if (need <= 0) break;
                }
                if (need <= 0) break;
            }

            OnInventoryChanged?.Invoke();
            return new AmmoConsumeResult { ActualConsumed = amount - need, ConsumedConfig = firstConsumed };
        }

        /// <summary>按配置消耗指定数量（可跨多个堆叠）；总量不足返回 false 且不消耗。上游：Boat；下游：ConsumeStack</summary>
        public bool ConsumeByConfig(BaseItemConfigSO config, int amount)
        {
            if (config == null || amount <= 0) return false;

            // 先核对总量是否够，避免扣一半才发现不够
            int total = 0;
            foreach (var item in Items)
                if (item.Config == config)
                    total += item.StackCount;

            if (total < amount) return false;

            int need = amount;
            foreach (var item in Items)
            {
                if (item.Config != config) continue;

                int take = Mathf.Min(item.StackCount, need);
                ConsumeStack(item, take);
                need -= take;
                if (need <= 0) break;
            }
            return true;
        }

        // ══════════════════════════════════════════════════
        // ⑧ 装备栏（格子 ↔ 槽 的移动）
        // ══════════════════════════════════════════════════

        /// <summary>装备到槽：出格子进槽，旧槽物品回背包（放不下则整体回滚）。上游：ContainerPanelUI 点击装备 / LootItem 自动装备 / PlayerLoadout；下游：CanEquipTo / TryPlaceInAny / OnSlotChanged</summary>
        public bool EquipToSlot(EquipmentSlotType type, ItemInstance item)
        {
            if (item == null) return false;
            if (!CanEquipTo(type, item)) return false;

            item.ParentContainer?.Remove(item);

            var slot = _slots[(int)type];

            if (!slot.IsEmpty)
            {
                var old = slot.Item;
                if (!TryPlaceInAny(old, out _))
                {
                    TryPlaceInAny(item, out _);   // 旧物品放不回 → 回滚
                    return false;
                }
            }

            slot.Set(item);
            OnSlotChanged?.Invoke(type, item);
            return true;
        }

        /// <summary>从槽卸下并放回背包（背包满则返回 null、槽保持原状）。上游：EquipmentPanelUI 点击卸下；下游：TryPlaceInAny / OnSlotChanged</summary>
        public ItemInstance UnequipFromSlot(EquipmentSlotType type)
        {
            var slot = _slots[(int)type];
            if (slot.IsEmpty) return null;

            var item = slot.Item;
            if (!TryPlaceInAny(item, out _)) return null;

            slot.Clear();
            OnSlotChanged?.Invoke(type, null);
            return item;
        }

        /// <summary>装备类型约束：每个槽只接受对应类型。上游：EquipToSlot；下游：无</summary>
        private bool CanEquipTo(EquipmentSlotType type, ItemInstance item)
        {
            return type switch
            {
                EquipmentSlotType.PrimaryWeapon or EquipmentSlotType.SecondaryWeapon
                    => item.Config is WeaponItemConfigSO,
                EquipmentSlotType.Clothes => item.Config is ClothesConfigSO,
                EquipmentSlotType.Pants => item.Config is PantsConfigSO,
                EquipmentSlotType.Backpack => item.Config is BackpackConfigSO,
                EquipmentSlotType.Helmet => item.Config is HelmetConfigSO,
                EquipmentSlotType.Armor => item.Config is ArmorConfigSO,
                _ => false   // 未来新槽默认不可放，直到加 case
            };
        }

        // ══════════════════════════════════════════════════
        // ⑨ 配方解锁
        // ══════════════════════════════════════════════════

        /// <summary>解锁配方。上游：蓝图拾取/初始化；下游：_unlockedRecipes</summary>
        public void UnlockRecipe(string recipeId)
        {
            if (string.IsNullOrEmpty(recipeId)) return;
            _unlockedRecipes.Add(recipeId);
        }

        /// <summary>配方是否已解锁。上游：CraftingService/UI；下游：_unlockedRecipes</summary>
        public bool IsRecipeUnlocked(string recipeId)
        {
            return !string.IsNullOrEmpty(recipeId) && _unlockedRecipes.Contains(recipeId);
        }

        /// <summary>批量解锁基础配方（初始化时由 CraftingService 调用）。上游：CraftingService.Init；下游：UnlockRecipe</summary>
        public void UnlockBaseRecipes(IEnumerable<RecipeSO> baseRecipes)
        {
            foreach (var recipe in baseRecipes)
                if (recipe != null && recipe.IsBaseRecipe)
                    UnlockRecipe(recipe.RecipeId);
        }

        // ══════════════════════════════════════════════════
        // ⑩ 存档（ISaveable）
        // ══════════════════════════════════════════════════

        public string SaveKey => "PlayerInventory";

        public void Capture(SaveData data)
        {
            // 装备槽
            for (int i = 0; i < _slots.Length; i++)
            {
                var item = _slots[i]?.Item;
                if (item == null) continue;
                data.Items.Add(new ItemSaveData
                {
                    ConfigId = item.Config.ItemId,
                    Amount = item.StackCount,
                    ContainerKey = $"Slot_{i}",
                });
            }

            // 容器内物品
            foreach (var panel in GetContainerPanels())
            {
                foreach (var item in panel.Grid.GetAllItems())
                {
                    data.Items.Add(new ItemSaveData
                    {
                        ConfigId = item.Config.ItemId,
                        Amount = item.StackCount,
                        ContainerKey = panel.Name,          // Hands/Backpack/Clothes/Pants/Armor
                        GridX = item.GridX,
                        GridY = item.GridY,
                        Rotated = item.Rotated,
                    });
                }
            }

            // 解锁配方
            data.UnlockedRecipes.Clear();
            data.UnlockedRecipes.AddRange(_unlockedRecipes);

            Logger.Info("Save", $"Capture: 装备槽+容器物品共 {data.Items.Count} 条");
        }

        public void Restore(SaveData data)
        {          

            if (data == null || _itemDb == null) return;

            ClearAll();

            int equipped = 0, placed = 0, slotFail = 0, placeFail = 0;

            // ① 先还原装备槽（含容器类装备，会创建对应 GridContainer）
            foreach (var it in data.Items)
            {
                if (!it.ContainerKey.StartsWith("Slot_")) continue;
                int slotIndex = int.Parse(it.ContainerKey.Substring(5));

                var config = _itemDb.GetById(it.ConfigId);
                if (config == null) continue;

                var item = new ItemInstance(config, it.Amount);
                if (EquipToSlot((EquipmentSlotType)slotIndex, item)) equipped++;
                else slotFail++;
            }

            // ② 再还原容器内物品（按格子）
            var panels = GetContainerPanels();
            foreach (var it in data.Items)
            {
                if (it.ContainerKey.StartsWith("Slot_")) continue;

                var config = _itemDb.GetById(it.ConfigId);
                if (config == null) continue;

                GridContainer grid = null;
                foreach (var panel in panels)
                    if (panel.Name == it.ContainerKey) { grid = panel.Grid; break; }
                if (grid == null) continue;

                var item = new ItemInstance(config, it.Amount);
                if (grid.TryPlace(item, it.GridX, it.GridY, it.Rotated)) placed++;
                else placeFail++;
            }


            Logger.Info("Save", $"Restore 完成: 装备成功 {equipped} (失败 {slotFail}), 放置成功 {placed} (失败 {placeFail})");


            // ③ 恢复解锁配方
            _unlockedRecipes.Clear();
            foreach (var id in data.UnlockedRecipes)
                if (!string.IsNullOrEmpty(id)) _unlockedRecipes.Add(id);

            OnInventoryChanged?.Invoke();
        }

        /// <summary>清空所有容器与装备槽（读档还原前）。上游：Restore；下游：GridContainer.Remove / EquipmentSlot.Clear</summary>
        private void ClearAll()
        {
            // 先清容器（此时装备容器仍存在），再清装备槽
            foreach (var container in AllContainers())
            {
                var items = container.GetAllItems();
                for (int i = items.Count - 1; i >= 0; i--)
                    container.Remove(items[i]);
            }

            for (int i = 0; i < _slots.Length; i++)
                _slots[i]?.Clear();
        }
    }
}