using UnityEngine;
using KeepAlive.Gameplay.Battle.Core;
using KeepAlive.Gameplay.Battle.Data.Item;

namespace KeepAlive.Gameplay.Battle.Entities.Player
{
    /// <summary>
    /// 装备表现层：监听主武器槽变化，负责武器模型的实例化/销毁。
    /// 装备数据在 PlayerInventory，这里不做数据存储。
    /// </summary>
    public class PlayerEquipment : MonoBehaviour
    {
        [SerializeField] private Transform _weaponPivot;

        private PlayerInventory _inventory;
        private WeaponController _currentWeapon;
        private GameObject _currentWeaponObj;

        private void Awake()
        {
            _inventory = GetComponent<PlayerInventory>();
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

        private void ApplyWeapon(ItemInstance weaponInstance)
        {
            UnequipWeapon();

            if (weaponInstance?.Config is not WeaponItemConfigSO weaponConfig) return;

            GameObject prefab = weaponConfig switch
            {
                MeleeWeaponConfigSO melee => melee.WeaponPrefab,
                RangedWeaponConfigSO ranged => ranged.WeaponPrefab,
                _ => null
            };
            if (prefab == null) return;

            _currentWeaponObj = Instantiate(prefab, _weaponPivot);
            _currentWeaponObj.transform.localPosition = Vector3.zero;
            _currentWeaponObj.transform.localRotation = Quaternion.identity;

            _currentWeapon = _currentWeaponObj.GetComponent<WeaponController>();
            if (_currentWeapon == null) return;

            var status = GetComponent<PlayerStatus>();
            _currentWeapon.Init(weaponInstance, _inventory, status.Data);
            GetComponent<PlayerCombat>()?.SetCurrentWeapon(_currentWeapon);
        }

        public void UnequipWeapon()
        {
            if (_currentWeaponObj != null)
            {
                Destroy(_currentWeaponObj);
                _currentWeaponObj = null;
                _currentWeapon = null;
            }
            GetComponent<PlayerCombat>()?.SetCurrentWeapon(null);
        }

        public WeaponController GetCurrentWeapon() => _currentWeapon;
    }
}
