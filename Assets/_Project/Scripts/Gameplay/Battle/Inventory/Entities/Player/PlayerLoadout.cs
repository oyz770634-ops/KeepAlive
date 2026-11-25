using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using UnityEngine;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 开局装备发放：按顺序放入背包并装备，保证容器先就位、物品后进背包
    /// </summary>
    [RequireComponent(typeof(PlayerInventory))]
    public class PlayerLoadout : MonoBehaviour
    {
        [Header("初始武器")]
        [SerializeField] private RangedWeaponConfigSO _startingRanged;
        [SerializeField] private MeleeWeaponConfigSO _startingMelee;

        [Header("初始弹药")]
        [SerializeField] private AmmoConfigSO _startingAmmo;
        [SerializeField] private int _startingAmmoAmount = 60;

        [Header("初始消耗品")]
        [SerializeField] private ConsumableConfigSO _startingConsumable;
        [SerializeField] private int _startingConsumableAmount = 1;

        [Header("初始背包")]
        [SerializeField] private BackpackConfigSO _startingBackpack;

        [Header("初始测试物品（生存验证用）")]
        [SerializeField] private ConsumableConfigSO _startingWater;
        [SerializeField] private int _startingWaterAmount = 3;
        [SerializeField] private ConsumableConfigSO _startingBandage;
        [SerializeField] private int _startingBandageAmount = 3;
        [SerializeField] private ClothesConfigSO _startingClothes;

        private void Start()
        {
            var inventory = GetComponent<PlayerInventory>();
            if (inventory == null) return;

            // 1. 先装备背包：让大容器生效，后续物品才能进背包而不是手部
            if (_startingBackpack != null)
            {
                inventory.AddItem(_startingBackpack);
                var backpackItem = inventory.GetItemByConfig(_startingBackpack);
                if (backpackItem != null)
                    inventory.EquipToSlot(EquipmentSlotType.Backpack, backpackItem);
            }

            // 2. 放入武器 / 弹药 / 消耗品 / 测试物品（此时进背包容器）
            if (_startingRanged != null) inventory.AddItem(_startingRanged);
            if (_startingMelee != null) inventory.AddItem(_startingMelee);
            if (_startingAmmo != null && _startingAmmoAmount > 0)
                inventory.AddItem(_startingAmmo, _startingAmmoAmount);
            if (_startingConsumable != null && _startingConsumableAmount > 0)
                inventory.AddItem(_startingConsumable, _startingConsumableAmount);
            if (_startingWater != null && _startingWaterAmount > 0)
                inventory.AddItem(_startingWater, _startingWaterAmount);
            if (_startingBandage != null && _startingBandageAmount > 0)
                inventory.AddItem(_startingBandage, _startingBandageAmount);

            // 3. 装备衣服（触发保暖值刷新）
            if (_startingClothes != null)
            {
                inventory.AddItem(_startingClothes);
                var clothesItem = inventory.GetItemByConfig(_startingClothes);
                if (clothesItem != null)
                    inventory.EquipToSlot(EquipmentSlotType.Clothes, clothesItem);
            }

            // 4. 最后装备远程武器
            if (_startingRanged != null)
            {
                var weaponItem = inventory.GetItemByConfig(_startingRanged);
                if (weaponItem != null)
                    inventory.EquipToSlot(EquipmentSlotType.PrimaryWeapon, weaponItem);
            }
        }
    }
}