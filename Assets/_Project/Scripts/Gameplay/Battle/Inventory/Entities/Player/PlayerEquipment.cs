using UnityEngine;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;
using KeepAlive.Gameplay.Battle.Entities;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 装备槽 → 武器逻辑装配：只负责把主武器槽里的武器实例交给 WeaponController。
    /// 不实例化模型、不处理外观（外观由角色帧动画承担）。
    /// </summary>
    public class PlayerEquipment : MonoBehaviour
    {
        private PlayerInventory _inventory;
        private WeaponController _weaponController;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
            _weaponController = GetComponent<WeaponController>();
        }

        private void OnEnable()
        {
            if (_inventory != null) _inventory.OnSlotChanged += HandleSlotChanged;
        }

        private void OnDisable()
        {
            if (_inventory != null) _inventory.OnSlotChanged -= HandleSlotChanged;
        }

        private void HandleSlotChanged(EquipmentSlotType type, ItemInstance item)
        {
            if (type != EquipmentSlotType.PrimaryWeapon) return;
            ApplyWeapon(item);
        }

        /// <summary>装配/卸下武器。上游：OnSlotChanged；下游：WeaponController.Equip/Unequip、PlayerCombat.SetCurrentWeapon</summary>
        private void ApplyWeapon(ItemInstance weaponInstance)
        {
            if (_weaponController == null) return;

            if (weaponInstance?.Config is not WeaponItemConfigSO)
            {
                _weaponController.Unequip();
                GetComponent<PlayerCombat>()?.SetCurrentWeapon(null);
                return;
            }

            var status = GetComponent<PlayerStatus>();
            _weaponController.Equip(weaponInstance, _inventory, status.Data);
            GetComponent<PlayerCombat>()?.SetCurrentWeapon(_weaponController);
        }
    }
}